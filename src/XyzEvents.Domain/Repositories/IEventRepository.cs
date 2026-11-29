using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Enums;

namespace XyzEvents.Domain.Repositories;

public record EventFilter(
    EventCategory? Category = null,
    EventStatus? Status = null,
    string? SearchQuery = null,
    DateTime? StartDateFrom = null,
    DateTime? StartDateTo = null,
    Guid? OrganiserId = null,
    int PageNumber = 1,
    int PageSize = 10
);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize
)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => PageNumber < TotalPages;
    public bool HasPreviousPage => PageNumber > 1;
}

public interface IEventRepository : IRepository<Event>
{
    Task<Event?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<Event>> GetPagedAsync(EventFilter filter, CancellationToken cancellationToken = default);
    Task<int> GetConfirmedCountAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task<int> GetWaitlistedCountAsync(Guid eventId, CancellationToken cancellationToken = default);
}
