
using BookingMVC.Models;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookingMVC.Controllers
{
    [Authorize(Roles = "Student,Faculty")]
    public class BookingsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public BookingsController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> CreateAsync()
        {
           
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateBookingViewModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            using var client = await GetAuthorizedClient();
            if (client is null) return Challenge();

            using var response = await client.PostAsJsonAsync("api/bookings", model, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized) return Challenge();
            if (response.StatusCode == HttpStatusCode.Forbidden) return Forbid();


            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<BookingResponse>(ct);

                TempData["SuccessMessage"] =
                    $"Booking created successfully! Your Booking ID is {result?.BookingId}.";

                return RedirectToAction("MyBookings");
            }

            var errorMessage = (int)response.StatusCode >= 500
                ? "The booking could not be saved. Please try again."
                : await response.Content.ReadAsStringAsync(ct);

            ModelState.AddModelError(string.Empty, errorMessage);

            return View(model);
        }

        private async Task<HttpClient?> GetAuthorizedClient()
        {
            var token = await HttpContext.GetTokenAsync("access_token");

            if (string.IsNullOrEmpty(token))
                return null;

            var client = _httpClientFactory.CreateClient("BookingApi");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            return client;
        }

        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            var client = await GetAuthorizedClient();

            if (client == null)
                return Challenge();

            var response = await client.GetAsync(
                "api/bookings/my-bookings");

            if (!response.IsSuccessStatusCode)
            {
                ViewBag.ErrorMessage =
                    await response.Content.ReadAsStringAsync();

                return View(new List<BookingViewModel>());
            }

            var bookings = await response.Content
                .ReadFromJsonAsync<List<BookingViewModel>>();

            using var eventsResponse = await client.GetAsync("api/events/my-registrations");
            if (eventsResponse.IsSuccessStatusCode)
                ViewBag.EventRegistrations = await eventsResponse.Content
                    .ReadFromJsonAsync<List<EventRegistrationViewModel>>();
            else
                ViewBag.ErrorMessage = "Your event bookings could not be loaded.";

            return View(bookings ?? new List<BookingViewModel>());
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Calendar(int id, CancellationToken ct)
        {
            using var client = await GetAuthorizedClient();
            if (client == null) return Challenge();

            using var response = await client.GetAsync($"api/bookings/{id}/calendar", ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return NotFound();
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized) return Challenge();
            if (!response.IsSuccessStatusCode) return StatusCode(502);

            return File(await response.Content.ReadAsByteArrayAsync(ct),
                "text/calendar; charset=utf-8", $"room-booking-{id}.ics");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var client = await GetAuthorizedClient();

            if (client == null)
                return Challenge();

            var response = await client.PutAsync(
                $"api/bookings/{id}/cancel", null);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] =
                    "Booking cancelled successfully!";
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();

                TempData["ErrorMessage"] = error;
            }

            return RedirectToAction(nameof(MyBookings));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelEvent(int eventId)
        {
            using var client = await GetAuthorizedClient();
            if (client == null) return Challenge();

            using var response = await client.PutAsync($"api/events/{eventId}/register/cancel", null);

            if (response.IsSuccessStatusCode)
                TempData["SuccessMessage"] = "Event booking cancelled successfully!";
            else
                TempData["ErrorMessage"] = await response.Content.ReadAsStringAsync();

            return RedirectToAction(nameof(MyBookings));
        }


    }

    public class BookingResponse
    {
        public string? Message { get; set; }
        public int BookingId { get; set; }
        public string? FacilityName { get; set; }
    }
}
