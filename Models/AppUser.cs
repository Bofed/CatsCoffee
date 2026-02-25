namespace CatsCoffee.Models;

public class AppUser
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Customer;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public UserProfile? Profile { get; set; }   // <-- добавь

    public Cart? Cart { get; set; }
    public List<Order> Orders { get; set; } = [];
}