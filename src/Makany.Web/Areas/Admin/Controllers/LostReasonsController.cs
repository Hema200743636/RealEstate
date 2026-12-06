using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Entities;
using Makany.Web.Services;
using Makany.Web.ViewModels.Admin;
using Makany.Web.Resources;

namespace Makany.Web.Areas.Admin.Controllers;

/// <summary>Lookup data used when a lead is marked lost (BR-08, FR-31).</summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class LostReasonsController : Controller
{
    private readonly MakanyDbContext _db;

    public LostReasonsController(MakanyDbContext db) => _db = db;

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await _db.LostReasons.AsNoTracking().OrderBy(r => r.SortOrder).ToListAsync(ct));

    public IActionResult Create() => View(new LostReasonFormViewModel { IsActive = true });

    /// <summary>Two reasons with the same name make the lost-lead report ambiguous. Checked here, no DB index.</summary>
    private async Task CheckNameAsync(LostReasonFormViewModel model, CancellationToken ct)
    {
        var name = (model.Name ?? string.Empty).Trim();
        if (name.Length == 0) return;
        if (await _db.LostReasons.AsNoTracking().AnyAsync(r => r.Name == name && r.Id != model.Id, ct))
            ModelState.AddModelError(nameof(model.Name), Strings.Get("A lost reason with this name already exists."));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LostReasonFormViewModel model, CancellationToken ct)
    {
        await CheckNameAsync(model, ct);
        if (!ModelState.IsValid) return View(model);

        _db.LostReasons.Add(new LostReason
        {
            Name = model.Name.Trim(),
            IsActive = model.IsActive,
            SortOrder = model.SortOrder
        });
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Lost reason added.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var reason = await _db.LostReasons.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (reason is null) return NotFound();

        return View(new LostReasonFormViewModel
        {
            Id = reason.Id,
            Name = reason.Name,
            IsActive = reason.IsActive,
            SortOrder = reason.SortOrder
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(LostReasonFormViewModel model, CancellationToken ct)
    {
        await CheckNameAsync(model, ct);
        if (!ModelState.IsValid) return View(model);

        var reason = await _db.LostReasons.FirstOrDefaultAsync(r => r.Id == model.Id, ct);
        if (reason is null) return NotFound();

        reason.Name = model.Name.Trim();
        reason.IsActive = model.IsActive;
        reason.SortOrder = model.SortOrder;
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Lost reason updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, CancellationToken ct)
    {
        var reason = await _db.LostReasons.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (reason is null) return NotFound();

        reason.IsActive = !reason.IsActive;
        await _db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }
}
