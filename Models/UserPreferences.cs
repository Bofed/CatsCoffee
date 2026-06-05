namespace CatsCoffee.Models;

public class UserPreferences
{
    public int UserId { get; set; }         // PK + FK
    public AppUser User { get; set; } = null!;

    // “Вектор” вподобань користувача (приклади)
    public float PreferFriendliness { get; set; }
    public float PreferPlayfulness { get; set; }
    public float PreferCalmness { get; set; }
    public float PreferSociability { get; set; }
    public float PreferIndependence { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}