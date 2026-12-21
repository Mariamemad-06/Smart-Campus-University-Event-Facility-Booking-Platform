namespace BookingAPI.Models;

public sealed class CampusEvent
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Building { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset EndTime { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Speaker? Speaker { get; set; }
    public int Capacity { get; set; } = 30;
}
