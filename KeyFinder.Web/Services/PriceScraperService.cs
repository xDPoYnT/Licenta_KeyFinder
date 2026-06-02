using KeyFinder.Web.Models;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace KeyFinder.Web.Services;

/// <summary>
/// Scraper de prețuri — doar Steam Store API oficial (cc=ro → RON direct).
/// Prețurile pentru site-urile de key-uri sunt preluate exclusiv de extensia Chrome
/// și trimise înapoi la server prin /api/scraper/update.
/// </summary>
public class PriceScraperService
{
    private readonly ILogger<PriceScraperService> _logger;

    private const decimal EUR_TO_RON = 4.97m;
    private const decimal USD_TO_RON = 4.62m;

    private static readonly HttpClient _httpSteam;

    static PriceScraperService()
    {
        var sh = new HttpClientHandler { AllowAutoRedirect = true };
        _httpSteam = new HttpClient(sh) { Timeout = TimeSpan.FromSeconds(25) };
        _httpSteam.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
        _httpSteam.DefaultRequestHeaders.Add("Accept", "application/json, */*");
        _httpSteam.DefaultRequestHeaders.Add("Accept-Language", "ro-RO,ro;q=0.9,en;q=0.8");
    }

    public PriceScraperService(ILogger<PriceScraperService> logger)
    {
        _logger = logger;
    }

    // ══════════════════════════════════════════════════════════════════════════
    //  Steam Store API — RON direct pentru cc=ro
    // ══════════════════════════════════════════════════════════════════════════
    public async Task<decimal?> GetSteamPriceRONAsync(string appId, string title, CancellationToken ct)
    {
        try
        {
            var url  = $"https://store.steampowered.com/api/appdetails?appids={appId}&cc=ro&l=romanian&filters=price_overview";
            var json = await _httpSteam.GetStringAsync(url, ct);
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty(appId, out var appData)) return null;
            if (!appData.TryGetProperty("success", out var ok) || !ok.GetBoolean()) return null;
            if (!appData.TryGetProperty("data", out var data)) return null;
            if (data.TryGetProperty("is_free", out var free) && free.GetBoolean()) return 0m;
            if (!data.TryGetProperty("price_overview", out var po)) return null;

            var finalCents = po.GetProperty("final").GetInt32();
            var currency   = po.GetProperty("currency").GetString() ?? "RON";
            return ConvertToRON(finalCents / 100m, currency);
        }
        catch (Exception ex)
        {
            _logger.LogDebug("[Steam] {Id} '{Title}': {Msg}", appId, title, ex.Message);
            return null;
        }
    }

    private static decimal ConvertToRON(decimal amount, string currency) =>
        currency.ToUpperInvariant() switch
        {
            "EUR" => Math.Round(amount * EUR_TO_RON, 2),
            "USD" => Math.Round(amount * USD_TO_RON, 2),
            "RON" => Math.Round(amount, 2),
            _     => Math.Round(amount, 2)
        };
}

// ── Result records ─────────────────────────────────────────────────────────────
public record ScrapeBatchResult(
    int TotalGames,
    int TotalStores,
    int Updated,
    int Failed,
    int Unchanged,
    DateTime RunAt,
    List<ScrapeDetail> Details
);

public record ScrapeDetail(
    string   GameTitle,
    string   StoreName,
    decimal? OldPrice,
    decimal? NewPrice,
    string   Status,
    string   Source = "—"
);
