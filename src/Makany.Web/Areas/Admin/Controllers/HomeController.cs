using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Web.Services;

namespace Makany.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Policies.AdminOnly)]
public class HomeController : Controller
{
    private readonly MakanyDbContext _db;

    public HomeController(MakanyDbContext db) => _db = db;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        // Counted the way the admin lists count them: a row whose parent is hidden does not count (AD-02).
        ViewBag.Projects = await _db.Projects.CountAsync(ct);
        ViewBag.Buildings = await _db.Buildings.CountAsync(b => b.Project != null && !b.Project.IsDeleted, ct);
        ViewBag.Floors = await _db.Floors.CountAsync(f => f.Building != null && !f.Building.IsDeleted
            && f.Building.Project != null && !f.Building.Project.IsDeleted, ct);
        ViewBag.Units = await _db.Units.CountAsync(u => u.Floor != null && !u.Floor.IsDeleted
            && u.Floor.Building != null && !u.Floor.Building.IsDeleted
            && u.Floor.Building.Project != null && !u.Floor.Building.Project.IsDeleted, ct);
        ViewBag.Users = await _db.Users.CountAsync(ct);
        ViewBag.Leads = await _db.Leads.CountAsync(ct);
        ViewBag.Media = await _db.UnitMedia.CountAsync(m =>
            (m.UnitId == null || _db.Units.Any(u => u.Id == m.UnitId))
            && (m.ProjectId == null || _db.Projects.Any(p => p.Id == m.ProjectId)), ct);
        return View();
    }
}
