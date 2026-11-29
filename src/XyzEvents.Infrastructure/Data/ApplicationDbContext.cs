using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Infrastructure.Identity;

namespace XyzEvents.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<AppIdentityUser, AppIdentityRole, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ApplicationSetting> ApplicationSettings => Set<ApplicationSetting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Ignore domain POCO ApplicationUser since AppIdentityUser handles database persistence
        builder.Ignore<ApplicationUser>();

        // Customize ASP.NET Identity table names for clarity
        builder.Entity<AppIdentityUser>(b =>
        {
            b.ToTable("Users");
            b.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        });

        builder.Entity<AppIdentityRole>(b =>
        {
            b.ToTable("Roles");
        });

        // Event Configuration
        builder.Entity<Event>(b =>
        {
            b.ToTable("Events");
            b.HasKey(e => e.Id);

            b.Ignore(e => e.Organiser);

            b.Property(e => e.Title)
                .HasMaxLength(200)
                .IsRequired();

            b.Property(e => e.Description)
                .HasMaxLength(4000)
                .IsRequired();

            b.Property(e => e.Category)
                .HasConversion<int>()
                .IsRequired();

            b.Property(e => e.LocationOrMeetingLink)
                .HasMaxLength(500)
                .IsRequired();

            b.Property(e => e.Capacity)
                .IsRequired();

            b.Property(e => e.Status)
                .HasConversion<int>()
                .IsRequired();

            if (Database.IsSqlServer())
            {
                b.Property(e => e.RowVersion)
                    .IsRowVersion()
                    .IsConcurrencyToken();
            }
            else
            {
                b.Property(e => e.RowVersion)
                    .IsConcurrencyToken()
                    .ValueGeneratedNever();
            }

            b.HasOne<AppIdentityUser>()
                .WithMany()
                .HasForeignKey(e => e.OrganiserId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(e => e.Category);
            b.HasIndex(e => e.Status);
            b.HasIndex(e => e.StartDateUtc);
            b.HasIndex(e => e.OrganiserId);
        });

        // Booking Configuration
        builder.Entity<Booking>(b =>
        {
            b.ToTable("Bookings");
            b.HasKey(bk => bk.Id);

            b.Ignore(bk => bk.User);

            b.Property(bk => bk.Status)
                .HasConversion<int>()
                .IsRequired();

            b.Property(bk => bk.BookedAtUtc)
                .IsRequired();

            // CRITICAL: Unique filtered database index preventing duplicate active registrations
            // Status 0 = Confirmed, 1 = Waitlisted
            b.HasIndex(bk => new { bk.EventId, bk.UserId })
                .HasFilter("[Status] IN (0, 1)")
                .IsUnique();

            b.HasOne(bk => bk.Event)
                .WithMany(e => e.Bookings)
                .HasForeignKey(bk => bk.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne<AppIdentityUser>()
                .WithMany()
                .HasForeignKey(bk => bk.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(bk => bk.UserId);
            b.HasIndex(bk => bk.Status);
            b.HasIndex(bk => new { bk.EventId, bk.Status, bk.WaitlistPosition, bk.BookedAtUtc });
        });

        // Notification Configuration
        builder.Entity<Notification>(b =>
        {
            b.ToTable("Notifications");
            b.HasKey(n => n.Id);

            b.Ignore(n => n.User);

            b.Property(n => n.Message)
                .HasMaxLength(1000)
                .IsRequired();

            b.Property(n => n.Type)
                .HasConversion<int>()
                .IsRequired();

            b.Property(n => n.IsRead)
                .IsRequired();

            b.HasOne<AppIdentityUser>()
                .WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAtUtc });
        });

        // ApplicationSetting Configuration
        builder.Entity<ApplicationSetting>(b =>
        {
            b.ToTable("ApplicationSettings");
            b.HasKey(s => s.Id);

            b.Property(s => s.Key)
                .HasMaxLength(100)
                .IsRequired();

            b.HasIndex(s => s.Key)
                .IsUnique();

            b.Property(s => s.Value)
                .HasMaxLength(1000)
                .IsRequired();

            b.Property(s => s.Description)
                .HasMaxLength(500);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateSqliteRowVersions();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        UpdateSqliteRowVersions();
        return base.SaveChanges();
    }

    private void UpdateSqliteRowVersions()
    {
        if (Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
        {
            var entries = ChangeTracker.Entries<Event>()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

            foreach (var entry in entries)
            {
                entry.Entity.RowVersion = Guid.NewGuid().ToByteArray();
            }
        }
    }
}
