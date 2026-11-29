using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XyzEvents.Application.DTOs.Users;
using XyzEvents.Application.Services;

namespace XyzEvents.API.Controllers;

[Authorize]
public class UsersController : BaseApiController
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> GetMyProfile(CancellationToken cancellationToken)
    {
        var profile = await _userService.GetCurrentUserProfileAsync(CurrentUserId, cancellationToken);
        return Ok(profile);
    }

    [HttpPut("me")]
    public async Task<ActionResult<UserProfileDto>> UpdateMyProfile([FromBody] UpdateProfileRequestDto request, CancellationToken cancellationToken)
    {
        var profile = await _userService.UpdateCurrentUserProfileAsync(CurrentUserId, request, cancellationToken);
        return Ok(profile);
    }
}
