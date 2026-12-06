using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.Resources;
using Makany.Web.ViewModels.Common;
using Makany.Web.ViewModels.Ratings;

namespace Makany.Web.Services;

public interface IRatingService
{
    Task<List<RateableLeadViewModel>> ForCustomerAsync(string customerId, CancellationToken ct = default);
    Task<ServiceResult> RateAsync(int leadId, string customerId, int stars, string? comment, CancellationToken ct = default);
    Task<AgentRating?> ForLeadAsync(int leadId, CancellationToken ct = default);
    Task<double?> AverageForAgentAsync(string agentId, CancellationToken ct = default);
    Task<Dictionary<string, (double Average, int Count)>> AveragesByAgentAsync(CancellationToken ct = default);
    Task<double?> OverallAverageAsync(CancellationToken ct = default);
}

/// <summary>
/// Customer rating of the Sales Agent after a lead is dealt with (lead Won or Lost).
/// Added on the user's request; complements FR-39/FR-40 agent performance reporting.
/// </summary>
public class RatingService : IRatingService
{
    private readonly MakanyDbContext _db;
    private readonly INotificationService _notifications;

    public RatingService(MakanyDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<List<RateableLeadViewModel>> ForCustomerAsync(string customerId, CancellationToken ct = default)
    {
        var leads = await _db.Leads.AsNoTracking()
            .Include(l => l.AssignedAgent)
            .Where(l => l.CustomerId == customerId &&
                        (l.Status == LeadStatus.Won || l.Status == LeadStatus.Lost))
            .OrderByDescending(l => l.StatusChangedAt ?? l.CreatedAt)
            .ToListAsync(ct);

        var leadIds = leads.Select(l => l.Id).ToList();
        var ratings = await _db.AgentRatings.AsNoTracking()
            .Where(r => r.CustomerId == customerId && leadIds.Contains(r.LeadId))
            .ToListAsync(ct);

        return leads.Select(l => new RateableLeadViewModel
        {
            Lead = l,
            AgentName = l.AssignedAgent?.FullName ?? Strings.Get("Unassigned"),
            ExistingRating = ratings.FirstOrDefault(r => r.LeadId == l.Id)
        }).ToList();
    }

    public async Task<ServiceResult> RateAsync(int leadId, string customerId, int stars, string? comment, CancellationToken ct = default)
    {
        if (stars is < 1 or > 5) return ServiceResult.Fail("Choose between 1 and 5 stars.");

        var lead = await _db.Leads.FirstOrDefaultAsync(l => l.Id == leadId, ct);
        if (lead is null || lead.CustomerId != customerId) return ServiceResult.Fail("Lead not found.");
        if (lead.Status is not (LeadStatus.Won or LeadStatus.Lost))
            return ServiceResult.Fail("You can rate the agent once the deal is closed (won or lost).");
        if (string.IsNullOrEmpty(lead.AssignedAgentId))
            return ServiceResult.Fail("This lead has no agent to rate.");

        var existing = await _db.AgentRatings.FirstOrDefaultAsync(r => r.LeadId == leadId && r.CustomerId == customerId, ct);
        if (existing is not null) return ServiceResult.Fail("You already rated the agent for this lead.");

        var rating = new AgentRating
        {
            LeadId = leadId,
            CustomerId = customerId,
            AgentId = lead.AssignedAgentId,
            Stars = stars,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.AgentRatings.Add(rating);

        _db.LeadActivities.Add(new LeadActivity
        {
            LeadId = leadId,
            Type = LeadActivityType.Note,
            Title = $"Customer rated the agent {stars}/5",
            Description = rating.Comment,
            CreatedAt = DateTime.UtcNow,
            CreatedById = customerId,
            CreatedByName = "Customer"
        });

        await _db.SaveChangesAsync(ct);

        await _notifications.NotifyUserAsync(lead.AssignedAgentId, "New customer rating",
            $"{lead.FullName} rated you {stars}/5.", $"/Leads/Details/{leadId}");

        return ServiceResult.Ok();
    }

    public Task<AgentRating?> ForLeadAsync(int leadId, CancellationToken ct = default) =>
        _db.AgentRatings.AsNoTracking().Include(r => r.Customer).Include(r => r.Agent)
            .FirstOrDefaultAsync(r => r.LeadId == leadId, ct);

    public async Task<double?> AverageForAgentAsync(string agentId, CancellationToken ct = default)
    {
        var ratings = await _db.AgentRatings.AsNoTracking().Where(r => r.AgentId == agentId)
            .Select(r => r.Stars).ToListAsync(ct);
        return ratings.Count == 0 ? null : Math.Round(ratings.Average(), 2);
    }

    public async Task<Dictionary<string, (double Average, int Count)>> AveragesByAgentAsync(CancellationToken ct = default)
    {
        var grouped = await _db.AgentRatings.AsNoTracking()
            .GroupBy(r => r.AgentId)
            .Select(g => new { AgentId = g.Key, Average = g.Average(r => (double)r.Stars), Count = g.Count() })
            .ToListAsync(ct);
        return grouped.ToDictionary(g => g.AgentId, g => (Math.Round(g.Average, 2), g.Count));
    }

    public async Task<double?> OverallAverageAsync(CancellationToken ct = default)
    {
        var stars = await _db.AgentRatings.AsNoTracking().Select(r => r.Stars).ToListAsync(ct);
        return stars.Count == 0 ? null : Math.Round(stars.Average(), 2);
    }
}
