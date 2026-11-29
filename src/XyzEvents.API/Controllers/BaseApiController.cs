using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace XyzEvents.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    protected Guid CurrentUserId
    {
        get
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            return Guid.TryParse(idClaim, out var id) ? id : Guid.Empty;
        }
    }

    protected string CurrentUserRole
    {
        get
        {
            return User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        }
    }

    protected bool IsSuperAdmin => string.Equals(CurrentUserRole, "SuperAdmin", StringComparison.OrdinalIgnoreCase);
    protected bool IsEventOrganiser => string.Equals(CurrentUserRole, "EventOrganiser", StringComparison.OrdinalIgnoreCase);
}
