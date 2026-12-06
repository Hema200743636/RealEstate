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

/// <summary>FR-10: Admin manages buildings inside a project.</summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class BuildingsController : Controller
{
    private readonly MakanyDbContext _db;

    public BuildingsController(MakanyDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? projectId, CancellationToken ct)
    {
        var query = _db.Buildings.AsNoTracking().Include(b => b.Project).Include(b => b.Floors).AsQueryable();
        if (projectId.HasValue) query = query.Where(b => b.ProjectId == projectId.Value);

        ViewBag.Projects = await ProjectListAsync(ct);
        ViewBag.ProjectId = projectId;
        return View(await query.OrderBy(b => b.Project!.Name).ThenBy(b => b.Name).ToListAsync(ct));
    }

    public async Task<IActionResult> Create(int? projectId, CancellationToken ct) =>
        View(new BuildingFormViewModel { ProjectId = projectId ?? 0, Projects = await ProjectListAsync(ct) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BuildingFormViewModel model, CancellationToken ct)
    {
        await CheckBuildingNameAsync(model, ct);
        if (!ModelState.IsValid)
        {
            model.Projects = await ProjectListAsync(ct);
            return View(model);
        }

        _db.Buildings.Add(new Building { ProjectId = model.ProjectId, Name = model.Name.Trim() });
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Building created.");
        return RedirectToAction(nameof(Index), new { projectId = model.ProjectId });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var building = await _db.Buildings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);
        if (building is null) return NotFound();

        return View(new BuildingFormViewModel
        {
            Id = building.Id,
            ProjectId = building.ProjectId,
            Name = building.Name,
            Projects = await ProjectListAsync(ct)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(BuildingFormViewModel model, CancellationToken ct)
    {
        await CheckBuildingNameAsync(model, ct);
        if (!ModelState.IsValid)
        {
            model.Projects = await ProjectListAsync(ct);
            return View(model);
        }

        var building = await _db.Buildings.FirstOrDefaultAsync(b => b.Id == model.Id, ct);
        if (building is null) return NotFound();

        building.ProjectId = model.ProjectId;
        building.Name = model.Name.Trim();
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Building updated.");
        return RedirectToAction(nameof(Index), new { projectId = model.ProjectId });
    }

    /// <summary>A building name has to be unique inside its project: "Building A" twice is ambiguous.</summary>
    private async Task CheckBuildingNameAsync(BuildingFormViewModel model, CancellationToken ct)
    {
        if (!await _db.Projects.AsNoTracking().AnyAsync(p => p.Id == model.ProjectId, ct))
        {
            ModelState.AddModelError(nameof(model.ProjectId), Strings.Get("Choose a project"));
            return;
        }
        var name = (model.Name ?? string.Empty).Trim();
        if (name.Length == 0) return;
        if (await _db.Buildings.AsNoTracking()
                .AnyAsync(b => b.ProjectId == model.ProjectId && b.Name == name && b.Id != model.Id, ct))
            ModelState.AddModelError(nameof(model.Name),
                Strings.Get("A building with this name already exists in this project."));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var building = await _db.Buildings.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (building is null) return NotFound();

        // Same soft cascade as projects: the floors and units go with the building.
        var floors = await _db.Floors.Where(f => f.BuildingId == id).ToListAsync(ct);
        var floorIds = floors.Select(f => f.Id).ToList();
        var units = await _db.Units.Where(u => floorIds.Contains(u.FloorId)).ToListAsync(ct);

        foreach (var floor in floors) floor.SoftDelete();
        foreach (var unit in units) unit.SoftDelete();
        building.SoftDelete();

        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Building deleted. Its floors, units and plans are hidden with it.");
        return RedirectToAction(nameof(Index), new { projectId = building.ProjectId });
    }

    private async Task<List<SelectListItem>> ProjectListAsync(CancellationToken ct) =>
        await _db.Projects.AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToListAsync(ct);
}
