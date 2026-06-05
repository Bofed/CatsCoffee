namespace CatsCoffee.Models;

public class CatReview
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public int CatId { get; set; }
    public Cat Cat { get; set; } = null!;

    public int Rating { get; set; }            // напр. 1..5
    public string Text { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}