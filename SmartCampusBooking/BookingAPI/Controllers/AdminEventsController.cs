using BookingAPI.DTOs;
using BookingAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingAPI.Controllers;

[ApiController]
[Route("api/admin/events")]
[Authorize(Roles = "Admin")]
public sealed class AdminEventsController(EventService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<EventResponse>>> GetAll(CancellationToken ct) =>
        Ok(await service.SearchAsync(new EventSearchRequest(), ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventResponse>> GetById(int id, CancellationToken ct)
    {
        var item = await service.FindAsync(id, ct);
        return item is null ? NotFound() : Ok(EventService.ToResponse(item));
    }

    [HttpPost]
    public async Task<ActionResult<EventResponse>> Create(EventWriteRequest request, CancellationToken ct)
    {
        var item = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, EventService.ToResponse(item));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EventResponse>> Update(int id, EventWriteRequest request, CancellationToken ct)
    {
        var item = await service.UpdateAsync(id, request, ct);
        return item is null ? NotFound() : Ok(EventService.ToResponse(item));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
