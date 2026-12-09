
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BookingMVC.Controllers
{
    [Authorize]
    public class ChatbotController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public ChatbotController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpPost]
        public async Task<IActionResult> Ask(
            [FromBody] ChatbotAskRequest? request)
        {
            if (string.IsNullOrWhiteSpace(request?.Message))
                return BadRequest("Message cannot be empty.");

            // Retrieve the JWT token stored during login.
            var token = await HttpContext.GetTokenAsync("access_token");

            if (string.IsNullOrEmpty(token))
                return Unauthorized();

            // Connect to BookingAPI.
            var client = _httpClientFactory.CreateClient("BookingApi");

            // Attach the JWT token to the request.
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            try
            {
                // Forward the user's message to the chatbot API.
                var response = await client.PostAsJsonAsync(
                    "api/chatbot/ask",
                    new { Message = request.Message });

                var content = await response.Content.ReadAsStringAsync();

                // Return the API response to the frontend.
                return new ContentResult
                {
                    Content = content,
                    ContentType = "application/json",
                    StatusCode = (int)response.StatusCode
                };
            }
            catch (HttpRequestException)
            {
                return StatusCode(
                    503,
                    "Chatbot service is currently unavailable.");
            }
        }

        // Represents the message received from the chatbot interface.
        public class ChatbotAskRequest
        {
            public string Message { get; set; } = string.Empty;
        }
    }
}
