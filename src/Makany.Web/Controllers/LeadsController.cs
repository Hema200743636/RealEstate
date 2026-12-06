using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.Services;
using Makany.Web.ViewModels.Common;
using Makany.Web.ViewModels.Leads;
using Makany.Web.Resources;

namespace Makany.Web.Controllers;

/// <summary>
/// CRM screens. Sales see only their own leads (BR-06); Managers and Admins see everything
/// and can assign or reassign (FR-36).
/// </summary>
[Authorize(Policy = Policies.Staff)]
public class LeadsController : Controller
{
    private readonly ILeadService _leads;
    private readonly MakanyDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public LeadsController(ILeadService leads, MakanyDbContext db, UserManager<ApplicationUser> users)
    {
        _leads = leads;
        _db = db;
        _users = users;
    }

    private bool IsManagement => User.IsInRole(Roles.Manager) || User.IsInRole(Roles.Admin);

    private string? ScopeAgentId => IsManagement ? null : _users.GetUserId(User);

    public async Task<IActionResult> Index(LeadFilter filter, CancellationToken ct)
    {
        var page = await _leads.SearchAsync(filter, ScopeAgentId, 15, ct);
        var agentNames = await _db.Users.AsNoTracking()
            .Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Sales)))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, ct);

        var pageIds = page.Select(l => l.Id).ToList();
        var lastActivity = (await _db.LeadActivities.AsNoTracking()
                .Where(a => pageIds.Contains(a.LeadId))
                .GroupBy(a => a.LeadId)
                .Select(g => new { LeadId = g.Key, At = g.Max(a => a.CreatedAt) })
                .ToListAsync(ct))
            .ToDictionary(x => x.LeadId, x => x.At);

        var vm = new LeadListViewModel
        {
            Filter = filter,
            CanAssign = IsManagement,
            CanCreate = true,
            Agents = agentNames.Select(a => new SelectListItem(a.Value, a.Key)).ToList(),
            Projects = await _db.Projects.AsNoTracking().OrderBy(p => p.Name)
                .Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToListAsync(ct),
            StatusCounts = await _leads.StatusCountsAsync(ScopeAgentId, ct),
            Results = new PagedList<LeadRowViewModel>(
                page.Select(l => new LeadRowViewModel
                {
                    Id = l.Id,
                    FullName = l.FullName,
                    Phone = l.Phone,
                    Email = l.Email,
                    Source = l.Source,
                    Status = l.Status,
                    AgentName = l.AssignedAgent?.FullName,
                    InterestedUnits = string.Join(", ", l.Interests
                        .Select(i => i.Unit is null ? "" : $"{i.Unit.UnitType} {i.Unit.UnitNumber}")
                        .Where(x => x != "")),
                    NextFollowUp = l.FollowUps.Where(f => f.NextFollowUpDate != null)
                        .OrderBy(f => f.NextFollowUpDate).Select(f => f.NextFollowUpDate).FirstOrDefault(),
                    CreatedAt = l.CreatedAt,
                    LastActivityAt = lastActivity.TryGetValue(l.Id, out var lastAt) ? lastAt : l.CreatedAt,
                    IsOverdue = l.FollowUps.Any(f => f.NextFollowUpDate < DateOnly.FromDateTime(DateTime.Now))
                }).ToList(),
                page.TotalCount, page.Page, page.PageSize)
        };

        vm.Agents.Insert(0, new SelectListItem(Strings.Get("Unassigned"), "unassigned"));
        return View(vm);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        if (!await _leads.CanAccessAsync(id, userId, IsManagement, ct)) return Forbid();

        var lead = await _leads.GetDetailsAsync(id, ct);
        if (lead is null) return NotFound();

        return View(new LeadDetailsViewModel
        {
            Lead = lead,
            Activities = lead.Activities.ToList(),
            FollowUps = lead.FollowUps.ToList(),
            Visits = lead.Visits.ToList(),
            InterestedUnits = lead.Interests.Where(i => i.Unit is not null).Select(i => i.Unit!).ToList(),
            Agents = await AgentSelectListAsync(ct),
            LostReasons = await _db.LostReasons.AsNoTracking().Where(r => r.IsActive).OrderBy(r => r.SortOrder).ToListAsync(ct),
            Rating = await _db.AgentRatings.AsNoTracking().Include(r => r.Customer).FirstOrDefaultAsync(r => r.LeadId == id, ct),
            CanAssign = IsManagement,
            CanEdit = true,
            IsMine = lead.AssignedAgentId == userId,
            Statuses = Enum.GetValues<LeadStatus>()
        });
    }

    public async Task<IActionResult> Create(CancellationToken ct) =>
        View(await BuildFormAsync(new LeadFormViewModel { CanAssign = IsManagement }, ct));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LeadFormViewModel model, CancellationToken ct)
    {
        model.CanAssign = IsManagement;
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model, ct));

        var user = await _users.GetUserAsync(User);
        var lead = await _leads.CreateAsync(model, user?.Id, user?.FullName ?? "Staff", ct);
        TempData["Success"] = Strings.Format("Lead {0} created.", lead.FullName);
        return RedirectToAction(nameof(Details), new { id = lead.Id });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        if (!await _leads.CanAccessAsync(id, userId, IsManagement, ct)) return Forbid();

        var lead = await _leads.GetDetailsAsync(id, ct);
        if (lead is null) return NotFound();

        return View(await BuildFormAsync(new LeadFormViewModel
        {
            Id = lead.Id,
            FullName = lead.FullName,
            Phone = lead.Phone,
            Email = lead.Email,
            Source = lead.Source,
            AssignedAgentId = lead.AssignedAgentId,
            Notes = lead.Notes,
            SelectedUnitIds = lead.Interests.Select(i => i.UnitId).ToList(),
            CanAssign = IsManagement
        }, ct));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(LeadFormViewModel model, CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        if (!await _leads.CanAccessAsync(model.Id, userId, IsManagement, ct)) return Forbid();

        model.CanAssign = IsManagement;
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model, ct));

        var user = await _users.GetUserAsync(User);
        var result = await _leads.UpdateAsync(model, user?.Id, user?.FullName ?? "Staff", ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(await BuildFormAsync(model, ct));
        }

        TempData["Success"] = Strings.Get("Lead updated.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(StatusChangeInputViewModel input, CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        if (!await _leads.CanAccessAsync(input.LeadId, userId, IsManagement, ct)) return Forbid();

        var user = await _users.GetUserAsync(User);
        var result = await _leads.ChangeStatusAsync(input.LeadId, input.Status, input.LostReasonId,
            input.LostReasonNotes, userId, user?.FullName ?? "Staff", ct);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? Strings.Format("Lead status changed to {0}.", input.Status.Label())
            : result.Error;
        return RedirectToAction(nameof(Details), new { id = input.LeadId });
    }

    [HttpPost]
    [Authorize(Policy = Policies.Management)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int leadId, string? agentId, CancellationToken ct)
    {
        var user = await _users.GetUserAsync(User);
        var result = await _leads.AssignAsync(leadId, agentId, user?.Id, user?.FullName ?? "Manager", ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? Strings.Get("Lead assignment updated.") : result.Error;
        return RedirectToAction(nameof(Details), new { id = leadId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FollowUp(FollowUpInputViewModel input, CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        if (!await _leads.CanAccessAsync(input.LeadId, userId, IsManagement, ct)) return Forbid();

        if (input.DueDate is null)
        {
            TempData["Error"] = Strings.Get("Choose the follow-up date.");
            return RedirectToAction(nameof(Details), new { id = input.LeadId });
        }
        if (string.IsNullOrWhiteSpace(input.Notes))
        {
            TempData["Error"] = Strings.Get("Write what was discussed.");
            return RedirectToAction(nameof(Details), new { id = input.LeadId });
        }
        if (!ModelState.IsValid)
        {
            TempData["Error"] = Strings.Get("The follow-up could not be saved. Check the date and notes.");
            return RedirectToAction(nameof(Details), new { id = input.LeadId });
        }

        var user = await _users.GetUserAsync(User);
        var result = await _leads.AddFollowUpAsync(input, userId, user?.FullName ?? "Staff", ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? Strings.Get("Follow-up logged.") : result.Error;
        return RedirectToAction(nameof(Details), new { id = input.LeadId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Note(int leadId, string note, CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        if (!await _leads.CanAccessAsync(leadId, userId, IsManagement, ct)) return Forbid();

        if (string.IsNullOrWhiteSpace(note))
        {
            TempData["Error"] = Strings.Get("Write a note first.");
            return RedirectToAction(nameof(Details), new { id = leadId });
        }

        var user = await _users.GetUserAsync(User);
        var result = await _leads.AddNoteAsync(leadId, note, userId, user?.FullName ?? "Staff", ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? Strings.Get("Note added.") : Strings.Get(result.Error ?? string.Empty);
        return RedirectToAction(nameof(Details), new { id = leadId });
    }

    [HttpPost]
    [Authorize(Policy = Policies.Management)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var user = await _users.GetUserAsync(User);
        await _leads.SoftDeleteAsync(id, user?.Id, user?.FullName ?? "Manager", ct);
        TempData["Success"] = Strings.Get("Lead deleted. The history is kept.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Marks a follow-up done: it leaves the Overdue / Today / Upcoming buckets and the timeline records it.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteFollowUp(int id, string? returnTo, CancellationToken ct)
    {
        var followUp = await _db.FollowUps.FirstOrDefaultAsync(f => f.Id == id, ct);
        if (followUp is null) return NotFound();

        var userId = _users.GetUserId(User)!;
        if (!await _leads.CanAccessAsync(followUp.LeadId, userId, IsManagement, ct)) return Forbid();

        if (followUp.NextFollowUpDate is null && followUp.IsCompleted)
        {
            TempData["Error"] = Strings.Get("This follow-up is already done.");
        }
        else
        {
            var user = await _users.GetUserAsync(User);
            followUp.IsCompleted = true;
            followUp.CompletedAt = DateTime.UtcNow;
            followUp.NextFollowUpDate = null;
            _db.LeadActivities.Add(new LeadActivity
            {
                LeadId = followUp.LeadId,
                Type = LeadActivityType.FollowUp,
                Title = "Follow-up marked done",
                Description = followUp.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedById = userId,
                CreatedByName = user?.FullName ?? "Staff"
            });
            await _db.SaveChangesAsync(ct);
            TempData["Success"] = Strings.Get("Follow-up marked done.");
        }

        return returnTo == "lead"
            ? RedirectToAction(nameof(Details), new { id = followUp.LeadId })
            : RedirectToAction(nameof(MyFollowUps));
    }

    /// <summary>FR-38: today's and overdue follow-ups for the signed-in agent.</summary>
    public async Task<IActionResult> MyFollowUps(CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        var today = DateOnly.FromDateTime(DateTime.Now);
        var followUps = await _leads.FollowUpsDueAsync(userId, today, ct);

        ViewBag.Today = today;
        return View(followUps);
    }

    private async Task<List<SelectListItem>> AgentSelectListAsync(CancellationToken ct)
    {
        var agents = await _db.Users.AsNoTracking()
            .Where(u => u.IsActive && _db.UserRoles.Any(ur => ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Sales)))
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

        return agents.Select(a => new SelectListItem(a.FullName, a.Id)).ToList();
    }

    private async Task<LeadFormViewModel> BuildFormAsync(LeadFormViewModel model, CancellationToken ct)
    {
        model.Agents = await AgentSelectListAsync(ct);
        model.AvailableUnits = await _db.Units.AsNoTracking()
            .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .Where(u => u.Status == UnitStatus.Available)
            .OrderBy(u => (double)u.Price)
            .Take(150)
            .ToListAsync(ct);
        return model;
    }
}
