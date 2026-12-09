
using BookingAPI.DTOs;
using BookingAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingAPI.Controllers;

[ApiController]
[Route("api/chatbot")]
[Authorize(Roles = "Student,Faculty,Admin")]
public sealed class ChatbotController(ChatbotService service) : ControllerBase
{
    [HttpPost("ask")]
    public async Task<ActionResult<ChatbotResponse>> Ask(
        [FromBody] ChatbotAskRequest request,
        CancellationToken ct)
    {
        var response = await service.AskAsync(request.Message, ct);

        return Ok(response);
    }
}
