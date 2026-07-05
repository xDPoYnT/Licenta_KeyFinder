using Microsoft.AspNetCore.Identity;

namespace KeyFinder.Web.Models;

public class ApplicationUser : IdentityUser
{
    public string DisplayName   { get; set; } = string.Empty;
    public string? AvatarUrl    { get; set; }
    public DateTime CreatedAt   { get; set; } = DateTime.UtcNow;
    public DateTime? LastLogin  { get; set; }

    public ICollection<WishlistItem>  WishlistItems  { get; set; } = [];
    public ICollection<UserActivity>  Activities     { get; set; } = [];
}
