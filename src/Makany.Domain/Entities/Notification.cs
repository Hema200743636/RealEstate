using System.ComponentModel.DataAnnotations;

namespace Makany.Domain.Entities;

/// <summary>In-app notification (FR-47, FR-48).</summary>
public class Notification
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>Relative link the notification opens, e.g. /Leads/Details/12.</summary>
    [StringLength(300)]
    public string? Url { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}
