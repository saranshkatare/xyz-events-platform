using Microsoft.AspNetCore.Identity;

namespace XyzEvents.Infrastructure.Identity;

public class AppIdentityUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTimeUtc { get; set; }
}

public class AppIdentityRole : IdentityRole<Guid>
{
    public AppIdentityRole() : base()
    {
    }

    public AppIdentityRole(string roleName) : base(roleName)
    {
    }
}
