using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.ViewModels.Common;

namespace Makany.Web.ViewModels.Leads;

public class LeadFilter
{
    public string? Search { get; set; }
    public LeadStatus? Status { get; set; }
    public LeadSource? Source { get; set; }
    public string? AgentId { get; set; }
    public int? ProjectId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int Page { get; set; } = 1;
}

public class LeadRowViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public LeadSource Source { get; set; }
    public LeadStatus Status { get; set; }
    public string? AgentName { get; set; }
    public string InterestedUnits { get; set; } = string.Empty;
    public DateOnly? NextFollowUp { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastActivityAt { get; set; }
    public bool IsOverdue { get; set; }
}

public class LeadListViewModel
{
    public LeadFilter Filter { get; set; } = new();
    public PagedList<LeadRowViewModel> Results { get; set; } = new(Array.Empty<LeadRowViewModel>(), 0, 1, 15);
    public List<SelectListItem> Agents { get; set; } = new();
    public List<SelectListItem> Projects { get; set; } = new();
    public bool CanAssign { get; set; }
    public bool CanCreate { get; set; }
    public Dictionary<LeadStatus, int> StatusCounts { get; set; } = new();
}

public class LeadDetailsViewModel
{
    public Lead Lead { get; set; } = new();
    public List<LeadActivity> Activities { get; set; } = new();
    public List<FollowUp> FollowUps { get; set; } = new();
    public List<SiteVisit> Visits { get; set; } = new();
    public List<Unit> InterestedUnits { get; set; } = new();
    public List<SelectListItem> Agents { get; set; } = new();
    public List<LostReason> LostReasons { get; set; } = new();
    public AgentRating? Rating { get; set; }
    public bool CanAssign { get; set; }
    public bool CanEdit { get; set; }
    public bool IsMine { get; set; }
    public LeadStatus[] Statuses { get; set; } = Array.Empty<LeadStatus>();
}

public class LeadFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), StringLength(120), Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "The {0} field is required."), StringLength(30), Display(Name = "Phone")]
    [RegularExpression(@"^\+?\d{9,15}$", ErrorMessage = "Enter a valid phone number, for example +201001234567.")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress, StringLength(200)]
    public string? Email { get; set; }

    [Display(Name = "Source")]
    public LeadSource Source { get; set; } = LeadSource.Website;

    [Display(Name = "Assigned agent")]
    public string? AssignedAgentId { get; set; }

    [Display(Name = "Interested units")]
    public List<int> SelectedUnitIds { get; set; } = new();

    [StringLength(2000)]
    public string? Notes { get; set; }

    public List<SelectListItem> Agents { get; set; } = new();
    public List<Unit> AvailableUnits { get; set; } = new();
    public bool CanAssign { get; set; }
}

public class FollowUpInputViewModel
{
    public int LeadId { get; set; }

    [Display(Name = "Type")]
    public FollowUpType Type { get; set; } = FollowUpType.Call;

    [Required(ErrorMessage = "The {0} field is required."), Display(Name = "Date")]
    public DateOnly? DueDate { get; set; }

    [Required(ErrorMessage = "The {0} field is required."), StringLength(2000), Display(Name = "Notes")]
    public string Notes { get; set; } = string.Empty;

    [Display(Name = "Next follow-up date")]
    public DateOnly? NextFollowUpDate { get; set; }
}

public class StatusChangeInputViewModel
{
    public int LeadId { get; set; }
    public LeadStatus Status { get; set; }

    [Display(Name = "Lost reason")]
    public int? LostReasonId { get; set; }

    [StringLength(1000), Display(Name = "Lost reason notes")]
    public string? LostReasonNotes { get; set; }
}
