namespace CatsCoffee.Models;

public class UserPreferences
{
    public int UserId { get; set; }      
    public AppUser User { get; set; } = null!;

    public float PreferFriendliness { get; set; }
    public float PreferPlayfulness { get; set; }
    public float PreferCalmness { get; set; }
    public float PreferSociability { get; set; }
    public float PreferIndependence { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}