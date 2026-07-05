namespace KeyFinder.Web.Models;

public class PriceHistory
{
    public int     Id        { get; set; }
    public int     GameId    { get; set; }
    public int     StoreId   { get; set; }
    public decimal Price     { get; set; }
    public string  Currency  { get; set; } = "RON";
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

    public Game  Game  { get; set; } = null!;
    public Store Store { get; set; } = null!;
}