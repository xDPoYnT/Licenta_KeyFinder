using KeyFinder.Web.Data;
using KeyFinder.Web.Models;
using Microsoft.EntityFrameworkCore;
using MudBlazor;

namespace KeyFinder.Web.Services;

/// <summary>
/// Serviciu de business pentru jocuri și prețuri.
/// Calculează GVI și ordonează rezultatele.
/// </summary>
public class GameService
{
    private readonly AppDbContext _db;

    public GameService(AppDbContext db) => _db = db;

    // ── Listare completa (toate inregistrarile, inclusiv editii multiple) ──────
    public async Task<List<Game>> GetAllAsync()
    {
        return await _db.Games
            .AsNoTracking()
            .Include(g => g.PriceRecords).ThenInclude(p => p.Store)
            .OrderBy(g => g.Title)
            .ToListAsync();
    }

    // ── Un singur reprezentant per titlu (pentru lista de jocuri) ────────────
    // Preferă înregistrarea cu Edition == null sau prima alfabetic
    public async Task<List<Game>> GetGroupedByTitleAsync()
    {
        var all = await GetAllAsync();
        return all
            .GroupBy(g => g.Title)
            .Select(grp =>
                grp.FirstOrDefault(g => g.Edition == null) ??
                grp.OrderBy(g => g.Edition).First())
            .OrderBy(g => g.Title)
            .ToList();
    }

    // ── Toate editiile pentru un titlu (inclusiv jocul curent) ───────────────
    public async Task<List<Game>> GetEditionsForTitleAsync(string title)
    {
        return await _db.Games
            .AsNoTracking()
            .Include(g => g.PriceRecords).ThenInclude(p => p.Store)
            .Where(g => g.Title == title)
            .OrderBy(g => g.Edition == null ? "" : g.Edition)
            .ToListAsync();
    }

    // ── Cautare ───────────────────────────────────────────────────────────
    public async Task<List<Game>> SearchAsync(string query)
    {
        var q = query.ToLower();
        return await _db.Games
            .AsNoTracking()
            .Include(g => g.PriceRecords).ThenInclude(p => p.Store)
            .Where(g => g.Title.ToLower().Contains(q) || g.Genre.ToLower().Contains(q))
            .ToListAsync();
    }

    // ── Detaliu joc ───────────────────────────────────────────────────────
    public async Task<Game?> GetByIdAsync(int id)
    {
        return await _db.Games
            .AsNoTracking()
            .Include(g => g.PriceRecords).ThenInclude(p => p.Store)
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    // ── Top GVI (jocuri plătite, sortate descrescător după GVI) ───────────
    public async Task<List<Game>> GetTopValueAsync(int count = 20)
    {
        var all = await GetAllAsync();
        return all
            .Where(g => !g.IsFreeToPlay)
            .Where(g => g.PriceRecords.Any(p => p.IsAvailable && p.CurrentPrice > 0))
            .OrderByDescending(g => GetLowestPrice(g)?.GameplayValueIndex ?? 0)
            .Take(count)
            .ToList();
    }

    // ── Helper: prețul cel mai mic pentru un joc ──────────────────────────
    public static PriceRecord? GetLowestPrice(Game game) =>
        game.PriceRecords
            .Where(p => p.IsAvailable && p.CurrentPrice > 0)
            .OrderBy(p => p.CurrentPrice)
            .FirstOrDefault();

    // ── Prețuri ordonate pentru tabelul de comparare ──────────────────────
    public static List<PriceRecord> GetSortedPrices(Game game) =>
        game.PriceRecords
            .Where(p => p.IsAvailable && p.CurrentPrice > 0)
            .OrderBy(p => p.CurrentPrice)
            .ToList();

    // ── Rating GVI ────────────────────────────────────────────────────────
    public static string GetGviRatingLabel(double? gvi) => gvi switch
    {
        null      => "FREE ∞",
        > 2.0     => "Excelent",
        > 1.0     => "Bun",
        > 0.5     => "Mediu",
        _         => "Scăzut"
    };

    public static string GetGviColor(double? gvi) => gvi switch
    {
        null  => "#10B981",
        > 2.0 => "#10B981",
        > 1.0 => "#3B82F6",
        > 0.5 => "#F59E0B",
        _     => "#EF4444"
    };

    public static string GetGviBg(double? gvi) => gvi switch
    {
        null  => "rgba(16,185,129,0.12)",
        > 2.0 => "rgba(16,185,129,0.12)",
        > 1.0 => "rgba(59,130,246,0.12)",
        > 0.5 => "rgba(245,158,11,0.12)",
        _     => "rgba(239,68,68,0.12)"
    };

    // ── Normalizare genuri (categorii generale) ──────────────────────────
    private static readonly Dictionary<string, string> GenreMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ARPG"]            = "Action",
        ["Action"]          = "Action",
        ["Action Adventure"]= "Action",
        ["Action RPG"]      = "Action",
        ["Co-op Adventure"] = "Adventure",
        ["FPS"]             = "Shooter",
        ["Horror"]          = "Horror",
        ["JRPG"]            = "RPG",
        ["Metroidvania"]    = "Action",
        ["Platformer"]      = "Platformer",
        ["Puzzle"]          = "Puzzle",
        ["RPG"]             = "RPG",
        ["Racing"]          = "Racing",
        ["Roguelite"]       = "RPG",
        ["Run and Gun"]     = "Shooter",
        ["Sandbox"]         = "Sandbox",
        ["Shooter"]         = "Shooter",
        ["Simulation"]      = "Simulation",
        ["Strategy"]        = "Strategy",
        ["Survival"]        = "Survival",
        ["Survival Horror"] = "Horror",
    };

    public static string NormalizeGenre(string genre) =>
        GenreMap.TryGetValue(genre ?? "", out var mapped) ? mapped : genre ?? "Other";

    // ── Genre Categories (from DB) ───────────────────────────────────────
    public async Task<List<string>> GetGenreCategoriesAsync()
    {
        return await _db.GenreCategories
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => g.Name)
            .ToListAsync();
    }

    // ── Price History ─────────────────────────────────────────────────────
    public async Task<List<PriceHistory>> GetPriceHistoryAsync(int gameId, int days = 90)
    {
        var since = DateTime.UtcNow.AddDays(-days);
        return await _db.PriceHistories
            .AsNoTracking()
            .Include(h => h.Store)
            .Where(h => h.GameId == gameId && h.RecordedAt >= since)
            .OrderByDescending(h => h.RecordedAt)
            .ToListAsync();
    }

    // ── Buy Recommendation ─────────────────────────────────────────────────
    public async Task<BuyRecommendation> GetBuyRecommendationAsync(int gameId)
    {
        var history = await _db.PriceHistories
            .AsNoTracking()
            .Where(h => h.GameId == gameId)
            .OrderBy(h => h.RecordedAt)
            .ToListAsync();

        var currentPrices = await _db.PriceRecords
            .AsNoTracking()
            .Include(p => p.Store)
            .Where(p => p.GameId == gameId && p.IsAvailable && p.CurrentPrice > 0)
            .ToListAsync();
        currentPrices = currentPrices.OrderBy(p => p.CurrentPrice).ToList();

        if (history.Count == 0 || currentPrices.Count == 0)
            return new BuyRecommendation("buy", "Prețul curent este primul înregistrat.", currentPrices);

        var minPrice = history.Min(h => h.Price);
        var maxPrice = history.Max(h => h.Price);
        var avgPrice = history.Average(h => (double)h.Price);
        var currentLowest = (double)currentPrices.First().CurrentPrice;

        // Sezon: luna curenta
        var month = DateTime.UtcNow.Month;
        var seasonalLows = new[] { 3, 6, 7, 11, 12 }; // Spring, Summer, July Sales, BlackFri, Winter
        var isSaleSeason = seasonalLows.Contains(month);

        // S-a redus recent?
        var recent = history.OrderByDescending(h => h.RecordedAt).Take(3).ToList();
        var trendingDown = recent.Count >= 2 && recent[0].Price < recent[^1].Price * 0.97m;

        var range = maxPrice - minPrice;
        double proximityToLow = range > 0
            ? ((double)(currentLowest - (double)minPrice) / (double)range) * 100
            : 0;

        if (currentLowest <= (double)minPrice * 1.05 || (isSaleSeason && proximityToLow < 20))
        {
            return new BuyRecommendation("buy",
                $"Prețul este la minimul istoric ({minPrice:N2} RON)! Alege magazinul cel mai ieftin." +
                (isSaleSeason ? " Sezon de reduceri activ." : ""),
                currentPrices, minPrice, maxPrice, avgPrice);
        }

        if (trendingDown || proximityToLow < 30)
        {
            return new BuyRecommendation("watch",
                $"Prețul e aproape de minim (la {proximityToLow:F0}% din interval)." +
                (isSaleSeason ? " Sezon de reduceri — urmărește-l." : " Așteaptă o reducere suplimentară."),
                currentPrices, minPrice, maxPrice, avgPrice);
        }

        if (isSaleSeason && proximityToLow < 50)
        {
            return new BuyRecommendation("wait",
                $"E sezon de reduceri, iar prețul e la {(int)proximityToLow}% din interval. Mai așteaptă.",
                currentPrices, minPrice, maxPrice, avgPrice);
        }

        return new BuyRecommendation("wait",
            $"Prețul e la {(int)proximityToLow}% față de minimul istoric de {minPrice:N2} RON. Mai bine aștepți o ofertă.",
            currentPrices, minPrice, maxPrice, avgPrice);
    }

    // ── Record price history la actualizarea unui PriceRecord ────────────────
    public async Task RecordPriceSnapshotAsync(int gameId, int storeId, decimal price, string currency)
    {
        _db.PriceHistories.Add(new PriceHistory
        {
            GameId = gameId,
            StoreId = storeId,
            Price = price,
            Currency = currency,
            RecordedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}

public record BuyRecommendation(
    string Action,
    string Message,
    List<PriceRecord> CurrentPrices,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    double? AvgPrice = null
)
{
    public string ActionColor => Action switch
    {
        "buy"   => "#10B981",
        "watch" => "#F59E0B",
        "wait"  => "#EF4444",
        _       => "#94A3B8"
    };
    public string ActionLabel => Action switch
    {
        "buy"   => "Cumpără acum",
        "watch" => "Urmărește",
        "wait"  => "Așteaptă"
    };
    public string ActionIcon => Action switch
    {
        "buy"   => Icons.Material.Filled.ShoppingCart,
        "watch" => Icons.Material.Filled.Visibility,
        "wait"  => Icons.Material.Filled.Schedule,
        _       => Icons.Material.Filled.Info
    };
}
