namespace KeyFinder.Web.Models;

/// <summary>
/// Categorie de platformă pe care poate rula un joc (ex: PC, PS5, Xbox Series X, Nintendo Switch).
/// </summary>
public class PlatformCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}