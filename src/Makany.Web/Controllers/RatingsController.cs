using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Web.Services;
using Makany.Web.ViewModels.Ratings;
using Makany.Web.Resources;

namespace Makany.Web.Controllers;

/// <summary>Customer rating of the Sales Agent after a lead is dealt with.</summary>
[Authorize]
public class RatingsController : Controller
{
    private readonly IRatingService _ratings;
    private readonly INotificationService _notifications;
    private readonly MakanyDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public RatingsController(IRatingService ratings, INotificationService notifications,
        MakanyDbContext db, UserManager<ApplicationUser> users)
    {
        _ratings = ratings;
        _notifications = notifications;
        _db = db;
        _users = users;
    }

    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = _users.GetUserId(User);
        var items = await _ratings.ForCustomerAsync(userId!, ct);
        return View(new RatingListViewModel
        {
            Items = items,
            PendingCount = items.Count(i => i.CanRate)
        });
    }

    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> Rate(int leadId, CancellationToken ct)
    {
        var userId = _users.GetUserId(User);
        var lead = await _db.Leads.Include(l => l.AssignedAgent).FirstOrDefaultAsync(l => l.Id == leadId, ct);
        if (lead is null || lead.CustomerId != userId) return NotFound();

        if (await _ratings.ForLeadAsync(leadId, ct) is not null)
        {
            TempData["Info"] = Strings.Get("You already rated the agent for this lead.");
            return RedirectToAction(nameof(Index));
        }

        if (lead.Status is not (Domain.Enums.LeadStatus.Won or Domain.Enums.LeadStatus.Lost))
        {
            TempData["Error"] = Strings.Get("You can rate the agent once the deal is closed (won or lost).");
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrEmpty(lead.AssignedAgentId))
        {
            TempData["Error"] = Strings.Get("This lead has no agent to rate.");
            return RedirectToAction(nameof(Index));
        }

        return View(new RatingInputViewModel
        {
            LeadId = lead.Id,
            AgentName = lead.AssignedAgent?.FullName,
            LeadName = lead.FullName
        });
    }

    [Authorize(Policy = Policies.CustomerOnly)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rate(RatingInputViewModel model, CancellationToken ct)
    {
        var userId = _users.GetUserId(User);
        if (!ModelState.IsValid)
        {
            var lead = await _db.Leads.Include(l => l.AssignedAgent).FirstOrDefaultAsync(l => l.Id == model.LeadId, ct);
            model.AgentName = lead?.AssignedAgent?.FullName;
            model.LeadName = lead?.FullName;
            return View(model);
        }

        var result = await _ratings.RateAsync(model.LeadId, userId!, model.Stars, model.Comment, ct);
        if (!result.Succeeded)
        {
            TempData["Error"] = Strings.Get(result.Error ?? string.Empty);
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = Strings.Get("Thanks for rating your sales agent.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Rating overview for managers and admins (adds to the agent performance report).</summary>
    [Authorize(Policy = Policies.Management)]
    public async Task<IActionResult> Overview(CancellationToken ct)
    {
        // A rating is a record of the agent's performance, so it still counts after its lead is
        // soft-deleted. IgnoreQueryFilters stops the Lead filter from dropping those rows through
        // the required-navigation join, which made this page disagree with the dashboards.
        var rows = await _db.AgentRatings.AsNoTracking()
            .IgnoreQueryFilters()
            .Include(r => r.Agent)
            .Include(r => r.Customer)
            .Include(r => r.Lead)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var agents = rows.GroupBy(r => r.AgentId)
            .Select(g => new AgentRatingSummary
            {
                AgentName = g.First().Agent?.FullName ?? "Unknown",
                Count = g.Count(),
                Average = Math.Round(g.Average(r => r.Stars), 2),
                FiveStar = g.Count(r => r.Stars == 5),
                OneStar = g.Count(r => r.Stars == 1)
            })
            .OrderByDescending(a => a.Average)
            .ToList();

        ViewBag.Agents = agents;
        ViewBag.Overall = rows.Count == 0 ? (double?)null : Math.Round(rows.Average(r => r.Stars), 2);
        return View(rows);
    }
}

