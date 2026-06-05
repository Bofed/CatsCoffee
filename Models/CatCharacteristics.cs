namespace CatsCoffee.Models;

public class CatCharacteristics
{
    public int CatId { get; set; }          // PK + FK
    public Cat Cat { get; set; } = null!;

    // Числові “векторні” параметри для ML (приклади)
    public float Friendliness { get; set; }     // 0..1 або 0..10
    public float Playfulness { get; set; }
    public float Calmness { get; set; }
    public float Sociability { get; set; }
    public float Independence { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}