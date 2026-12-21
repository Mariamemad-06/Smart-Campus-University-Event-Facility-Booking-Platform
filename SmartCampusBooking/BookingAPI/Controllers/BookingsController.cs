
using BookingAPI.Data;
using BookingAPI.Extensions;
using BookingAPI.Models;
using BookingAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartCampusBooking;
using System.Data;
using System.Security.Claims;


namespace BookingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BookingsController : ControllerBase
    {
        private readonly BookingDbContext _context;
        private readonly INotificationService _notificationService;

        public BookingsController(BookingDbContext context,INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        [HttpPost]
        [Authorize(Roles = "Student,Faculty")]
        public async Task<IActionResult> CreateBookingAsync(CreateBookingRequest request, CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var startTime = request.StartTime!.Value;
            var endTime = request.EndTime!.Value;

            if (startTime >= endTime)
            {
                return BadRequest("End time must be after start time.");
            }

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

                if (!await _context.Users.AnyAsync(user => user.UserId == userId, ct))
                    return Unauthorized();

                var facility = await _context.Facilities.FindAsync([request.FacilityId], ct);

                if (facility == null)
                {
                    return NotFound("Facility not found.");
                }

                if (facility.Status == "Maintenance")
                {
                    return BadRequest("This facility is currently under maintenance.");
                }

                if (request.NumberOfPeople > facility.Capacity)
                {
                    return BadRequest($"This facility can accommodate only {facility.Capacity} people.");
                }

                //Check for overlapping bookings
                var hasConflict = await _context.Bookings.AnyAsync(b =>
                    b.FacilityId == request.FacilityId &&
                    b.Status == "Confirmed" &&
                    startTime < b.EndTime &&
                    endTime > b.StartTime, ct);

                if (hasConflict)
                {
                    return Conflict("This facility is already booked during this time.");
                }

                // Create a new booking
                var booking = new Booking
                {
                    UserId = userId,
                    FacilityId = request.FacilityId,
                    NumberOfPeople = request.NumberOfPeople,
                    StartTime = startTime,
                    EndTime = endTime,
                    Status = "Confirmed"
                };

                //Save booking to database
                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync(ct);

                // Create automatic booking confirmation notification
                await _notificationService.CreateAsync(
                    booking.UserId,
                    "Booking Confirmed",
                    $"Your booking for {facility.Name} has been confirmed successfully.",
                    NotificationTypes.BookingConfirmed,
                    booking.Id
                );
                await transaction.CommitAsync(ct);

                return Ok(new
                {
                    Message = "Booking created successfully!",
                    BookingId = booking.Id,
                    FacilityName = facility.Name,
                    booking.StartTime,
                    booking.EndTime
                });
            }
            catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 })
            {
                return Conflict("Someone else was booking at the same time. Please try again.");
            }
        }


        [HttpGet("my-bookings")]
        [Authorize]
        public IActionResult GetMyBookings()
        {
            var userId = User.GetUserId();

            var bookings = _context.Bookings
                .Where(b => b.UserId == userId)
                .Select(b => new
                {
                    b.Id,
                    b.FacilityId,
                    FacilityName = b.Facility == null ? "Unavailable" : b.Facility.Name,
                    b.StartTime,
                    b.EndTime,
                    b.Status
                })
                .ToList();

            return Ok(bookings);
        }

        [HttpGet("{id:int}/calendar")]
        [Authorize]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Calendar(int id, CancellationToken ct)
        {
            var userId = User.GetUserId();
            var booking = await _context.Bookings.AsNoTracking()
                .Include(item => item.Facility)
                .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId && item.Status == "Confirmed", ct);
            if (booking?.Facility is not { } facility) return NotFound();

            var contents = CalendarExport.Create($"booking-{booking.Id}", $"Room booking: {facility.Name}",
                facility.Location, null, CampusTime.ToUtc(booking.StartTime), CampusTime.ToUtc(booking.EndTime),
                DateTimeOffset.UtcNow);
            return File(contents, CalendarExport.ContentType, $"room-booking-{booking.Id}.ics");
        }

        [HttpPut("{id}/cancel")]
        [Authorize]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var userId = User.GetUserId();

            var booking = await _context.Bookings
                .Include(b => b.Facility)
                .FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId);

            if (booking == null)
            {
                return NotFound("Booking not found.");
            }

            if (booking.Status == "Cancelled")
            {
                return BadRequest("Booking is already cancelled.");
            }

            if (CampusTime.ToUtc(booking.StartTime) <= DateTimeOffset.UtcNow)
            {
                return BadRequest("Only upcoming bookings can be cancelled.");
            }

            booking.Status = "Cancelled";

            await _context.SaveChangesAsync();

            // Create automatic notification
            await _notificationService.CreateAsync(
                userId,
                "Booking Cancelled",
                $"Your booking for {booking.Facility?.Name} has been cancelled successfully.",
                NotificationTypes.BookingCancelled,
                booking.Id
            );

            return Ok(new
            {
                Message = "Booking cancelled successfully.",
                BookingId = booking.Id
            });
        }

        
    }
}
