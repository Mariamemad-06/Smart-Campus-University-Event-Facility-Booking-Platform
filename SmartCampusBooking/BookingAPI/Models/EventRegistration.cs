namespace BookingAPI.Models
{
    public class EventRegistration
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Status { get; set; } = "Registered";
        public DateTimeOffset RegisteredAt { get; set; }
        public CampusEvent? Event { get; set; }
    }
}
