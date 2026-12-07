using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Enums;
using Makany.Web.Models;
using Makany.Web.Services;

namespace Makany.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly MakanyDbContext _db;
    private readonly CompareList _compare;

    public HomeController(MakanyDbContext db, CompareList compare)
    {
        _db = db;
        _compare = compare;
    }

    /// <summary>FR-05: after login every role lands on its own home page.</summary>
    public async Task<IActionResult> Index(CancellationToken ct = default)
    {
        // C-02: a real customer home page with shortcuts and the counts the customer already has.
        // IsCustomer() is the same test the CustomerOnly policy uses, so the redirect cannot send
        // an account to a page its own policy then refuses.
        if (User.IsCustomer())
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var today = DateOnly.FromDateTime(DateTime.Now);

            var pendingRatings = await _db.Leads.AsNoTracking()
                .CountAsync(l => l.CustomerId == userId &&
                                 (l.Status == LeadStatus.Won || l.Status == LeadStatus.Lost) &&
                                 !_db.AgentRatings.Any(r => r.LeadId == l.Id && r.CustomerId == userId), ct);

            return View("CustomerHome", new CustomerHomeViewModel
            {
                FullName = await _db.Users.AsNoTracking()
                    .Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(ct) ?? string.Empty,
                FavoritesCount = await _db.Favorites.AsNoTracking().CountAsync(f => f.CustomerId == userId, ct),
                CompareCount = _compare.Get().Count,
                UpcomingVisits = await _db.SiteVisits.AsNoTracking().CountAsync(v => v.CustomerId == userId &&
                    v.VisitDate >= today && (v.Status == VisitStatus.Pending || v.Status == VisitStatus.Confirmed), ct),
                PendingRatings = pendingRatings
            });
        }

        if (User.IsInRole(Roles.Sales)) return RedirectToAction("Sales", "Dashboard");
        if (User.IsInRole(Roles.Manager)) return RedirectToAction("Manager", "Dashboard");
        if (User.IsInRole(Roles.Admin)) return RedirectToAction("Index", "Projects", new { area = "Admin" });
        return RedirectToAction("Index", "Units");
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [AllowAnonymous]
    public IActionResult StatusCode(int code)
    {
        ViewData["StatusCode"] = code;
        return View();
    }
}
