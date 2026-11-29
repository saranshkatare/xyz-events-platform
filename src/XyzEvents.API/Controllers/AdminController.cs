using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Application.DTOs.Settings;
using XyzEvents.Application.DTOs.Users;
using XyzEvents.Application.Services;

namespace XyzEvents.API.Controllers;

[Authorize(Roles = "SuperAdmin")]
public class AdminController : BaseApiController
{
    private readonly IUserService _userService;
    private readonly ISettingService _settingService;

    public AdminController(IUserService userService, ISettingService settingService)
    {
        _userService = userService;
        _settingService = settingService;
    }

    [HttpGet("users")]
    public async Task<ActionResult<IReadOnlyList<UserProfileDto>>> GetAllUsers(CancellationToken cancellationToken)
    {
        var users = await _userService.GetAllUsersAsync(cancellationToken);
        return Ok(users);
    }

    [HttpPut("users/{id:guid}/role")]
    public async Task<ActionResult<UserProfileDto>> UpdateUserRole(Guid id, [FromBody] UpdateUserRoleRequestDto request, CancellationToken cancellationToken)
    {
        var user = await _userService.UpdateUserRoleAsync(id, request, cancellationToken);
        return Ok(user);
    }

    [HttpPut("users/{id:guid}/status")]
    public async Task<ActionResult<UserProfileDto>> UpdateUserStatus(Guid id, [FromBody] UpdateUserStatusRequestDto request, CancellationToken cancellationToken)
    {
        var user = await _userService.UpdateUserStatusAsync(id, request, cancellationToken);
        return Ok(user);
    }

    [HttpGet("settings")]
    public async Task<ActionResult<IReadOnlyList<ApplicationSettingDto>>> GetSettings(CancellationToken cancellationToken)
    {
        var settings = await _settingService.GetAllSettingsAsync(cancellationToken);
        return Ok(settings);
    }

    [HttpPut("settings/{key}")]
    public async Task<ActionResult<ApplicationSettingDto>> UpdateSetting(string key, [FromBody] UpdateSettingRequestDto request, CancellationToken cancellationToken)
    {
        var setting = await _settingService.UpdateSettingAsync(key, request, cancellationToken);
        return Ok(setting);
    }
}
