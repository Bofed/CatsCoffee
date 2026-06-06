namespace CatsCoffee.Models;

public class CatPost
{
    public int Id { get; set; }

    public int CatId { get; set; }
    public Cat Cat { get; set; } = null!;

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public string Title { get; set; } = "";
    public string Text { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public List<CatPostComment> Comments { get; set; } = [];
}