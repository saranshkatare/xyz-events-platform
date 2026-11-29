using XyzEvents.Application.DTOs.Events;
using XyzEvents.Domain.Repositories;

namespace XyzEvents.Application.Services;

public interface IEventService
{
    Task<PagedResult<EventDto>> GetEventsAsync(EventFilter filter, CancellationToken cancellationToken = default);
    Task<EventDto> GetEventByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EventDto> CreateEventAsync(CreateEventRequestDto request, Guid organiserId, CancellationToken cancellationToken = default);
    Task<EventDto> UpdateEventAsync(Guid id, UpdateEventRequestDto request, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
    Task DeleteEventAsync(Guid id, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
    Task<EventDto> PublishEventAsync(Guid id, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
    Task<EventDto> CancelEventAsync(Guid id, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
    Task<EventDto> SetCapacityAsync(Guid id, int capacity, Guid currentUserId, bool isSuperAdmin, CancellationToken cancellationToken = default);
}
