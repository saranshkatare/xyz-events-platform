using Microsoft.EntityFrameworkCore;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Repositories;
using XyzEvents.Infrastructure.Data;

namespace XyzEvents.Infrastructure.Repositories;

public class BookingRepository : Repository<Booking>, IBookingRepository
{
    public BookingRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Booking?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var booking = await _context.Bookings
            .Include(b => b.Event)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

        if (booking != null)
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == booking.UserId, cancellationToken);
            if (user != null)
            {
                booking.User = new ApplicationUser
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    UserName = user.UserName ?? string.Empty,
                    IsActive = user.IsActive,
                    CreatedAtUtc = user.CreatedAtUtc
                };
            }
        }

        return booking;
    }

    public async Task<Booking?> GetActiveBookingAsync(Guid eventId, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .FirstOrDefaultAsync(b => b.EventId == eventId && 
                                     b.UserId == userId && 
                                     (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Waitlisted), cancellationToken);
    }

    public async Task<Booking?> GetEarliestWaitlistedBookingAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted)
            .OrderBy(b => b.WaitlistPosition)
            .ThenBy(b => b.BookedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int> GetNextWaitlistPositionAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        var currentMax = await _context.Bookings
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted && b.WaitlistPosition.HasValue)
            .MaxAsync(b => (int?)b.WaitlistPosition, cancellationToken);

        return (currentMax ?? 0) + 1;
    }

    public async Task<IReadOnlyList<Booking>> GetUserBookingHistoryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .Include(b => b.Event)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.BookedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> GetEventBookingsAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        var bookings = await _context.Bookings
            .Where(b => b.EventId == eventId)
            .OrderBy(b => b.Status)
            .ThenBy(b => b.WaitlistPosition)
            .ThenBy(b => b.BookedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var userIds = bookings.Select(b => b.UserId).Distinct().ToList();
        var users = await _context.Users
            .Where(u => userIds.Contains(u.Id))
            .AsNoTracking()
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        foreach (var b in bookings)
        {
            if (users.TryGetValue(b.UserId, out var u))
            {
                b.User = new ApplicationUser
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email ?? string.Empty,
                    UserName = u.UserName ?? string.Empty,
                    IsActive = u.IsActive,
                    CreatedAtUtc = u.CreatedAtUtc
                };
            }
        }

        return bookings;
    }
}
