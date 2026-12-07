using System.Globalization;
using System.Text;

namespace BookingAPI.Services;

internal static class CalendarExport
{
    internal const string ContentType = "text/calendar; charset=utf-8";

    internal static byte[] Create(string uid, string title, string location, string? description,
        DateTimeOffset start, DateTimeOffset end, DateTimeOffset stamp)
    {
        var lines = new List<string>
        {
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            "PRODID:-//Smart Campus Booking//Campus Calendar//EN",
            "BEGIN:VEVENT",
            $"UID:{uid}@smartcampusbooking.local",
            $"DTSTAMP:{Timestamp(stamp)}",
            $"DTSTART:{Timestamp(start)}",
            $"DTEND:{Timestamp(end)}",
            $"SUMMARY:{Escape(title)}",
            $"LOCATION:{Escape(location)}"
        };
        if (!string.IsNullOrWhiteSpace(description))
            lines.Add($"DESCRIPTION:{Escape(description)}");
        lines.Add("END:VEVENT");
        lines.Add("END:VCALENDAR");

        var body = new StringBuilder();
        foreach (var line in lines)
        {
            var width = 0;
            foreach (var rune in line.EnumerateRunes())
            {
                if (width + rune.Utf8SequenceLength > 75)
                {
                    body.Append("\r\n ");
                    width = 1;
                }
                body.Append(rune.ToString());
                width += rune.Utf8SequenceLength;
            }
            body.Append("\r\n");
        }
        return Encoding.UTF8.GetBytes(body.ToString());
    }

    private static string Timestamp(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private static string Escape(string value) =>
        new string(value.Where(c => !char.IsControl(c) || c is '\r' or '\n' or '\t').ToArray())
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace(",", "\\,", StringComparison.Ordinal)
            .Replace(";", "\\;", StringComparison.Ordinal)
            .ReplaceLineEndings("\\n");
}
