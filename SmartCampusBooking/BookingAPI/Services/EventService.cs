using BookingAPI.Data;
using BookingAPI.DTOs;
using BookingAPI.Models;
using Microsoft.EntityFrameworkCore;
using SmartCampusBooking;

namespace BookingAPI.Services;

public sealed class EventService(BookingDbContext context)
{
    public Task<List<EventResponse>> SearchAsync(EventSearchRequest search, CancellationToken ct)
    {
        var query = context.Events.AsNoTracking();
        if (search.Keyword?.Trim() is { Length: > 0 } keyword)
            query = query.Where(e => e.Title.Contains(keyword) || e.Room.Contains(keyword) ||
                (e.Description != null && e.Description.Contains(keyword)) ||
                (e.Speaker != null && e.Speaker.Name.Contains(keyword)));
        if (search.Category?.Trim() is { Length: > 0 } category)
            query = query.Where(e => e.Category == category);
        if (search.Building?.Trim() is { Length: > 0 } building)
            query = query.Where(e => e.Building.Contains(building));

        var firstDay = search.Date ?? (search.Month is DateOnly month ? new DateOnly(month.Year, month.Month, 1) : null);
        if (firstDay is DateOnly day)
        {
            var start = CampusTime.StartOfDay(day);
            var end = CampusTime.StartOfDay(search.Date.HasValue ? day.AddDays(1) : day.AddMonths(1));
            query = query.Where(e => e.StartTime < end && e.EndTime > start);
        }

        return query.OrderBy(e => e.StartTime).ThenBy(e => e.Id)
            .Select(e => new EventResponse(e.Id, e.Title, e.Category, e.Building, e.Room, e.Description,
                e.StartTime, e.EndTime, e.Speaker == null ? null : new SpeakerResponse(e.Speaker.Name, e.Speaker.Biography)))
            .ToListAsync(ct);
    }

    public Task<CampusEvent?> FindAsync(int id, CancellationToken ct) =>
        context.Events.AsNoTracking().Include(e => e.Speaker).SingleOrDefaultAsync(e => e.Id == id, ct);

    public async Task<CampusEvent> CreateAsync(EventWriteRequest request, CancellationToken ct)
    {
        var item = new CampusEvent();
        Apply(item, request);
        context.Events.Add(item);
        await context.SaveChangesAsync(ct);
        return item;
    }

    public async Task<CampusEvent?> UpdateAsync(int id, EventWriteRequest request, CancellationToken ct)
    {
        var item = await context.Events.Include(e => e.Speaker).SingleOrDefaultAsync(e => e.Id == id, ct);
        if (item is null) return null;

        Apply(item, request);
        await context.SaveChangesAsync(ct);
        return item;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var deleted = await context.Events.Where(e => e.Id == id).ExecuteDeleteAsync(ct);
        return deleted != 0;
    }

    public static EventResponse ToResponse(CampusEvent item) =>
        new(item.Id, item.Title, item.Category, item.Building, item.Room, item.Description,
            item.StartTime, item.EndTime,
            item.Speaker is { } speaker ? new SpeakerResponse(speaker.Name, speaker.Biography) : null);

    private static void Apply(CampusEvent item, EventWriteRequest request)
    {
        item.Title = request.Title.Trim();
        item.Category = request.Category.Trim();
        item.Building = request.Building.Trim();
        item.Room = request.Room.Trim();
        item.Description = request.Description?.Trim();
        item.StartTime = request.StartTime!.Value.ToUniversalTime();
        item.EndTime = request.EndTime!.Value.ToUniversalTime();
        item.UpdatedAt = DateTimeOffset.UtcNow;

        if (request.Speaker is null)
        {
            item.Speaker = null;
            return;
        }

        item.Speaker ??= new Speaker();
        item.Speaker.Name = request.Speaker.Name.Trim();
        item.Speaker.Biography = request.Speaker.Biography?.Trim();
    }
}
