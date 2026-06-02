using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KeyFinder.Web.Models;

/// <summary>
/// Înregistrare de preț: prețul unui joc la un anumit magazin, la un moment dat.
/// Conține și proprietățile derivate GVI și CostPerHour.
/// </summary>
public class PriceRecord
{
    public int Id { get; set; }

    public int GameId { get; set; }
    public Game Game { get; set; } = null!;

    public int StoreId { get; set; }
    public Store Store { get; set; } = null!;

    /// <summary>
    /// Prețul curent în RON. Stocat ca decimal pentru precizie monetară
    /// (evitarea erorilor de reprezentare IEEE 754 specifice float/double).
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal CurrentPrice { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = "RON";

    [MaxLength(1000)]
    public string AffiliateLink { get; set; } = string.Empty;

    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

    public bool IsAvailable { get; set; } = true;

    // ─── Proprietăți derivate (calculate, nu stocate în BD) ───────────────

    /// <summary>
    /// GVI = EstimatedGameplayHours / CurrentPrice
    /// Returnează null pentru jocuri F2P (preț=0) → evitare împărțire la zero.
    /// Un GVI mai mare = ROI mai bun pentru utilizator.
    /// </summary>
    [NotMapped]
    public double? GameplayValueIndex =>
        Game is null ? null :
        Game.IsFreeToPlay || CurrentPrice == 0
            ? null
            : Game.EstimatedGameplayHours / (double)CurrentPrice;

    /// <summary>
    /// Costul unui RON de divertisment (inversul GVI).
    /// Ex: 0.39 RON/oră înseamnă că o oră de gameplay costă 0.39 RON.
    /// </summary>
    [NotMapped]
    public decimal? CostPerHour =>
        Game is null || Game.EstimatedGameplayHours == 0 || CurrentPrice == 0
            ? null
            : CurrentPrice / (decimal)Game.EstimatedGameplayHours;
}
