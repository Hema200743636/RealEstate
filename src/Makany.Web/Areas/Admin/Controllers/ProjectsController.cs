using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Web.Services;
using Makany.Web.ViewModels.Admin;
using Makany.Web.Resources;

namespace Makany.Web.Areas.Admin.Controllers;

/// <summary>FR-09: Admin manages projects (soft delete, FR-15).</summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class ProjectsController : Controller
{
    private readonly MakanyDbContext _db;

    public ProjectsController(MakanyDbContext db) => _db = db;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var projects = await _db.Projects.AsNoTracking()
            .Include(p => p.Buildings)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

        ViewBag.UnitCounts = await _db.Units.AsNoTracking()
            .GroupBy(u => u.Floor!.Building!.ProjectId)
            .Select(g => new { ProjectId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.ProjectId, g => g.Count, ct);

        return View(projects);
    }

    public IActionResult Create() => View(new ProjectFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectFormViewModel model, CancellationToken ct)
    {
        await CheckProjectNameAsync(model, ct);
        if (!ModelState.IsValid) return View(model);

        _db.Projects.Add(new Project
        {
            Name = model.Name.Trim(),
            Location = model.Location.Trim(),
            Address = model.Address,
            Description = model.Description,
            DeliveryDate = model.DeliveryDate
        });
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Project created.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var project = await _db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (project is null) return NotFound();

        return View(new ProjectFormViewModel
        {
            Id = project.Id,
            Name = project.Name,
            Location = project.Location,
            Address = project.Address,
            Description = project.Description,
            DeliveryDate = project.DeliveryDate
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProjectFormViewModel model, CancellationToken ct)
    {
        await CheckProjectNameAsync(model, ct);
        if (!ModelState.IsValid) return View(model);

        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == model.Id, ct);
        if (project is null) return NotFound();

        project.Name = model.Name.Trim();
        project.Location = model.Location.Trim();
        project.Address = model.Address;
        project.Description = model.Description;
        project.DeliveryDate = model.DeliveryDate;
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Project updated.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Project names appear in every picker, so two projects cannot share one.</summary>
    private async Task CheckProjectNameAsync(ProjectFormViewModel model, CancellationToken ct)
    {
        var name = (model.Name ?? string.Empty).Trim();
        if (name.Length == 0) return;
        if (await _db.Projects.AsNoTracking().AnyAsync(p => p.Name == name && p.Id != model.Id, ct))
            ModelState.AddModelError(nameof(model.Name), Strings.Get("A project with this name already exists."));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (project is null) return NotFound();

        // Soft delete cascades down the catalogue: nothing is left pointing at a hidden parent.
        var buildings = await _db.Buildings.Where(b => b.ProjectId == id).ToListAsync(ct);
        var buildingIds = buildings.Select(b => b.Id).ToList();
        var floors = await _db.Floors.Where(f => buildingIds.Contains(f.BuildingId)).ToListAsync(ct);
        var floorIds = floors.Select(f => f.Id).ToList();
        var units = await _db.Units.Where(u => floorIds.Contains(u.FloorId)).ToListAsync(ct);

        foreach (var building in buildings) building.SoftDelete();
        foreach (var floor in floors) floor.SoftDelete();
        foreach (var unit in units) unit.SoftDelete();
        project.SoftDelete();

        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Project deleted. Its buildings, floors, units, payment plans and media are hidden with it.");
        return RedirectToAction(nameof(Index));
    }
}
