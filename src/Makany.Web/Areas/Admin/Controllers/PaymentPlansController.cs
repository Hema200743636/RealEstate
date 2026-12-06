using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Entities;
using Makany.Web.Services;
using Makany.Web.ViewModels.Admin;
using Makany.Web.Resources;

namespace Makany.Web.Areas.Admin.Controllers;

/// <summary>FR-13: Admin defines payment plans per unit.</summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class PaymentPlansController : Controller
{
    private readonly MakanyDbContext _db;

    public PaymentPlansController(MakanyDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var query = _db.PaymentPlans.AsNoTracking()
            .Include(p => p.Unit!).ThenInclude(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.Unit!.UnitNumber.Contains(search.Trim()));

        ViewBag.Search = search;
        return View(await query.OrderBy(p => p.UnitId).ThenBy(p => p.Name).Take(300).ToListAsync(ct));
    }

    public async Task<IActionResult> Create(int? unitId, CancellationToken ct) =>
        View(new PaymentPlanFormViewModel { UnitId = unitId ?? 0, Units = await UnitListAsync(ct) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PaymentPlanFormViewModel model, CancellationToken ct)
    {
        await CheckUnitAsync(model, ct);
        if (!ModelState.IsValid)
        {
            model.Units = await UnitListAsync(ct);
            return View(model);
        }

        _db.PaymentPlans.Add(new PaymentPlan
        {
            UnitId = model.UnitId,
            Name = model.Name.Trim(),
            DownPaymentPercent = model.DownPaymentPercent,
            Years = model.Years,
            Frequency = model.Frequency,
            AnnualInterestRate = model.AnnualInterestRate
        });
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Payment plan created.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var plan = await _db.PaymentPlans.AsNoTracking().Include(p => p.Unit)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
        if (plan is null) return NotFound();

        return View(new PaymentPlanFormViewModel
        {
            Id = plan.Id,
            UnitId = plan.UnitId,
            Name = plan.Name,
            DownPaymentPercent = plan.DownPaymentPercent,
            Years = plan.Years,
            Frequency = plan.Frequency,
            AnnualInterestRate = plan.AnnualInterestRate,
            UnitName = plan.Unit?.UnitNumber,
            Units = await UnitListAsync(ct)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PaymentPlanFormViewModel model, CancellationToken ct)
    {
        await CheckUnitAsync(model, ct);
        if (!ModelState.IsValid)
        {
            model.Units = await UnitListAsync(ct);
            return View(model);
        }

        var plan = await _db.PaymentPlans.FirstOrDefaultAsync(p => p.Id == model.Id, ct);
        if (plan is null) return NotFound();

        plan.UnitId = model.UnitId;
        plan.Name = model.Name.Trim();
        plan.DownPaymentPercent = model.DownPaymentPercent;
        plan.Years = model.Years;
        plan.Frequency = model.Frequency;
        plan.AnnualInterestRate = model.AnnualInterestRate;
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Payment plan updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var plan = await _db.PaymentPlans.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (plan is null) return NotFound();

        _db.PaymentPlans.Remove(plan);
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Payment plan removed.");
        return RedirectToAction(nameof(Index));
    }

    private async Task CheckUnitAsync(PaymentPlanFormViewModel model, CancellationToken ct)
    {
        if (!await _db.Units.AsNoTracking().AnyAsync(u => u.Id == model.UnitId, ct))
            ModelState.AddModelError(nameof(model.UnitId), Strings.Get("Choose a unit"));
    }

    private async Task<List<SelectListItem>> UnitListAsync(CancellationToken ct) =>
        await _db.Units.AsNoTracking()
            .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .OrderBy(u => u.Floor!.Building!.Project!.Name).ThenBy(u => u.UnitNumber)
            .Take(300)
            .Select(u => new SelectListItem(
                $"{u.Floor!.Building!.Project!.Name} - {u.UnitType} {u.UnitNumber} ({u.Price:N0} EGP)",
                u.Id.ToString()))
            .ToListAsync(ct);
}
