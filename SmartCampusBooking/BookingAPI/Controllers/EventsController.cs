using BookingAPI.DTOs;
using BookingAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingAPI.Controllers;

[ApiController]
[Route("api/events")]
[Authorize(Roles = "Student,Faculty,Admin")]
public sealed class EventsController(EventService service) : ControllerBase
{
    [HttpGet("search")]
    public async Task<ActionResult<List<EventResponse>>> Search([FromQuery] EventSearchRequest request, CancellationToken ct) =>
        Ok(await service.SearchAsync(request, ct));

    [HttpGet("{id:int}/calendar")]
    public async Task<IActionResult> Calendar(int id, CancellationToken ct)
    {
        var item = await service.FindAsync(id, ct);
        if (item is null) return NotFound();

        var contents = CalendarExport.Create($"event-{item.Id}", item.Title, $"{item.Building}, {item.Room}",
            item.Description, item.StartTime, item.EndTime, item.UpdatedAt);
        return File(contents, CalendarExport.ContentType, $"campus-event-{item.Id}.ics");
    }
}
