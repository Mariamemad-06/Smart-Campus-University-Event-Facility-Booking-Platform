namespace SmartCampusBooking;

internal static class CampusTime
{
    internal static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    internal static DateTimeOffset ToLocal(DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, Zone);

    internal static DateTimeOffset ToUtc(DateTime wallTime)
    {
        wallTime = DateTime.SpecifyKind(wallTime, DateTimeKind.Unspecified);
        return new DateTimeOffset(wallTime, Zone.GetUtcOffset(wallTime)).ToUniversalTime();
    }

    internal static DateTimeOffset StartOfDay(DateOnly date) => ToUtc(date.ToDateTime(TimeOnly.MinValue));
}
