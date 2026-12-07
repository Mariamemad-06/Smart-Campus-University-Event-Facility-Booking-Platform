namespace BookingAPI.Models;

public sealed class Speaker
{
    public int EventId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Biography { get; set; }
}
