using System.ComponentModel.DataAnnotations;
using SmartCampusBooking;

namespace BookingMVC.Models;

public sealed record EventSpeaker(string Name, string? Biography);

public sealed record EventListItem(int Id, string Title, string Category, string Building, string Room,
    string? Description, DateTimeOffset StartTime, DateTimeOffset EndTime, EventSpeaker? Speaker)
{
    public DateTimeOffset LocalStart => CampusTime.ToLocal(StartTime);
    public DateTimeOffset LocalEnd => CampusTime.ToLocal(EndTime);
}

public sealed class EventSearchForm
{
    [StringLength(160)] public string? Keyword { get; set; }
    [StringLength(80)] public string? Category { get; set; }
    [StringLength(120)] public string? Building { get; set; }
    public DateOnly? Date { get; set; }
    public string? Month { get; set; }
}

public sealed record EventCalendarDay(DateOnly Date, IReadOnlyList<EventListItem> Events);

public sealed record EventDiscoveryPage(EventSearchForm Filters, DateOnly Month,
    IReadOnlyList<EventListItem> Events, IReadOnlyList<EventCalendarDay> Days);

public sealed class EventEditForm : IValidatableObject
{
    [Required, StringLength(160)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(80)] public string Category { get; set; } = string.Empty;
    [Required, StringLength(120)] public string Building { get; set; } = string.Empty;
    [Required, StringLength(120)] public string Room { get; set; } = string.Empty;
    [StringLength(2000)] public string? Description { get; set; }
    [Required, Display(Name = "Starts")] public DateTime? StartTime { get; set; }
    [Required, Display(Name = "Ends")] public DateTime? EndTime { get; set; }
    [StringLength(160), Display(Name = "Speaker name")] public string? SpeakerName { get; set; }
    [StringLength(1200), Display(Name = "Speaker biography")] public string? SpeakerBiography { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime >= EndTime)
            yield return new ValidationResult("End time must be after the start time.", [nameof(EndTime)]);
        if (StartTime is DateTime start && CampusTime.Zone.IsInvalidTime(start))
            yield return new ValidationResult("This start time does not occur in Cairo. Choose another time.", [nameof(StartTime)]);
        if (EndTime is DateTime end && CampusTime.Zone.IsInvalidTime(end))
            yield return new ValidationResult("This end time does not occur in Cairo. Choose another time.", [nameof(EndTime)]);
        if (!string.IsNullOrWhiteSpace(SpeakerBiography) && string.IsNullOrWhiteSpace(SpeakerName))
            yield return new ValidationResult("Enter the speaker's name to include a biography.", [nameof(SpeakerName)]);
    }
}
