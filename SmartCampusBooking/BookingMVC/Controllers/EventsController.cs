using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using BookingMVC.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using SmartCampusBooking;

namespace BookingMVC.Controllers;

[Authorize(Roles = "Student,Faculty,Admin")]
public sealed class EventsController(IHttpClientFactory factory) : Controller
{
    [HttpGet("/events")]
    public async Task<IActionResult> Index([FromQuery] EventSearchForm filters, CancellationToken ct)
    {
        var selectedDate = filters.Date ?? DateOnly.FromDateTime(CampusTime.ToLocal(DateTimeOffset.UtcNow).DateTime);
        var month = new DateOnly(selectedDate.Year, selectedDate.Month, 1);
        if (filters.Date is null && !string.IsNullOrEmpty(filters.Month) &&
            !DateOnly.TryParseExact($"{filters.Month}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out month))
            ModelState.AddModelError(nameof(filters.Month), "Choose a valid month.");
        if (month.Year is 1 or 9999)
            ModelState.AddModelError(nameof(filters.Month), "Choose a date or month between years 0002 and 9998.");

        if (!ModelState.IsValid)
            return View(new EventDiscoveryPage(filters, new DateOnly(selectedDate.Year, selectedDate.Month, 1), [], []));

        var query = new Dictionary<string, string?>
        {
            ["keyword"] = filters.Keyword,
            ["category"] = filters.Category,
            ["building"] = filters.Building,
            [filters.Date.HasValue ? "date" : "month"] =
                (filters.Date ?? month).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

        var url = QueryHelpers.AddQueryString("api/events/search", query);
        return await WithApiAsync(async client =>
        {
            using var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode) return ApiError(response);

            var items = await response.Content.ReadFromJsonAsync<List<EventListItem>>(ct) ?? [];
            var days = new List<EventCalendarDay>();
            var nextMonth = month.AddMonths(1);
            for (var day = month; day < nextMonth; day = day.AddDays(1))
            {
                var start = CampusTime.StartOfDay(day);
                var end = CampusTime.StartOfDay(day.AddDays(1));
                var dayEvents = filters.Date is null || filters.Date == day
                    ? items.Where(item => item.StartTime < end && item.EndTime > start).ToList()
                    : [];
                days.Add(new EventCalendarDay(day, dayEvents));
            }
            return View(new EventDiscoveryPage(filters, month, items, days));
        }, ct);
    }

    [HttpGet("/events/{id:int}/calendar")]
    public Task<IActionResult> Calendar(int id, CancellationToken ct) =>
        WithApiAsync(async client =>
        {
            using var response = await client.GetAsync($"api/events/{id}/calendar", ct);
            if (!response.IsSuccessStatusCode) return ApiError(response);

            return File(await response.Content.ReadAsByteArrayAsync(ct),
                "text/calendar; charset=utf-8", $"campus-event-{id}.ics");
        }, ct);

    [HttpGet("/admin/events")]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> Manage(CancellationToken ct) =>
        WithApiAsync(async client =>
        {
            using var response = await client.GetAsync("api/admin/events", ct);
            if (!response.IsSuccessStatusCode) return ApiError(response);
            return View(await response.Content.ReadFromJsonAsync<List<EventListItem>>(ct) ?? []);
        }, ct);

    [HttpGet("/admin/events/create")]
    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View("Form", new EventEditForm());

    [HttpPost("/admin/events/create")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(EventEditForm form, CancellationToken ct) => SaveAsync(null, form, ct);

    [HttpGet("/admin/events/{id:int}/edit")]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> Edit(int id, CancellationToken ct) =>
        ReadForAdminAsync(id, item => Form(id, new EventEditForm
        {
            Title = item.Title,
            Category = item.Category,
            Building = item.Building,
            Room = item.Room,
            Description = item.Description,
            StartTime = item.LocalStart.DateTime,
            EndTime = item.LocalEnd.DateTime,
            SpeakerName = item.Speaker?.Name,
            SpeakerBiography = item.Speaker?.Biography
        }), ct);

    [HttpPost("/admin/events/{id:int}/edit")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(int id, EventEditForm form, CancellationToken ct) => SaveAsync(id, form, ct);

    [HttpGet("/admin/events/{id:int}/delete")]
    [Authorize(Roles = "Admin")]
    public Task<IActionResult> Delete(int id, CancellationToken ct) =>
        ReadForAdminAsync(id, item => View("Delete", item), ct);

    [HttpPost("/admin/events/{id:int}/delete")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    [ActionName(nameof(Delete))]
    public Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct) =>
        WithApiAsync(async client =>
        {
            using var response = await client.DeleteAsync($"api/admin/events/{id}", ct);
            if (!response.IsSuccessStatusCode) return ApiError(response);
            TempData["EventStatus"] = "Event deleted.";
            return RedirectToAction(nameof(Manage));
        }, ct);

    private Task<IActionResult> ReadForAdminAsync(int id, Func<EventListItem, IActionResult> render, CancellationToken ct) =>
        WithApiAsync(async client =>
        {
            using var response = await client.GetAsync($"api/admin/events/{id}", ct);
            if (!response.IsSuccessStatusCode) return ApiError(response);
            var item = await response.Content.ReadFromJsonAsync<EventListItem>(ct);
            return item is null ? StatusCode(502, "The event service returned an empty response.") : render(item);
        }, ct);

    private ViewResult Form(int? id, EventEditForm form)
    {
        ViewData["EventId"] = id;
        return View("Form", form);
    }

    private async Task<IActionResult> SaveAsync(int? id, EventEditForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return Form(id, form);

        return await WithApiAsync(async client =>
        {
            var payload = new
            {
                form.Title, form.Category, form.Building, form.Room, form.Description,
                StartTime = CampusTime.ToUtc(form.StartTime!.Value),
                EndTime = CampusTime.ToUtc(form.EndTime!.Value),
                Speaker = string.IsNullOrWhiteSpace(form.SpeakerName)
                    ? null
                    : new EventSpeaker(form.SpeakerName, form.SpeakerBiography)
            };
            using var response = id is int eventId
                ? await client.PutAsJsonAsync($"api/admin/events/{eventId}", payload, ct)
                : await client.PostAsJsonAsync("api/admin/events", payload, ct);
            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ct);
                foreach (var message in problem?.Errors.Values.SelectMany(messages => messages) ?? [])
                    ModelState.AddModelError(string.Empty, message);
                if (ModelState.IsValid)
                    ModelState.AddModelError(string.Empty, "The event service could not save these details.");
                return Form(id, form);
            }
            if (!response.IsSuccessStatusCode) return ApiError(response);

            TempData["EventStatus"] = id.HasValue ? "Event updated." : "Event created.";
            return RedirectToAction(nameof(Manage));
        }, ct);
    }

    private async Task<IActionResult> WithApiAsync(Func<HttpClient, Task<IActionResult>> action, CancellationToken ct)
    {
        var token = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(token)) return Challenge();

        using var client = factory.CreateClient("BookingApi");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            return await action(client);
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, "The event service is unavailable. Please try again.");
        }
        catch (JsonException)
        {
            return StatusCode(502, "The event service returned an unexpected response.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return StatusCode(504, "The event service did not respond in time.");
        }
    }

    private IActionResult ApiError(HttpResponseMessage response) => response.StatusCode switch
    {
        HttpStatusCode.Unauthorized => Challenge(),
        HttpStatusCode.Forbidden => Forbid(),
        HttpStatusCode.NotFound => NotFound(),
        _ => StatusCode(502, "The event service could not complete this request.")
    };

    [HttpPost("/events/{id:int}/register")]
    [Authorize(Roles = "Student,Faculty")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Register(int id, string? returnUrl, CancellationToken ct) =>
    WithApiAsync(async client =>
    {
        using var response = await client.PostAsync($"api/events/{id}/register", null, ct);

        if (response.IsSuccessStatusCode)
            TempData["EventStatus"] = "You are registered for the event.";
        else if (response.StatusCode is HttpStatusCode.BadRequest
                 or HttpStatusCode.NotFound or HttpStatusCode.Conflict)
            TempData["EventError"] = await response.Content.ReadAsStringAsync(ct);
        else
            return ApiError(response);

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/events");
    }, ct);
}
