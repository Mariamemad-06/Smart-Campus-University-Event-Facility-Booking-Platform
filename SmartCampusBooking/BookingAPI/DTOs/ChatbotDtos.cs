
using System.ComponentModel.DataAnnotations;

namespace BookingAPI.DTOs;

public sealed class ChatbotAskRequest
{
    [Required]
    [StringLength(500, MinimumLength = 2)]
    public string Message { get; set; } = string.Empty;
}

public sealed record ChatbotSuggestion(
    string Title,
    string Details,
    string? Category = null
);

public sealed record ChatbotResponse(
    string Reply,
    string Intent,
    IReadOnlyList<ChatbotSuggestion> Suggestions
);
