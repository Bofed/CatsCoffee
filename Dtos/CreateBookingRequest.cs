namespace CatsCoffee.Dtos;

public class CreateBookingRequest
{
    public int CafeLocationId { get; set; }
    public DateTime StartAtUtc { get; set; }
    public int DurationMinutes { get; set; }
    public int GuestsCount { get; set; }
    public string? Notes { get; set; }
}