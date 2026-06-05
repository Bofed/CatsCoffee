namespace CatsCoffee.Models;

public class CafeLocation
{
    public int Id { get; set; }

    public string Key { get; set; } = "";       // зручно для UI/конфігів
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";

    // Leaflet/OSRM: широта/довгота
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public int SortOrder { get; set; }
}