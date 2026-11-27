using System.Security.Claims;
using Makany.Domain.Common;

namespace Makany.Web.Services;

public class CurrentUserAccessor : ICurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContext;

    public CurrentUserAccessor(IHttpContextAccessor httpContext) => _httpContext = httpContext;

    public string? UserId => _httpContext.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
}
