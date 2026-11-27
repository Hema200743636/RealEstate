using System.ComponentModel.DataAnnotations;
using Makany.Domain.Common;
using Makany.Domain.Enums;

namespace Makany.Domain.Entities;

/// <summary>
/// A prospect. Created manually by Sales/Manager (may have no account, BR-04) or automatically
/// when a Customer books a visit or shows interest (FR-25, BR-10).
/// </summary>
public class Lead : AuditableEntity, ISoftDeletable
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress, StringLength(200)]
    public string? Email { get; set; }

    public LeadSource Source { get; set; } = LeadSource.Website;

    public LeadStatus Status { get; set; } = LeadStatus.New;

    /// <summary>Exactly one agent at a time (BR-05).</summary>
    public string? AssignedAgentId { get; set; }
    public ApplicationUser? AssignedAgent { get; set; }

    /// <summary>Optional link to a Customer account (FR-29).</summary>
    public string? CustomerId { get; set; }
    public ApplicationUser? Customer { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }

    /// <summary>Required whenever Status is Lost (BR-08, FR-31).</summary>
    public int? LostReasonId { get; set; }
    public LostReason? LostReason { get; set; }

    [StringLength(1000)]
    public string? LostReasonNotes { get; set; }

    public DateTime? StatusChangedAt { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<LeadInterest> Interests { get; set; } = new List<LeadInterest>();
    public ICollection<LeadActivity> Activities { get; set; } = new List<LeadActivity>();
    public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();
    public ICollection<SiteVisit> Visits { get; set; } = new List<SiteVisit>();
}

/// <summary>Many-to-many link between a lead and the units it is interested in (FR-27).</summary>
public class LeadInterest
{
    public int Id { get; set; }
    public int LeadId { get; set; }
    public Lead? Lead { get; set; }
    public int UnitId { get; set; }
    public Unit? Unit { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>One entry of the lead timeline: status changes, follow-ups, visits, assignment, notes (FR-30).</summary>
public class LeadActivity
{
    public int Id { get; set; }
    public int LeadId { get; set; }
    public Lead? Lead { get; set; }

    public LeadActivityType Type { get; set; }

    [Required, StringLength(300)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    public LeadStatus? OldStatus { get; set; }
    public LeadStatus? NewStatus { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedById { get; set; }
    public string? CreatedByName { get; set; }
}

/// <summary>A booked site visit (FR-32..FR-35).</summary>
public class SiteVisit : AuditableEntity
{
    public int Id { get; set; }

    public int? LeadId { get; set; }
    public Lead? Lead { get; set; }

    /// <summary>The customer account that booked the visit.</summary>
    public string CustomerId { get; set; } = string.Empty;
    public ApplicationUser? Customer { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public int? UnitId { get; set; }
    public Unit? Unit { get; set; }

    public DateOnly VisitDate { get; set; }
    public TimeOnly VisitTime { get; set; }

    public VisitStatus Status { get; set; } = VisitStatus.Pending;

    [StringLength(1000)]
    public string? Notes { get; set; }

    /// <summary>Agent who handles the visit (usually the lead owner).</summary>
    public string? AssignedAgentId { get; set; }
    public ApplicationUser? AssignedAgent { get; set; }

    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>A logged call / meeting with the next follow-up date (FR-37, FR-38).</summary>
public class FollowUp : AuditableEntity
{
    public int Id { get; set; }

    public int LeadId { get; set; }
    public Lead? Lead { get; set; }

    public FollowUpType Type { get; set; } = FollowUpType.Call;

    /// <summary>When the follow-up happened / is due.</summary>
    public DateOnly DueDate { get; set; }

    [Required, StringLength(2000)]
    public string Notes { get; set; } = string.Empty;

    public DateOnly? NextFollowUpDate { get; set; }

    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
}

/// <summary>Unit saved by a customer (FR-21).</summary>
public class Favorite
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = string.Empty;
    public ApplicationUser? Customer { get; set; }
    public int UnitId { get; set; }
    public Unit? Unit { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Lookup list of reasons for losing a lead (FR-31, 8.2).</summary>
public class LostReason
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}
