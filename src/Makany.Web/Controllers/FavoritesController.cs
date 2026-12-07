using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Web.Services;
using Makany.Web.ViewModels.Units;
using Makany.Web.Resources;

namespace Makany.Web.Controllers;

/// <summary>Favorites are a customer-only feature (FR-21, role matrix).</summary>
[Authorize(Policy = Policies.CustomerOnly)]
public class FavoritesController : Controller
{
    private readonly MakanyDbContext _db;
    private readonly CompareList _compare;
    private readonly UserManager<ApplicationUser> _users;

    public FavoritesController(MakanyDbContext db, CompareList compare, UserManager<ApplicationUser> users)
    {
        _db = db;
        _compare = compare;
        _users = users;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = _users.GetUserId(User);
        var favorites = await _db.Favorites.AsNoTracking()
            .Where(f => f.CustomerId == userId)
            .Include(f => f.Unit!).ThenInclude(u => u.Media)
            .Include(f => f.Unit!).ThenInclude(u => u.Floor!).ThenInclude(fl => fl.Building!).ThenInclude(b => b.Project)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(ct);

        var ids = favorites.Select(f => f.UnitId).ToHashSet();
        return View(new FavoritesViewModel
        {
            Cards = favorites.Where(f => f.Unit is not null)
                             .Select(f => f.Unit!.ToCard(ids, _compare.Get())).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int unitId, string? returnUrl = null, CancellationToken ct = default)
    {
        var userId = _users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        var existing = await _db.Favorites.FirstOrDefaultAsync(f => f.CustomerId == userId && f.UnitId == unitId, ct);
        if (existing is null)
        {
            if (!await _db.Units.AnyAsync(u => u.Id == unitId, ct)) return NotFound();
            _db.Favorites.Add(new Favorite { CustomerId = userId, UnitId = unitId });
            TempData["Success"] = Strings.Get("Unit saved to your favorites.");
        }
        else
        {
            _db.Favorites.Remove(existing);
            TempData["Success"] = Strings.Get("Unit removed from your favorites.");
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The unique (CustomerId, UnitId) index rejected a second copy of the same favorite.
            _db.ChangeTracker.Clear();
            TempData["Success"] = Strings.Get("This unit is already in your favorites.");
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }
}
