using SmartCampusBooking;

namespace BookingMVC.Models;

public sealed record EventRegistrationViewModel(int Id, int EventId, string Title, string Building,
    string Room, DateTimeOffset StartTime, DateTimeOffset EndTime, string Status)
{
    public DateTimeOffset LocalStart => CampusTime.ToLocal(StartTime);
    public DateTimeOffset LocalEnd => CampusTime.ToLocal(EndTime);
}