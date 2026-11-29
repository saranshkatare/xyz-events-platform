using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using XyzEvents.Application.DTOs.Auth;
using XyzEvents.Application.DTOs.Users;
using XyzEvents.Application.Services;
using XyzEvents.Domain.Enums;
using XyzEvents.Domain.Exceptions;

namespace XyzEvents.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly UserManager<AppIdentityUser> _userManager;
    private readonly RoleManager<AppIdentityRole> _roleManager;
    private readonly IJwtService _jwtService;
    private readonly IEmailNotificationService _emailNotificationService;

    public AuthService(
        UserManager<AppIdentityUser> userManager,
        RoleManager<AppIdentityRole> roleManager,
        IJwtService jwtService,
        IEmailNotificationService emailNotificationService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _jwtService = jwtService;
        _emailNotificationService = emailNotificationService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Email", new[] { "An account with this email address already exists." } }
            });
        }

        var roleName = string.Equals(request.Role, "EventOrganiser", StringComparison.OrdinalIgnoreCase)
            ? UserRole.EventOrganiser.ToString()
            : UserRole.Participant.ToString();

        var user = new AppIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.GroupBy(e => "Password").ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            throw new ValidationException(errors);
        }

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            await _roleManager.CreateAsync(new AppIdentityRole(roleName));
        }

        await _userManager.AddToRoleAsync(user, roleName);

        var token = _jwtService.GenerateAccessToken(user, roleName);
        var refreshToken = _jwtService.GenerateRefreshToken();
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(60);

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTimeUtc = DateTime.UtcNow.AddDays(7);
        await _userManager.UpdateAsync(user);

        return new AuthResponseDto(
            token,
            refreshToken,
            expiresAtUtc,
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            roleName
        );
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new DomainException("Invalid email address or password.");
        }

        if (!user.IsActive)
        {
            throw new DomainException("This user account has been deactivated. Please contact support.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? UserRole.Participant.ToString();

        var token = _jwtService.GenerateAccessToken(user, primaryRole);
        var refreshToken = _jwtService.GenerateRefreshToken();
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(60);

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTimeUtc = DateTime.UtcNow.AddDays(7);
        await _userManager.UpdateAsync(user);

        return new AuthResponseDto(
            token,
            refreshToken,
            expiresAtUtc,
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            primaryRole
        );
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default)
    {
        var principal = _jwtService.GetPrincipalFromExpiredToken(request.Token);
        if (principal == null)
        {
            throw new DomainException("Invalid access token.");
        }

        var userIdStr = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
        {
            throw new DomainException("Invalid token identity claims.");
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null || user.RefreshToken != request.RefreshToken || user.RefreshTokenExpiryTimeUtc <= DateTime.UtcNow)
        {
            throw new DomainException("Refresh token is invalid or expired.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? UserRole.Participant.ToString();

        var newAccessToken = _jwtService.GenerateAccessToken(user, role);
        var newRefreshToken = _jwtService.GenerateRefreshToken();
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(60);

        user.RefreshToken = newRefreshToken;
        user.RefreshTokenExpiryTimeUtc = DateTime.UtcNow.AddDays(7);
        await _userManager.UpdateAsync(user);

        return new AuthResponseDto(
            newAccessToken,
            newRefreshToken,
            expiresAtUtc,
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            role
        );
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            // Return cleanly so we do not enumerate registered email addresses
            return;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        await _emailNotificationService.SendEmailAsync(
            user.Email!,
            "XYZ Events - Password Reset Request",
            $"Use this token to reset your password: {token}",
            cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            throw new NotFoundException("User", request.Email);
        }

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors.GroupBy(e => "Password").ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            throw new ValidationException(errors);
        }
    }
}

public class UserService : IUserService
{
    private readonly UserManager<AppIdentityUser> _userManager;
    private readonly RoleManager<AppIdentityRole> _roleManager;

    public UserService(
        UserManager<AppIdentityUser> userManager,
        RoleManager<AppIdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<UserProfileDto> GetCurrentUserProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new NotFoundException("User", userId);
        }

        var roles = await _userManager.GetRolesAsync(user);
        var roleEnum = Enum.TryParse<UserRole>(roles.FirstOrDefault() ?? "Participant", out var r) ? r : UserRole.Participant;

        return new UserProfileDto(user.Id, user.Email ?? string.Empty, user.FullName, roleEnum, user.IsActive, user.CreatedAtUtc);
    }

    public async Task<UserProfileDto> UpdateCurrentUserProfileAsync(Guid userId, UpdateProfileRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new NotFoundException("User", userId);
        }

        user.FullName = request.FullName.Trim();
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var roleEnum = Enum.TryParse<UserRole>(roles.FirstOrDefault() ?? "Participant", out var r) ? r : UserRole.Participant;

        return new UserProfileDto(user.Id, user.Email ?? string.Empty, user.FullName, roleEnum, user.IsActive, user.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<UserProfileDto>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users.AsNoTracking().ToListAsync(cancellationToken);
        var list = new List<UserProfileDto>();

        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var roleEnum = Enum.TryParse<UserRole>(roles.FirstOrDefault() ?? "Participant", out var r) ? r : UserRole.Participant;
            list.Add(new UserProfileDto(u.Id, u.Email ?? string.Empty, u.FullName, roleEnum, u.IsActive, u.CreatedAtUtc));
        }

        return list;
    }

    public async Task<UserProfileDto> UpdateUserRoleAsync(Guid userId, UpdateUserRoleRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new NotFoundException("User", userId);
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);

        var newRole = request.Role.ToString();
        if (!await _roleManager.RoleExistsAsync(newRole))
        {
            await _roleManager.CreateAsync(new AppIdentityRole(newRole));
        }

        await _userManager.AddToRoleAsync(user, newRole);

        return new UserProfileDto(user.Id, user.Email ?? string.Empty, user.FullName, request.Role, user.IsActive, user.CreatedAtUtc);
    }

    public async Task<UserProfileDto> UpdateUserStatusAsync(Guid userId, UpdateUserStatusRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new NotFoundException("User", userId);
        }

        user.IsActive = request.IsActive;
        await _userManager.UpdateAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        var roleEnum = Enum.TryParse<UserRole>(roles.FirstOrDefault() ?? "Participant", out var r) ? r : UserRole.Participant;

        return new UserProfileDto(user.Id, user.Email ?? string.Empty, user.FullName, roleEnum, user.IsActive, user.CreatedAtUtc);
    }
}
