namespace CatsCoffee.Models;

public class CatPostComment
{
    public int Id { get; set; }

    public int PostId { get; set; }
    public CatPost Post { get; set; } = null!;

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public string Text { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
}