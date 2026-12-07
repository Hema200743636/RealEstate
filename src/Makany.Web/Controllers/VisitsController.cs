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
using Makany.Web.ViewModels.Visits;
using Makany.Web.Resources;

namespace Makany.Web.Controllers;

[Authorize]
public class VisitsController : Controller
{
    private readonly IVisitService _visits;
    private readonly MakanyDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public VisitsController(IVisitService visits, MakanyDbContext db, UserManager<ApplicationUser> users)
    {
        _visits = visits;
        _db = db;
        _users = users;
    }

    /// <summary>FR-34: a customer sees and cancels their own visits.</summary>
    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = _users.GetUserId(User);
        var visits = await _visits.ForCustomerAsync(userId!, ct);
        var today = DateOnly.FromDateTime(DateTime.Now);
        return View(new VisitListViewModel
        {
            Visits = visits,
            IsStaff = false,
            UpcomingCount = visits.Count(v => v.VisitDate >= today && v.Status is VisitStatus.Pending or VisitStatus.Confirmed),
            TodayCount = visits.Count(v => v.VisitDate == today)
        });
    }

    /// <summary>FR-32: book a site visit by choosing a project, date and time.</summary>
    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> Book(int? unitId, int? projectId, CancellationToken ct)
    {
        var vm = new VisitBookingViewModel();
        await FillBookingListsAsync(vm, unitId, projectId, ct);

        // Opening the form for a reserved or sold unit says so at once instead of on submit.
        if (unitId.HasValue && vm.UnitId is null)
            TempData["Error"] = Strings.Get("This unit is not available any more.");

        return View(vm);
    }

    [Authorize(Policy = Policies.CustomerOnly)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(VisitBookingViewModel model, CancellationToken ct)
    {
        // A required field left empty must never create a visit, and the message under the field
        // must be ours instead of the framework's "The value '' is invalid." conversion text.
        if (model.ProjectId <= 0 || HasModelError(nameof(model.ProjectId)))
            RequireField(nameof(model.ProjectId), "Choose a project.");
        if (HasModelError(nameof(model.VisitDate)))
            RequireField(nameof(model.VisitDate), "Choose a date.");
        if (HasModelError(nameof(model.VisitTime)))
            RequireField(nameof(model.VisitTime), "Choose a time.");

        if (!ModelState.IsValid)
        {
            await FillBookingListsAsync(model, model.UnitId, model.ProjectId, ct);
            return View(model);
        }

        var userId = _users.GetUserId(User)!;
        var result = await _visits.BookAsync(userId, model, ct);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillBookingListsAsync(model, model.UnitId, model.ProjectId, ct);
            return View(model);
        }

        TempData["Success"] = Strings.Format("Your visit is booked for {0} at {1}. A sales agent will confirm it.",
                                  model.VisitDate.ToString("dd MMM yyyy"), model.VisitTime.ToString("HH:mm"));
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = Policies.CustomerOnly)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, CancellationToken ct)
    {
        var userId = _users.GetUserId(User)!;
        var result = await _visits.CancelAsync(id, userId, reason, ct);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? Strings.Get("Visit cancelled.") : result.Error;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>FR-35: Sales see the visits of their leads and update the status.</summary>
    [Authorize(Policy = Policies.Staff)]
    public async Task<IActionResult> Manage(VisitStatus? status, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var isSales = User.IsInRole(Roles.Sales) && !User.IsInRole(Roles.Manager) && !User.IsInRole(Roles.Admin);
        var agentScope = isSales ? _users.GetUserId(User) : null;
        var visits = await _visits.QueryAsync(status, from, to, agentScope, ct);
        var today = DateOnly.FromDateTime(DateTime.Now);

        return View(new VisitListViewModel
        {
            Visits = visits,
            IsStaff = true,
            Status = status,
            From = from,
            To = to,
            UpcomingCount = visits.Count(v => v.VisitDate >= today && v.Status is VisitStatus.Pending or VisitStatus.Confirmed),
            TodayCount = visits.Count(v => v.VisitDate == today)
        });
    }

    [Authorize(Policy = Policies.Staff)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(VisitStatusInputViewModel input, CancellationToken ct)
    {
        var privileged = User.IsInRole(Roles.Manager) || User.IsInRole(Roles.Admin);
        var userId = _users.GetUserId(User)!;

        if (!await _visits.CanManageAsync(input.VisitId, userId, privileged, ct))
            return Forbid();

        if (input.Status == VisitStatus.Cancelled && string.IsNullOrWhiteSpace(input.Reason))
        {
            TempData["Error"] = Strings.Get("Write the reason for cancelling this visit.");
            return RedirectToAction(nameof(Manage));
        }

        var user = await _users.GetUserAsync(User);
        var result = await _visits.UpdateStatusAsync(input.VisitId, input.Status, input.Reason?.Trim(), userId,
            user?.FullName ?? "Staff", ct);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? Strings.Format("Visit marked {0}.", input.Status.Label()) : result.Error;
        return RedirectToAction(nameof(Manage));
    }

    /// <summary>Units of a project for the booking form (only available units, BR-07).</summary>
    [Authorize(Policy = Policies.CustomerOnly)]
    public async Task<IActionResult> UnitsForProject(int projectId, CancellationToken ct)
    {
        var units = await _db.Units.AsNoTracking()
            .Where(u => u.Floor!.Building!.ProjectId == projectId)
            .OrderBy(u => (double)u.Price)
            .Select(u => new { u.Id, u.UnitType, u.UnitNumber, u.Area, u.Price, u.Status })
            .ToListAsync(ct);
        return Json(units.Select(u => new
        {
            id = u.Id,
            text = u.Status == UnitStatus.Available
                ? $"{u.UnitType.Label()} {u.UnitNumber} - {Ui.Area(u.Area)} - {u.Price.Money()}"
                : $"{u.UnitType.Label()} {u.UnitNumber} - {Ui.Area(u.Area)} - {u.Status.Label()}",
            disabled = u.Status != UnitStatus.Available
        }).ToList());
    }

    /// <summary>True when binding already recorded an error for this field (an empty value, for example).</summary>
    private bool HasModelError(string key) =>
        ModelState.TryGetValue(key, out var entry) && entry!.Errors.Count > 0;

    /// <summary>
    /// Replaces the framework's binding message for an empty required field with our own text,
    /// keeping whatever the customer typed in the field.
    /// </summary>
    private void RequireField(string key, string message)
    {
        var hasEntry = ModelState.TryGetValue(key, out var entry);
        var raw = hasEntry ? entry!.RawValue : null;
        var attempted = hasEntry ? entry!.AttemptedValue : null;
        ModelState.Remove(key);
        if (hasEntry)
            ModelState.SetModelValue(key, raw, attempted);
        ModelState.AddModelError(key, Strings.Get(message));
    }

    private async Task FillBookingListsAsync(VisitBookingViewModel vm, int? unitId, int? projectId, CancellationToken ct)
    {
        vm.Projects = await _db.Projects.AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new SelectListItem(p.Name, p.Id.ToString()))
            .ToListAsync(ct);

        if (unitId.HasValue)
        {
            var unit = await _db.Units.AsNoTracking()
                .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
                .FirstOrDefaultAsync(u => u.Id == unitId.Value, ct);
            if (unit is not null)
            {
                // Only an available unit can be booked, so a reserved or sold one is not claimed
                // on the form after a rejected submit; the dropdown falls back to a general visit.
                if (unit.Status == UnitStatus.Available)
                {
                    vm.UnitId = unit.Id;
                    vm.UnitName = $"{unit.UnitType.Label()} {unit.UnitNumber}";
                }
                else
                {
                    vm.UnitId = null;
                    vm.UnitName = null;
                }

                vm.ProjectId = unit.Floor!.Building!.ProjectId;
                vm.ProjectName = unit.Floor.Building.Project?.Name;
            }
        }
        else if (projectId.HasValue)
        {
            vm.ProjectId = projectId.Value;
        }

        if (vm.ProjectId == 0 && vm.Projects.Count > 0)
            vm.ProjectId = int.Parse(vm.Projects[0].Value!);

        // Reserved and sold units stay in the list but cannot be picked (the service still refuses them).
        var units = await _db.Units.AsNoTracking()
            .Where(u => u.Floor!.Building!.ProjectId == vm.ProjectId)
            .OrderBy(u => (double)u.Price)
            .Select(u => new { u.Id, u.UnitType, u.UnitNumber, u.Area, u.Status })
            .ToListAsync(ct);

        vm.Units = units
            .Select(u => new SelectListItem(
                u.Status == UnitStatus.Available
                    ? $"{u.UnitType.Label()} {u.UnitNumber} - {Ui.Area(u.Area)}"
                    : $"{u.UnitType.Label()} {u.UnitNumber} - {Ui.Area(u.Area)} ({u.Status.Label()})",
                u.Id.ToString())
            { Disabled = u.Status != UnitStatus.Available })
            .ToList();
    }
}
