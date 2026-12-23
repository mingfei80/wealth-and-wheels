using System.Security.Claims;
using WealthAndWheels.Api.Common.Interfaces;

namespace WealthAndWheels.Api.Common.Services;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public string? UserId => httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
}
