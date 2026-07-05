using System.ComponentModel.DataAnnotations;

namespace KeyFinder.Web.Models;

public class GenreCategory
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}