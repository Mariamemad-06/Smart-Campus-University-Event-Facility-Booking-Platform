using System.ComponentModel.DataAnnotations;

namespace BookingAPI.DTOs;

public sealed class EventWriteRequest : IValidatableObject
{
    [Required, StringLength(160)] public string Title { get; set; } = string.Empty;
    [Required, StringLength(80)] public string Category { get; set; } = string.Empty;
    [Required, StringLength(120)] public string Building { get; set; } = string.Empty;
    [Required, StringLength(120)] public string Room { get; set; } = string.Empty;
    [StringLength(2000)] public string? Description { get; set; }
    [Required] public DateTimeOffset? StartTime { get; set; }
    [Required] public DateTimeOffset? EndTime { get; set; }
    public SpeakerRequest? Speaker { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime >= EndTime)
            yield return new ValidationResult("End time must be after the start time.", [nameof(EndTime)]);
    }
}

public sealed class SpeakerRequest
{
    [Required, StringLength(160)] public string Name { get; set; } = string.Empty;
    [StringLength(1200)] public string? Biography { get; set; }
}

public sealed class EventSearchRequest : IValidatableObject
{
    [StringLength(160)] public string? Keyword { get; set; }
    [StringLength(80)] public string? Category { get; set; }
    [StringLength(120)] public string? Building { get; set; }
    public DateOnly? Date { get; set; }
    public DateOnly? Month { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Date.HasValue && Month.HasValue)
            yield return new ValidationResult("Choose a date or a month.", [nameof(Date), nameof(Month)]);
        if (Date is { Year: 1 or 9999 } || Month is { Year: 1 or 9999 })
            yield return new ValidationResult("Choose a date or month between years 0002 and 9998.",
                [nameof(Date), nameof(Month)]);
    }
}

public sealed record SpeakerResponse(string Name, string? Biography);

public sealed record EventResponse(
    int Id, string Title, string Category, string Building, string Room,
    string? Description, DateTimeOffset StartTime, DateTimeOffset EndTime,
    SpeakerResponse? Speaker);
