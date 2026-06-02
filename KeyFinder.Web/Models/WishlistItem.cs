namespace KeyFinder.Web.Models;

public class WishlistItem
{
    public int    Id          { get; set; }
    public string UserId      { get; set; } = string.Empty;
    public int    GameId      { get; set; }
    public decimal? AlertPrice { get; set; }
    public DateTime AddedAt   { get; set; } = DateTime.UtcNow;

    public ApplicationUser? User { get; set; }
    public Game?            Game { get; set; }
}
