using Microsoft.EntityFrameworkCore;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Repositories;
using XyzEvents.Infrastructure.Data;

namespace XyzEvents.Infrastructure.Repositories;

public class EventRepository : Repository<Event>, IEventRepository
{
    public EventRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Event?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Events
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<PagedResult<Event>> GetPagedAsync(EventFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _context.Events
            .AsNoTracking()
            .AsQueryable();

        if (filter.Category.HasValue)
        {
            query = query.Where(e => e.Category == filter.Category.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(e => e.Status == filter.Status.Value);
        }

        if (filter.OrganiserId.HasValue)
        {
            query = query.Where(e => e.OrganiserId == filter.OrganiserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
        {
            var search = filter.SearchQuery.Trim().ToLower();
            query = query.Where(e => e.Title.ToLower().Contains(search) || e.Description.ToLower().Contains(search));
        }

        if (filter.StartDateFrom.HasValue)
        {
            query = query.Where(e => e.StartDateUtc >= filter.StartDateFrom.Value);
        }

        if (filter.StartDateTo.HasValue)
        {
            query = query.Where(e => e.StartDateUtc <= filter.StartDateTo.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var items = await query
            .OrderBy(e => e.StartDateUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Event>(items, totalCount, pageNumber, pageSize);
    }

    public async Task<int> GetConfirmedCountAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .AsNoTracking()
            .CountAsync(b => b.EventId == eventId && (b.Status == Domain.Enums.BookingStatus.Confirmed || b.Status == Domain.Enums.BookingStatus.Attended), cancellationToken);
    }

    public async Task<int> GetWaitlistedCountAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .AsNoTracking()
            .CountAsync(b => b.EventId == eventId && b.Status == Domain.Enums.BookingStatus.Waitlisted, cancellationToken);
    }
}
