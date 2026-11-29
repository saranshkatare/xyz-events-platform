using XyzEvents.Application.DTOs.Settings;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Entities;
using XyzEvents.Domain.Exceptions;
using XyzEvents.Domain.Repositories;

namespace XyzEvents.Infrastructure.Services;

public class SettingService : ISettingService
{
    private readonly IUnitOfWork _unitOfWork;

    public SettingService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ApplicationSettingDto>> GetAllSettingsAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _unitOfWork.Settings.GetAllAsync(cancellationToken);
        return settings.Select(s => new ApplicationSettingDto(
            s.Id,
            s.Key,
            s.Value,
            s.Description,
            s.UpdatedAtUtc ?? s.CreatedAtUtc
        )).ToList();
    }

    public async Task<ApplicationSettingDto> UpdateSettingAsync(string key, UpdateSettingRequestDto request, CancellationToken cancellationToken = default)
    {
        var setting = await _unitOfWork.Settings.GetByKeyAsync(key, cancellationToken);
        var now = DateTime.UtcNow;

        if (setting == null)
        {
            setting = new ApplicationSetting
            {
                Id = Guid.NewGuid(),
                Key = key,
                Value = request.Value,
                Description = request.Description,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            await _unitOfWork.Settings.AddAsync(setting, cancellationToken);
        }
        else
        {
            setting.Value = request.Value;
            setting.Description = request.Description;
            setting.UpdatedAtUtc = now;
            await _unitOfWork.Settings.UpdateAsync(setting, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ApplicationSettingDto(
            setting.Id,
            setting.Key,
            setting.Value,
            setting.Description,
            setting.UpdatedAtUtc ?? setting.CreatedAtUtc
        );
    }
}
