namespace CatsCoffee.Models;

public class AppUser
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public List<PasswordResetToken> PasswordResetTokens { get; set; } = [];
    public string? Email { get; set; }
    public UserRole Role { get; set; } = UserRole.Customer;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public UserProfile? Profile { get; set; }

    public UserPreferences? Preferences { get; set; }   
    public List<Booking> Bookings { get; set; } = [];   
    public List<CatReview> CatReviews { get; set; } = [];

    public List<CatPostComment> CatPostComments { get; set; } = [];

    public Cart? Cart { get; set; }
    public List<Order> Orders { get; set; } = [];
}