using System.Security.Claims;
using Makany.Domain.Common;

namespace Makany.Web.Services;

/// <summary>
/// A customer session means the customer role and nothing else. An account that also carries a
/// staff or admin role never sees the customer tools (AD-44, AD-45).
/// </summary>
public static class UserRoleExtensions
{
    public static bool IsCustomer(this ClaimsPrincipal user) =>
        user.IsInRole(Roles.Customer) &&
        !user.IsInRole(Roles.Admin) &&
        !user.IsInRole(Roles.Manager) &&
        !user.IsInRole(Roles.Sales);
}
