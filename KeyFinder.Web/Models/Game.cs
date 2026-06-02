using System.ComponentModel.DataAnnotations;

namespace KeyFinder.Web.Models;

/// <summary>
/// Entitate principală: un joc video urmărit de platforma KeyFinder.
/// </summary>
public class Game
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Ediția / versiunea jocului (ex: "Java Edition", "Bedrock Edition", "Enhanced", "Premium").
    /// Null = ediție unică/standard fără denumire specială.
    /// </summary>
    [MaxLength(100)]
    public string? Edition { get; set; }

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Ore medii de gameplay (sursa: HowLongToBeat.com).
    /// Folosit în formula GVI = EstimatedGameplayHours / Price.
    /// </summary>
    public double EstimatedGameplayHours { get; set; }

    [MaxLength(100)]
    public string Genre { get; set; } = string.Empty;

    /// <summary>
    /// Taguri separate prin virgulă: ex "RPG, Open World, Fantasy, Dark"
    /// Folosite pentru filtrare și afișare ca chips-uri în UI.
    /// </summary>
    [MaxLength(500)]
    public string Tags { get; set; } = string.Empty;

    /// <summary>Studio dezvoltator: ex "CD PROJEKT RED"</summary>
    [MaxLength(200)]
    public string Developer { get; set; } = string.Empty;

    /// <summary>Publisher/distribuitor: ex "CD PROJEKT"</summary>
    [MaxLength(200)]
    public string Publisher { get; set; } = string.Empty;

    /// <summary>
    /// Tipul cheii vândute pe key sites, ex: "Steam Key", "GOG Key", "Epic Key", "Xbox Key"
    /// </summary>
    [MaxLength(100)]
    public string KeyType { get; set; } = "Steam Key";

    [MaxLength(500)]
    public string HeaderImageUrl { get; set; } = string.Empty;

    /// <summary>
    /// Flag special pentru jocuri Free-to-Play.
    /// Previne împărțirea la zero în calculul GVI.
    /// </summary>
    public bool IsFreeToPlay { get; set; }

    public int? MetacriticScore { get; set; }

    /// <summary>
    /// Platformele pe care e disponibil jocul, separate prin " / ".
    /// Ex: "PC", "PC / PS5", "PC / PS5 / Xbox Series X / Nintendo Switch"
    /// </summary>
    [MaxLength(200)]
    public string Platforms { get; set; } = "PC";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<PriceRecord> PriceRecords { get; set; } = new List<PriceRecord>();
}
