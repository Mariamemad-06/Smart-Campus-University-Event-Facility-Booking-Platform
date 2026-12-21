using BookingAPI.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace BookingAPI.Data
{
    public class BookingDbContext : DbContext
    {
        public BookingDbContext(DbContextOptions<BookingDbContext> options)
            : base(options)
        {
        }

        public DbSet<Facility> Facilities { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<CampusEvent> Events { get; set; }
        public DbSet<Speaker> Speakers { get; set; }

        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<EventRegistration> EventRegistrations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.UniversityId)
                .IsUnique()
                .HasFilter("[UniversityId] IS NOT NULL");

            modelBuilder.Entity<Role>()
                .HasIndex(r => r.RoleName)
                .IsUnique();

            modelBuilder.Entity<Notification>(e =>
            {
                e.HasIndex(n => new { n.UserId, n.IsRead });

                e.HasOne(n => n.User)
                 .WithMany()                       // no collection on User
                 .HasForeignKey(n => n.UserId)
                 .OnDelete(DeleteBehavior.Cascade); // deleting a user removes their notifications
            });

            modelBuilder.Entity<CampusEvent>(e =>
            {
                e.ToTable("Events", table => table.HasCheckConstraint("CK_Events_Schedule", "[EndTime] > [StartTime]"));
                e.Property(item => item.Title).HasMaxLength(160);
                e.Property(item => item.Category).HasMaxLength(80);
                e.Property(item => item.Building).HasMaxLength(120);
                e.Property(item => item.Room).HasMaxLength(120);
                e.Property(item => item.Description).HasMaxLength(2000);
                e.HasIndex(item => new { item.StartTime, item.EndTime });
                e.HasOne(item => item.Speaker).WithOne().HasForeignKey<Speaker>(speaker => speaker.EventId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Speaker>(e =>
            {
                e.HasKey(speaker => speaker.EventId);
                e.Property(speaker => speaker.Name).HasMaxLength(160);
                e.Property(speaker => speaker.Biography).HasMaxLength(1200);
            });

            modelBuilder.Entity<CampusEvent>()
                        .Property(item => item.Capacity)
                        .HasDefaultValue(30);   // existing events get 30 seats

            modelBuilder.Entity<EventRegistration>(e =>
            {
                e.Property(r => r.Status).HasMaxLength(20);
                e.HasIndex(r => new { r.EventId, r.UserId }).IsUnique();
                e.HasOne(r => r.Event).WithMany().HasForeignKey(r => r.EventId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne<User>().WithMany().HasForeignKey(r => r.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

    }
}
