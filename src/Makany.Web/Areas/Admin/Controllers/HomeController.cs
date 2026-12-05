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
        ViewBag.Projects = await _db.Projects.CountAsync(ct);
        ViewBag.Buildings = await _db.Buildings.CountAsync(ct);
        ViewBag.Floors = await _db.Floors.CountAsync(ct);
        ViewBag.Units = await _db.Units.CountAsync(ct);
        ViewBag.Users = await _db.Users.CountAsync(ct);
        ViewBag.Leads = await _db.Leads.CountAsync(ct);
        ViewBag.Media = await _db.UnitMedia.CountAsync(m =>
            (m.UnitId == null || _db.Units.Any(u => u.Id == m.UnitId))
            && (m.ProjectId == null || _db.Projects.Any(p => p.Id == m.ProjectId)), ct);
        return View();
    }
}
