
using System.Text.RegularExpressions;
using BookingAPI.DTOs;

namespace BookingAPI.Services;

public sealed class ChatbotService(
    IFacilityService facilityService,
    EventService eventService)
{
    public async Task<ChatbotResponse> AskAsync(
        string message,
        CancellationToken ct = default)
    {
        var text = message.Trim().ToLowerInvariant();

        bool asksAboutEvents =
            text.Contains("event") ||
            text.Contains("workshop") ||
            text.Contains("speaker") ||
            text.Contains("seminar");

        bool asksAboutFacilities =
           text.Contains("room") ||
           text.Contains("lab") ||
           text.Contains("facilit") ||
           text.Contains("available") ||
           text.Contains("capacity") ||
           text.Contains("booking");

        // Identify the question's topic.
        if (asksAboutEvents)
            return await SearchEventsAsync(text, ct);

        if (asksAboutFacilities)
            return await SearchFacilitiesAsync(text, ct);

        return new ChatbotResponse(
            "Hello! I'm your Campus Assistant. " +
            "I can help you find available rooms, labs, " +
            "campus events, and workshops. What would you like to know?",
            "General",
            Array.Empty<ChatbotSuggestion>());
    }

    private async Task<ChatbotResponse> SearchFacilitiesAsync(
        string text,
        CancellationToken ct)
    {
        int? capacity = ExtractCapacity(text);
        DateOnly? date = ExtractDate(text);

        string? keyword = null;

        if (text.Contains("lab"))
            keyword = "lab";
        else if (text.Contains("computer"))
            keyword = "computer";

        var request = new FacilitySearchRequest
        {
            Keyword = keyword,
            Capacity = capacity,
            Date = date
        };

        var facilities = await facilityService.SearchAsync(request, ct);

        // Only show facilities marked as available.
        var available = facilities
            .Where(f => f.Status == "Available")
            .ToList();

        if (available.Count == 0)
        {
            return new ChatbotResponse(
                "Sorry, I couldn't find any matching available facilities. " +
                "Try changing the date or capacity.",
                "Facilities",
                Array.Empty<ChatbotSuggestion>());
        }

        var suggestions = available.Select(f =>
            new ChatbotSuggestion(
                f.Name,
                $"Type: {f.Type} | Capacity: {f.Capacity} | " +
                $"Location: {f.Location}" +
                (f.AvailableSlots != null
                    ? " | Available slots: " +
                      string.Join(", ", f.AvailableSlots.Select(s =>
                          $"{s.StartTime:HH:mm}-{s.EndTime:HH:mm}"))
                    : ""),
                f.Type
            )).ToList();

        return new ChatbotResponse(
            $"I found {available.Count} matching available facility/facilities:",
            "Facilities",
            suggestions);
    }

    private async Task<ChatbotResponse> SearchEventsAsync(
        string text,
        CancellationToken ct)
    {
        var request = new EventSearchRequest
        {
            Keyword = text.Contains("workshop") ? "workshop" : null,
            Date = ExtractDate(text)
        };

        var events = await eventService.SearchAsync(request, ct);

        if (events.Count == 0)
        {
            return new ChatbotResponse(
                "Sorry, I couldn't find any matching events. " +
                "Try another date or ask about a different event.",
                "Events",
                Array.Empty<ChatbotSuggestion>());
        }

        var suggestions = events.Select(e =>
            new ChatbotSuggestion(
                e.Title,
                $"{e.Category} | {e.Building}, {e.Room} | " +
                $"{e.StartTime:dd MMM yyyy HH:mm} - {e.EndTime:HH:mm}" +
                (e.Speaker != null
                    ? $" | Speaker: {e.Speaker.Name}"
                    : ""),
                e.Category
            )).ToList();

        return new ChatbotResponse(
            $"I found {events.Count} matching campus event(s):",
            "Events",
            suggestions);
    }


    private static int? ExtractCapacity(string text)
    {
        var match = Regex.Match(
            text,
            @"\b(?:for\s+|capacity(?:\s+of)?\s+)(\d{1,4})\b|\b(\d{1,4})\s+(?:people|students|persons)\b");

        if (!match.Success)
            return null;

        var number = match.Groups[1].Success
            ? match.Groups[1].Value
            : match.Groups[2].Value;

        return int.TryParse(number, out int capacity)
            ? capacity
            : null;
    }

    private static DateOnly? ExtractDate(string text)
    {
        if (text.Contains("tomorrow"))
            return DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        if (text.Contains("today"))
            return DateOnly.FromDateTime(DateTime.Today);

        return null;
    }
}
