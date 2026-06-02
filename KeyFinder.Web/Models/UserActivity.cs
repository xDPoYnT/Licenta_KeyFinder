namespace KeyFinder.Web.Models;

public enum ActivityType
{
    AffiliateLinkClick,
    WishlistAdd,
    WishlistRemove,
    GameView,
    PriceAlert
}

public class UserActivity
{
    public int          Id           { get; set; }
    public string       UserId       { get; set; } = string.Empty;
    public int?         GameId       { get; set; }
    public int?         StoreId      { get; set; }
    public ActivityType Type         { get; set; }
    public decimal?     PriceAtTime  { get; set; }
    public string       Notes        { get; set; } = string.Empty;
    public DateTime     CreatedAt    { get; set; } = DateTime.UtcNow;

    public ApplicationUser? User  { get; set; }
    public Game?            Game  { get; set; }
    public Store?           Store { get; set; }
}
