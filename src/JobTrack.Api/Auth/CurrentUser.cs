using System.Security.Claims;
using JobTrack.Core.Abstractions;

namespace JobTrack.Api.Auth;

/// <summary>Reads the signed-in user's id from the request's auth cookie.</summary>
public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? UserId => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
}
