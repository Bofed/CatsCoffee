namespace CatsCoffee.Models;

public class UserProfile
{
    public int UserId { get; set; }          // PK + FK
    public AppUser User { get; set; } = null!;

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime? BirthDate { get; set; } // можно DateTime? если так проще
    public string? Address { get; set; }
}