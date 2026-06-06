namespace CatsCoffee.Models;

public class CatCharacteristics
{
    public int CatId { get; set; }          
    public Cat Cat { get; set; } = null!;

    public float Friendliness { get; set; }  
    public float Playfulness { get; set; }
    public float Calmness { get; set; }
    public float Sociability { get; set; }
    public float Independence { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}