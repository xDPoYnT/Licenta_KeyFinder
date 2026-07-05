using KeyFinder.Web.Data;
using KeyFinder.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace KeyFinder.Web.Services;

/// <summary>
/// Worker de fundal care actualizează DOAR prețurile Steam (via API oficial).
/// Prețurile pentru site-urile de key-uri (G2A, Kinguin, Eneba etc.) sunt
/// actualizate exclusiv de extensia Chrome locală prin /api/scraper/update.
/// </summary>
public class PriceUpdateWorker : BackgroundService
{
    private readonly IServiceScopeFactory       _scopeFactory;
    private readonly ILogger<PriceUpdateWorker> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromHours(6);

    public DateTime?          LastRunAt  { get; private set; }
    public ScrapeBatchResult? LastResult { get; private set; }
    public bool               IsRunning  { get; private set; }

    public PriceUpdateWorker(IServiceScopeFactory scopeFactory, ILogger<PriceUpdateWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInformation("[PriceWorker] Pornit. Interval: {Interval}", _interval);
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(90), ct);
            while (!ct.IsCancellationRequested)
            {
                try { await RunRoundAsync(ct); } catch (OperationCanceledException) { break; }
                await Task.Delay(_interval, ct);
            }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>
    /// Actualizează prețul Steam pentru un singur joc.
    /// Celelalte magazine sunt gestionate de extensia Chrome.
    /// </summary>
    public async Task<List<ScrapeDetail>> RefreshGameAsync(int gameId, CancellationToken ct = default)
    {
        using var scope  = _scopeFactory.CreateScope();
        var db           = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var scraper      = scope.ServiceProvider.GetRequiredService<PriceScraperService>();

        var records = await db.PriceRecords
            .Include(p => p.Store)
            .Include(p => p.Game)
            .Where(p => p.GameId == gameId && p.AffiliateLink != null)
            .ToListAsync(ct);

        if (records.Count == 0) return [];

        var gameTitle = records.First().Game?.Title ?? "?";
        var details   = new List<ScrapeDetail>();

        // ── Steam ─────────────────────────────────────────────────────────────
        var steamRec = records.FirstOrDefault(r =>
            r.Store!.StoreName.Equals("Steam", StringComparison.OrdinalIgnoreCase));

        if (steamRec?.AffiliateLink != null)
        {
            var appId = ExtractSteamAppId(steamRec.AffiliateLink);
            if (appId != null)
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(20));
                try
                {
                    var steamRON = await scraper.GetSteamPriceRONAsync(appId, gameTitle, cts.Token);
                    if (steamRON > 0)
                    {
                        var old     = steamRec.CurrentPrice;
                        var changed = Math.Abs(steamRON.Value - old) > 0.05m;
                        if (changed) steamRec.CurrentPrice = steamRON.Value;
                        steamRec.LastUpdated = DateTime.UtcNow;
                        details.Add(new ScrapeDetail(gameTitle, "Steam", old, steamRON.Value,
                            changed ? "updated" : "unchanged", "Steam API"));
                    }
                    else details.Add(new ScrapeDetail(gameTitle, "Steam", steamRec.CurrentPrice, null, "failed", "Steam API fără preț"));
                }
                catch (OperationCanceledException)
                {
                    details.Add(new ScrapeDetail(gameTitle, "Steam", steamRec.CurrentPrice, null, "failed", "Timeout Steam API"));
                }
            }
        }

        // ── Alte magazine — marcate pentru extensia Chrome ──────────────────
        foreach (var rec in records.Where(r =>
            !r.Store!.StoreName.Equals("Steam", StringComparison.OrdinalIgnoreCase)))
        {
            details.Add(new ScrapeDetail(
                gameTitle,
                rec.Store!.StoreName,
                rec.CurrentPrice,
                rec.CurrentPrice > 0 ? rec.CurrentPrice : null,
                rec.CurrentPrice > 0 ? "unchanged" : "pending",
                "Extensie Chrome — actualizare automată"));
        }

        await db.SaveChangesAsync(ct);
        return details.OrderBy(d => d.StoreName).ToList();
    }

    /// <summary>Actualizare completă Steam — toate jocurile.</summary>
    public async Task<ScrapeBatchResult> RunRoundAsync(CancellationToken ct = default)
    {
        if (IsRunning)
            return LastResult ?? new ScrapeBatchResult(0, 0, 0, 0, 0, DateTime.UtcNow, []);

        IsRunning = true;
        _logger.LogInformation("[PriceWorker] Rulare Steam la {Time}", DateTime.UtcNow);

        using var scope = _scopeFactory.CreateScope();
        var db      = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var scraper = scope.ServiceProvider.GetRequiredService<PriceScraperService>();

        // Luăm doar înregistrările Steam
        var steamRecords = await db.PriceRecords
            .Include(p => p.Game)
            .Include(p => p.Store)
            .Where(p => !p.Game.IsFreeToPlay &&
                        p.AffiliateLink != null &&
                        p.Store.StoreName == "Steam")
            .ToListAsync(ct);

        _logger.LogInformation("[PriceWorker] {Count} jocuri Steam de actualizat", steamRecords.Count);

        var details   = new List<ScrapeDetail>();
        int updated = 0, failed = 0, unchanged = 0;

        try
        {
            foreach (var rec in steamRecords)
            {
                if (ct.IsCancellationRequested) break;
                var appId = ExtractSteamAppId(rec.AffiliateLink);
                if (appId == null) { failed++; continue; }

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(20));
                try
                {
                    var price = await scraper.GetSteamPriceRONAsync(appId, rec.Game?.Title ?? "?", cts.Token);
                    if (price > 0)
                    {
                        var diff = Math.Abs(price.Value - rec.CurrentPrice);
                        if (diff > 0.05m)
                        {
                            // Salvează prețul vechi în PriceHistory
                            db.PriceHistories.Add(new PriceHistory
                            {
                                GameId = rec.GameId,
                                StoreId = rec.StoreId,
                                Price = rec.CurrentPrice,
                                Currency = "RON",
                                RecordedAt = DateTime.UtcNow
                            });
                            var old = rec.CurrentPrice;
                            rec.CurrentPrice = price.Value;
                            rec.LastUpdated  = DateTime.UtcNow;
                            updated++;
                            details.Add(new ScrapeDetail(rec.Game?.Title ?? "?", "Steam", old, price.Value, "updated", "Steam API"));
                        }
                        else { unchanged++; details.Add(new ScrapeDetail(rec.Game?.Title ?? "?", "Steam", rec.CurrentPrice, price.Value, "unchanged", "Steam API")); }
                    }
                    else failed++;
                }
                catch { failed++; }

                // Pauză mică între cereri Steam (evită rate limiting)
                await Task.Delay(500, ct);
            }

            if (updated > 0) await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[PriceWorker] Batch Steam eșuat");
        }
        finally { IsRunning = false; }

        LastRunAt  = DateTime.UtcNow;
        LastResult = new ScrapeBatchResult(
            steamRecords.Select(r => r.GameId).Distinct().Count(),
            steamRecords.Count, updated, failed, unchanged, LastRunAt.Value,
            details.OrderByDescending(d => d.Status == "updated").ThenBy(d => d.GameTitle).ToList());

        _logger.LogInformation("[PriceWorker] Steam gata: {U} actualizate, {F} eșuate, {NC} nemodificate",
            updated, failed, unchanged);
        return LastResult;
    }

    private static string? ExtractSteamAppId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var m = System.Text.RegularExpressions.Regex.Match(url, @"/app/(\d+)");
        return m.Success ? m.Groups[1].Value : null;
    }
}
