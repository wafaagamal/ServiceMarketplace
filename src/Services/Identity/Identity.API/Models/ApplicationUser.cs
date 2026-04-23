using Microsoft.AspNetCore.Identity;
using Shared.Contracts.Enums;

namespace Identity.API.Models;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public UserType UserType { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double Rating { get; set; } = 0;
    public int TotalReviews { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
    
    // Provider-specific fields
    public List<string>? ServiceCategories { get; set; }
    public string? Bio { get; set; }
    public decimal? HourlyRate { get; set; }
}
