using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Web.Services;
using Makany.Web.ViewModels.Admin;
using Makany.Web.Resources;

namespace Makany.Web.Areas.Admin.Controllers;

/// <summary>FR-11: Admin manages floors inside a building.</summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class FloorsController : Controller
{
    private readonly MakanyDbContext _db;

    public FloorsController(MakanyDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? buildingId, CancellationToken ct)
    {
        var query = _db.Floors.AsNoTracking().Include(f => f.Building!).ThenInclude(b => b.Project).Include(f => f.Units).AsQueryable();
        if (buildingId.HasValue) query = query.Where(f => f.BuildingId == buildingId.Value);

        ViewBag.Buildings = await BuildingListAsync(ct);
        ViewBag.BuildingId = buildingId;
        return View(await query.OrderBy(f => f.Building!.Project!.Name).ThenBy(f => f.Building!.Name).ThenBy(f => f.Number).ToListAsync(ct));
    }

    public async Task<IActionResult> Create(int? buildingId, CancellationToken ct) =>
        View(new FloorFormViewModel { BuildingId = buildingId ?? 0, Buildings = await BuildingListAsync(ct) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FloorFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Buildings = await BuildingListAsync(ct);
            return View(model);
        }

        _db.Floors.Add(new Floor { BuildingId = model.BuildingId, Number = model.Number, Name = model.Name });
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Floor created.");
        return RedirectToAction(nameof(Index), new { buildingId = model.BuildingId });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var floor = await _db.Floors.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
        if (floor is null) return NotFound();

        return View(new FloorFormViewModel
        {
            Id = floor.Id,
            BuildingId = floor.BuildingId,
            Number = floor.Number,
            Name = floor.Name,
            Buildings = await BuildingListAsync(ct)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(FloorFormViewModel model, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Buildings = await BuildingListAsync(ct);
            return View(model);
        }

        var floor = await _db.Floors.FirstOrDefaultAsync(f => f.Id == model.Id, ct);
        if (floor is null) return NotFound();

        floor.BuildingId = model.BuildingId;
        floor.Number = model.Number;
        floor.Name = model.Name;
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Floor updated.");
        return RedirectToAction(nameof(Index), new { buildingId = model.BuildingId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var floor = await _db.Floors.FirstOrDefaultAsync(f => f.Id == id, ct);
        if (floor is null) return NotFound();

        floor.SoftDelete();
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Floor deleted.");
        return RedirectToAction(nameof(Index), new { buildingId = floor.BuildingId });
    }

    private async Task<List<SelectListItem>> BuildingListAsync(CancellationToken ct) =>
        await _db.Buildings.AsNoTracking().Include(b => b.Project).OrderBy(b => b.Project!.Name).ThenBy(b => b.Name)
            .Select(b => new SelectListItem($"{b.Project!.Name} - {b.Name}", b.Id.ToString())).ToListAsync(ct);
}
