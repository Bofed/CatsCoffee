namespace CatsCoffee.Models;

public class MenuItem
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string Ingredients { get; set; } = "";
    public string Price { get; set; } = "";
    public int SortOrder { get; set; }
}