namespace CatsCoffee.Models;

public class UserProfile
{
    public int UserId { get; set; }         
    public AppUser User { get; set; } = null!;

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime? BirthDate { get; set; } 
    public string? Address { get; set; }
}