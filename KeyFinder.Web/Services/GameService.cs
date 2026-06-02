using KeyFinder.Web.Data;
using KeyFinder.Web.Models;
using Microsoft.EntityFrameworkCore;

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
}
