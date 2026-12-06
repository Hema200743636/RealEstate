using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.Services;
using Makany.Web.ViewModels.Admin;
using Makany.Web.ViewModels.Common;
using Makany.Web.Resources;

namespace Makany.Web.Areas.Admin.Controllers;

/// <summary>FR-12: Admin manages units inside a floor (soft delete, FR-15).</summary>
[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class UnitsController : Controller
{
    private readonly MakanyDbContext _db;

    public UnitsController(MakanyDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search, int? projectId, UnitStatus? status, int page = 1, CancellationToken ct = default)
    {
        var query = _db.Units.AsNoTracking()
            .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(u => u.UnitNumber.Contains(search.Trim()));
        if (projectId.HasValue) query = query.Where(u => u.Floor!.Building!.ProjectId == projectId.Value);
        if (status.HasValue) query = query.Where(u => u.Status == status.Value);

        var paged = await PagedList<Unit>.CreateAsync(
            query.OrderBy(u => u.Floor!.Building!.Project!.Name).ThenBy(u => u.UnitNumber), page, 20, ct);

        return View(new AdminUnitListViewModel
        {
            Units = paged,
            Search = search,
            ProjectId = projectId,
            Status = status,
            Projects = await _db.Projects.AsNoTracking().OrderBy(p => p.Name)
                .Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToListAsync(ct)
        });
    }

    public async Task<IActionResult> Create(int? floorId, CancellationToken ct)
    {
        var model = new UnitFormViewModel { Floors = await FloorListAsync(ct) };
        if (floorId.HasValue) model.FloorId = floorId.Value;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UnitFormViewModel model, CancellationToken ct)
    {
        await ValidateUnitAsync(model, existing: null, ct);
        if (!ModelState.IsValid)
        {
            model.Floors = await FloorListAsync(ct);
            return View(model);
        }

        _db.Units.Add(new Unit
        {
            FloorId = model.FloorId,
            UnitNumber = model.UnitNumber.Trim(),
            UnitType = model.UnitType,
            FinishingType = model.FinishingType,
            Status = model.Status,
            Price = model.Price,
            Area = model.Area,
            Bedrooms = model.Bedrooms,
            Bathrooms = model.Bathrooms,
            DeliveryDate = model.DeliveryDate,
            Description = model.Description
        });
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Unit created.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var unit = await _db.Units.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (unit is null) return NotFound();

        return View(new UnitFormViewModel
        {
            Id = unit.Id,
            FloorId = unit.FloorId,
            UnitNumber = unit.UnitNumber,
            UnitType = unit.UnitType,
            FinishingType = unit.FinishingType,
            Status = unit.Status,
            Price = unit.Price,
            Area = unit.Area,
            Bedrooms = unit.Bedrooms,
            Bathrooms = unit.Bathrooms,
            DeliveryDate = unit.DeliveryDate,
            Description = unit.Description,
            Floors = await FloorListAsync(ct)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UnitFormViewModel model, CancellationToken ct)
    {
        var unit = await _db.Units.FirstOrDefaultAsync(u => u.Id == model.Id, ct);
        if (unit is null) return NotFound();

        await ValidateUnitAsync(model, unit, ct);
        if (!ModelState.IsValid)
        {
            model.Floors = await FloorListAsync(ct);
            return View(model);
        }

        unit.FloorId = model.FloorId;
        unit.UnitNumber = model.UnitNumber.Trim();
        unit.UnitType = model.UnitType;
        unit.FinishingType = model.FinishingType;
        unit.Status = model.Status;
        unit.Price = model.Price;
        unit.Area = model.Area;
        unit.Bedrooms = model.Bedrooms;
        unit.Bathrooms = model.Bathrooms;
        unit.DeliveryDate = model.DeliveryDate;
        unit.Description = model.Description;

        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Unit updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var unit = await _db.Units.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (unit is null) return NotFound();

        unit.SoftDelete();
        await _db.SaveChangesAsync(ct);
        TempData["Success"] = Strings.Get("Unit deleted.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Unit rules the form itself cannot express: a unit has to cost something and cover some
    /// ground, and its number has to be unique inside its building. Checked here rather than with
    /// a database index, so a duplicate already in the data cannot block a deploy.
    /// </summary>
    private async Task ValidateUnitAsync(UnitFormViewModel model, Unit? existing, CancellationToken ct)
    {
        if (model.Price <= 0)
            ModelState.AddModelError(nameof(model.Price), Strings.Get("The price has to be greater than zero."));

        if (model.Area <= 0)
            ModelState.AddModelError(nameof(model.Area), Strings.Get("The area has to be greater than zero."));

        if (!await _db.Floors.AsNoTracking().AnyAsync(f => f.Id == model.FloorId, ct))
        {
            ModelState.AddModelError(nameof(model.FloorId), Strings.Get("Choose a floor"));
            return;
        }

        var number = (model.UnitNumber ?? string.Empty).Trim();
        if (number.Length == 0) return; // [Required] already reports an empty number.

        // A unit that keeps its own number on its own floor is not a duplicate of itself.
        if (existing is not null && existing.FloorId == model.FloorId &&
            string.Equals(existing.UnitNumber, number, StringComparison.OrdinalIgnoreCase))
            return;

        var buildingId = await _db.Floors.AsNoTracking()
            .Where(f => f.Id == model.FloorId)
            .Select(f => (int?)f.BuildingId)
            .FirstOrDefaultAsync(ct);
        if (buildingId is null) return; // Unknown floor: the model binding already reports it.

        // Unique per building, not per project: "Apartment A001" identifies a unit inside one
        // building, and separate buildings in the same project may each have their own A001.
        var taken = await _db.Units.AsNoTracking().AnyAsync(u =>
            u.Floor!.BuildingId == buildingId.Value &&
            u.UnitNumber == number &&
            (existing == null || u.Id != existing.Id), ct);

        if (taken)
            ModelState.AddModelError(nameof(model.UnitNumber),
                Strings.Get("This unit number is already used in this building."));
    }

    private async Task<List<SelectListItem>> FloorListAsync(CancellationToken ct) =>
        await _db.Floors.AsNoTracking()
            .Include(f => f.Building!).ThenInclude(b => b.Project)
            .OrderBy(f => f.Building!.Project!.Name).ThenBy(f => f.Building!.Name).ThenBy(f => f.Number)
            .Select(f => new SelectListItem(
                $"{f.Building!.Project!.Name} / {f.Building.Name} / {(f.Name ?? "Floor " + f.Number)}",
                f.Id.ToString()))
            .ToListAsync(ct);
}
