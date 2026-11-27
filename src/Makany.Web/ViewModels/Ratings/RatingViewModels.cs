using System.ComponentModel.DataAnnotations;
using Makany.Domain.Entities;

namespace Makany.Web.ViewModels.Ratings;

public class RateableLeadViewModel
{
    public Lead Lead { get; set; } = new();
    public string AgentName { get; set; } = string.Empty;
    public AgentRating? ExistingRating { get; set; }
    public bool CanRate => ExistingRating is null && !string.IsNullOrEmpty(Lead.AssignedAgentId);
}

public class RatingListViewModel
{
    public List<RateableLeadViewModel> Items { get; set; } = new();
    public int PendingCount { get; set; }
}

public class RatingInputViewModel
{
    public int LeadId { get; set; }

    [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5 stars.")]
    public int Stars { get; set; } = 5;

    [StringLength(1000), Display(Name = "Comment (optional)")]
    public string? Comment { get; set; }

    public string? AgentName { get; set; }
    public string? LeadName { get; set; }
}

/// <summary>Per-agent roll-up used on the ratings overview (added feature: customer rates the agent).</summary>
public class AgentRatingSummary
{
    public string AgentName { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Average { get; set; }
    public int FiveStar { get; set; }
    public int OneStar { get; set; }
}
