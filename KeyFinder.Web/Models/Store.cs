using System.ComponentModel.DataAnnotations;

namespace KeyFinder.Web.Models;

/// <summary>
/// Magazin digital de unde se extrag prețuri (Steam, Kinguin, CDKeys etc.)
/// </summary>
public class Store
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string StoreName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string BaseUrl { get; set; } = string.Empty;

    [MaxLength(500)]
    public string LogoEmoji { get; set; } = "🛒";

    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<PriceRecord> PriceRecords { get; set; } = new List<PriceRecord>();
}
