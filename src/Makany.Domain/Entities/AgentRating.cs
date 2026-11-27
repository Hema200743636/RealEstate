using System.ComponentModel.DataAnnotations;

namespace Makany.Domain.Entities;

/// <summary>
/// A customer's rating of the Sales Agent who handled their lead, given after the deal is closed
/// (lead Won or Lost). One rating per lead per customer.
/// </summary>
public class AgentRating
{
    public int Id { get; set; }

    public int LeadId { get; set; }
    public Lead? Lead { get; set; }

    public string CustomerId { get; set; } = string.Empty;
    public ApplicationUser? Customer { get; set; }

    public string AgentId { get; set; } = string.Empty;
    public ApplicationUser? Agent { get; set; }

    /// <summary>1 to 5 stars.</summary>
    [Range(1, 5)]
    public int Stars { get; set; }

    [StringLength(1000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
