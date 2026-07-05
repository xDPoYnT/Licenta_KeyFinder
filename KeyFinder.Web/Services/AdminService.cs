using KeyFinder.Web.Data;
using KeyFinder.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KeyFinder.Web.Services;

public class AdminService
{
    private readonly AppDbContext                _db;
    private readonly UserManager<ApplicationUser> _userMgr;

    public AdminService(AppDbContext db, UserManager<ApplicationUser> userMgr)
    {
        _db      = db;
        _userMgr = userMgr;
    }

    // ── Dashboard stats ────────────────────────────────────────────────────

    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var totalUsers    = await _db.Users.CountAsync();
        var totalGames    = await _db.Games.CountAsync();
        var totalActivity = await _db.UserActivities.CountAsync();
        var totalWishlist = await _db.WishlistItems.CountAsync();

        var recentActivity = await _db.UserActivities
            .Include(a => a.User)
            .Include(a => a.Game)
            .Include(a => a.Store)
            .OrderByDescending(a => a.CreatedAt)
            .Take(20)
            .ToListAsync();

        var activityByType = await _db.UserActivities
            .GroupBy(a => a.Type)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToListAsync();

        var topGames = await _db.UserActivities
            .Where(a => a.GameId != null)
            .GroupBy(a => a.GameId)
            .Select(g => new { GameId = g.Key, Count = g.Count() })
            .OrderByDescending(g => g.Count)
            .Take(5)
            .Join(_db.Games, a => a.GameId, g => g.Id, (a, g) => new TopGameStat(g.Title, a.Count))
            .ToListAsync();

        return new DashboardStats(
            totalUsers,
            totalGames,
            totalActivity,
            totalWishlist,
            recentActivity,
            activityByType.ToDictionary(x => x.Type, x => x.Count),
            topGames
        );
    }

    // ── User management ───────────────────────────────────────────────────

    public async Task<List<UserInfo>> GetAllUsersAsync()
    {
        var users = await _db.Users
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();

        // Grab recent activities for all users in one query
        var userIds = users.Select(u => u.Id).ToList();
        var allActivities = await _db.UserActivities
            .Include(a => a.Game)
            .Include(a => a.Store)
            .Where(a => userIds.Contains(a.UserId))
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        var recentActivities = allActivities
            .GroupBy(a => a.UserId)
            .ToDictionary(g => g.Key, g => g.Take(10).ToList());

        var result = new List<UserInfo>();
        foreach (var u in users)
        {
            var roles = await _userMgr.GetRolesAsync(u);
            var act = recentActivities.GetValueOrDefault(u.Id, []);
            result.Add(new UserInfo(u, roles.ToList(), act));
        }
        return result;
    }

    public async Task<bool> SetAdminAsync(string userId, bool makeAdmin)
    {
        var user = await _userMgr.FindByIdAsync(userId);
        if (user is null) return false;

        if (makeAdmin)
            await _userMgr.AddToRoleAsync(user, "Admin");
        else
            await _userMgr.RemoveFromRoleAsync(user, "Admin");

        return true;
    }

    public async Task<bool> DeleteUserAsync(string userId)
    {
        var user = await _userMgr.FindByIdAsync(userId);
        if (user is null) return false;
        await _userMgr.DeleteAsync(user);
        return true;
    }

    // ── Activity filtered by user ────────────────────────────────────────

    public async Task<List<UserActivity>> GetUserActivitiesAsync(string? userId, int take = 50)
    {
        var query = _db.UserActivities
            .Include(a => a.User)
            .Include(a => a.Game)
            .Include(a => a.Store)
            .AsQueryable();

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(a => a.UserId == userId);

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .ToListAsync();
    }

    /// <summary>
    /// Returnează activitățile unui utilizator cu paginare + numărul total.
    /// </summary>
    public async Task<(List<UserActivity> Activities, int TotalCount)> GetUserActivitiesPagedAsync(
        string userId, int page = 1, int pageSize = 50)
    {
        var query = _db.UserActivities
            .Include(a => a.Game)
            .Include(a => a.Store)
            .Where(a => a.UserId == userId);

        var totalCount = await query.CountAsync();

        var activities = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (activities, totalCount);
    }

    // ── Activity logging ──────────────────────────────────────────────────

    public async Task LogActivityAsync(string userId, ActivityType type, int? gameId = null, int? storeId = null, decimal? price = null, string notes = "")
    {
        _db.UserActivities.Add(new UserActivity
        {
            UserId      = userId,
            Type        = type,
            GameId      = gameId,
            StoreId     = storeId,
            PriceAtTime = price,
            Notes       = notes
        });
        await _db.SaveChangesAsync();
    }
}

// ── DTOs ──────────────────────────────────────────────────────────────────

public record DashboardStats(
    int TotalUsers,
    int TotalGames,
    int TotalActivity,
    int TotalWishlist,
    List<UserActivity> RecentActivity,
    Dictionary<ActivityType, int> ActivityByType,
    List<TopGameStat> TopGames
);

public record TopGameStat(string Title, int Count);

public record UserInfo(ApplicationUser User, List<string> Roles, List<UserActivity> RecentActivities)
{
    public bool IsAdmin => Roles.Contains("Admin");
}
