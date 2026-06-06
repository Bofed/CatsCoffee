namespace CatsCoffee.Models;

public class MemeCat
{
    public int Id { get; set; }

    public string Name { get; set; } = "";
    public string ImagePath { get; set; } = "";
    public string Description { get; set; } = "";

    public string EmbeddingJson { get; set; } = "";
}