namespace CatsCoffee.Models;

public class Booking
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    public int CafeLocationId { get; set; }
    public CafeLocation CafeLocation { get; set; } = null!;

    public DateTime StartAtUtc { get; set; }
    public int DurationMinutes { get; set; }
    public int GuestsCount { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Created;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string? Notes { get; set; }
}

public enum BookingStatus
{
    Created = 1,
    Confirmed = 2,
    Cancelled = 3,
    Completed = 4
}