using System.Data;
using BookingAPI.Data;
using BookingAPI.Extensions;
using BookingAPI.Models;
using BookingAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BookingAPI.Controllers;

[ApiController]
[Route("api/events")]
[Authorize(Roles = "Student,Faculty")]
public sealed class EventRegistrationsController(
    BookingDbContext db, INotificationService notifications) : ControllerBase
{
    [HttpPost("{id:int}/register")]
    public async Task<IActionResult> Register(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();

        try
        {
            await using var transaction =
                await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var campusEvent = await db.Events.SingleOrDefaultAsync(e => e.Id == id, ct);
            if (campusEvent is null) return NotFound("Event not found.");
            if (campusEvent.StartTime <= DateTimeOffset.UtcNow)
                return BadRequest("This event has already started.");

            var registration = await db.EventRegistrations
                .SingleOrDefaultAsync(r => r.EventId == id && r.UserId == userId, ct);
            if (registration?.Status == "Registered")
                return Conflict("You are already registered for this event.");

            var taken = await db.EventRegistrations
                .CountAsync(r => r.EventId == id && r.Status == "Registered", ct);
            if (taken >= campusEvent.Capacity)
                return Conflict("This event is full.");

            if (registration is null)
            {
                registration = new EventRegistration { EventId = id, UserId = userId! };
                db.EventRegistrations.Add(registration);
            }
            registration.Status = "Registered";
            registration.RegisteredAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);

            await notifications.CreateAsync(userId!, "Event Registration Confirmed",
                $"You are registered for {campusEvent.Title}.",
                NotificationTypes.BookingConfirmed);

            await transaction.CommitAsync(ct);
            return Ok(new { Message = "Registered successfully!", RegistrationId = registration.Id });
        }
        catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 or 2601 or 2627 })
        {
            return Conflict("Someone else was registering at the same time. Please try again.");
        }
    }

    [HttpGet("my-registrations")]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var userId = User.GetUserId();

        return Ok(await db.EventRegistrations.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Event!.StartTime)
            .Select(r => new
            {
                r.Id,
                r.EventId,
                r.Event!.Title,
                r.Event.Building,
                r.Event.Room,
                r.Event.StartTime,
                r.Event.EndTime,
                r.Status
            })
            .ToListAsync(ct));
    }

    [HttpPut("{id:int}/register/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();

        var registration = await db.EventRegistrations.Include(r => r.Event)
            .SingleOrDefaultAsync(r => r.EventId == id && r.UserId == userId, ct);
        if (registration is null) return NotFound("Registration not found.");
        if (registration.Status == "Cancelled") return BadRequest("Already cancelled.");
        if (registration.Event!.StartTime <= DateTimeOffset.UtcNow)
            return BadRequest("Only upcoming events can be cancelled.");

        registration.Status = "Cancelled";
        await db.SaveChangesAsync(ct);

        await notifications.CreateAsync(userId!, "Event Registration Cancelled",
            $"Your registration for {registration.Event.Title} was cancelled.",
            NotificationTypes.BookingCancelled);

        return Ok(new { Message = "Registration cancelled." });
    }
}