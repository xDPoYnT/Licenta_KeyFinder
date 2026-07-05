using KeyFinder.Web.Data;
using KeyFinder.Web.Models;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KeyFinder.Web.Controllers;

/// <summary>
/// API Bridge pentru extensia Chrome locală de scraping.
///
/// Flux:
///   1. Extensia Chrome apelează GET /api/scraper/next
///      → primește { id, url, storeName, gameTitle }
///   2. Extensia deschide URL-ul în browser, extrage prețul din pagina reală
///   3. Extensia apelează POST /api/scraper/update cu { id, price, available }
///      → serverul actualizează PriceRecord în baza de date
/// </summary>
[ApiController]
[Route("api/scraper")]
[EnableCors("ChromeExtension")]
public class ScraperBridgeController : ControllerBase
{
    private readonly AppDbContext                 _db;
    private readonly ILogger<ScraperBridgeController> _logger;

    // Magazine de key-uri care sunt gestionate de extensia Chrome
    private static readonly HashSet<string> KeySiteStores = new(StringComparer.OrdinalIgnoreCase)
    {
        "Eneba", "G2A", "Kinguin", "CDKeys", "Gamivo", "HRK Game"
    };

    public ScraperBridgeController(AppDbContext db, ILogger<ScraperBridgeController> logger)
    {
        _db     = db;
        _logger = logger;
    }

    /// <summary>
    /// GET /api/scraper/next
    /// Returnează înregistrarea cu cel mai vechi LastUpdated dintr-un magazin de key-uri.
    /// Extensia Chrome va deschide URL-ul și va extrage prețul.
    /// Returnează null (200 cu body null) dacă nu există nimic de actualizat.
    /// </summary>
    [HttpGet("next")]
    public async Task<IActionResult> GetNext()
    {
        var record = await _db.PriceRecords
            .Include(p => p.Store)
            .Include(p => p.Game)
            .Where(p =>
                !p.Game.IsFreeToPlay &&
                !string.IsNullOrEmpty(p.AffiliateLink) &&
                KeySiteStores.Contains(p.Store.StoreName))
            .OrderBy(p => p.LastUpdated)
            .FirstOrDefaultAsync();

        if (record == null)
            return Ok(null);

        return Ok(new
        {
            id        = record.Id,
            url       = record.AffiliateLink,
            storeName = record.Store!.StoreName,
            gameTitle = record.Game?.Title ?? "?"
        });
    }

    /// <summary>
    /// GET /api/scraper/status
    /// Returnează statistici despre starea prețurilor key-site (câte au prețul vechi, câte sunt ok).
    /// </summary>
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
    {
        var now = DateTime.UtcNow;
        var all = await _db.PriceRecords
            .Include(p => p.Store)
            .Where(p => KeySiteStores.Contains(p.Store.StoreName) && !string.IsNullOrEmpty(p.AffiliateLink))
            .Select(p => new { p.Id, p.LastUpdated, p.CurrentPrice, p.Store.StoreName })
            .ToListAsync();

        var stale    = all.Count(p => (now - p.LastUpdated).TotalHours > 24);
        var fresh    = all.Count(p => (now - p.LastUpdated).TotalHours <= 24);
        var noprice  = all.Count(p => p.CurrentPrice <= 0);
        var oldest   = all.OrderBy(p => p.LastUpdated).FirstOrDefault();

        return Ok(new
        {
            total     = all.Count,
            fresh,
            stale,
            noprice,
            oldestId          = oldest?.Id,
            oldestStore       = oldest?.StoreName,
            oldestLastUpdated = oldest?.LastUpdated
        });
    }

    /// <summary>
    /// POST /api/scraper/update
    /// Primește prețul extras de extensia Chrome și actualizează baza de date.
    /// Body: { "id": int, "price": decimal, "currency": "EUR"|"USD"|"GBP"|"RON", "available": bool }
    /// </summary>
    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] ScraperUpdateDto dto)
    {
        if (dto.Id <= 0)
            return BadRequest(new { error = "ID invalid" });

        var record = await _db.PriceRecords
            .Include(p => p.Store)
            .Include(p => p.Game)
            .FirstOrDefaultAsync(p => p.Id == dto.Id);

        if (record == null)
            return NotFound(new { error = $"PriceRecord {dto.Id} nu a fost găsit" });

        var oldPrice = record.CurrentPrice;

        // Convertim în RON dacă e nevoie
        var priceRON = dto.Currency?.ToUpperInvariant() switch
        {
            "EUR" => Math.Round(dto.Price * 4.97m, 2),
            "USD" => Math.Round(dto.Price * 4.62m, 2),
            "GBP" => Math.Round(dto.Price * 5.85m, 2),
            _     => Math.Round(dto.Price, 2)   // presupunem RON dacă nu e specificat
        };

        // Salvează prețul vechi în PriceHistory înainte de actualizare
        if (Math.Abs(priceRON - oldPrice) > 0.05m)
        {
            _db.PriceHistories.Add(new PriceHistory
            {
                GameId     = record.GameId,
                StoreId    = record.StoreId,
                Price      = oldPrice,
                Currency   = "RON",
                RecordedAt = DateTime.UtcNow
            });
        }

        record.CurrentPrice = priceRON;
        record.IsAvailable  = dto.Available;
        record.LastUpdated  = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("[Bridge] Actualizat: {Game} @ {Store}: {Old} → {New} RON",
            record.Game?.Title ?? "?", record.Store?.StoreName ?? "?", oldPrice, priceRON);

        return Ok(new
        {
            success   = true,
            id        = record.Id,
            gameTitle = record.Game?.Title,
            store     = record.Store?.StoreName,
            oldPrice,
            newPrice  = priceRON
        });
    }
}

/// <summary>DTO trimis de extensia Chrome la POST /api/scraper/update</summary>
public record ScraperUpdateDto(
    int     Id,
    decimal Price,
    string? Currency,   // "EUR", "USD", "GBP", "RON" — dacă e null se asumă RON
    bool    Available
);
