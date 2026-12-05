namespace Makany.Domain.Common;

/// <summary>
/// Role names used across the application. Marketing is intentionally absent:
/// this build covers Customer, Sales, Manager and Admin only (BRD section 7, adjusted).
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Sales = "Sales";
    public const string Customer = "Customer";

    public static readonly string[] All = { Admin, Manager, Sales, Customer };

    /// <summary>Comma separated list for [Authorize(Roles = ...)] on staff-only screens.</summary>
    public const string Staff = Admin + "," + Manager + "," + Sales;

    /// <summary>Sales + Manager: the roles that work leads and visits. Admin has no menu entry for them.</summary>
    public const string SalesOrManager = Sales + "," + Manager;

    /// <summary>Manager + Admin: the two roles allowed to see every lead and reassign.</summary>
    public const string Management = Admin + "," + Manager;
}
