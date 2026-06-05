namespace CatsCoffee.Models;

public class Cat
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string AgeText { get; set; } = "";
    public string Color { get; set; } = "";
    public string Features { get; set; } = "";
    public string Likes { get; set; } = "";
    public int SortOrder { get; set; }

    public CatCharacteristics? Characteristics { get; set; } 
    public List<CatReview> Reviews { get; set; } = [];       
}