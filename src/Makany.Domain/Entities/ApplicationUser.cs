using Microsoft.AspNetCore.Identity;

namespace Makany.Domain.Entities;

/// <summary>
/// Application user. Staff accounts are created by the Admin; only Customers self-register (BR-02).
/// The phone number lives in Identity's <see cref="IdentityUser.PhoneNumber"/> and is required at registration.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Admin can deactivate / reactivate an account (FR-07).</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? DeactivatedAt { get; set; }

    public ICollection<Lead> AssignedLeads { get; set; } = new List<Lead>();
}
