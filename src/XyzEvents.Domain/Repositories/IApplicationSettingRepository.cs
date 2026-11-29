using XyzEvents.Domain.Entities;

namespace XyzEvents.Domain.Repositories;

public interface IApplicationSettingRepository : IRepository<ApplicationSetting>
{
    Task<ApplicationSetting?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
}
