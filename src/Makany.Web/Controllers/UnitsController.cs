using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.Services;
using Makany.Web.ViewModels.Common;
using Makany.Web.ViewModels.Units;
using Makany.Web.Resources;

namespace Makany.Web.Controllers;

[Authorize]
public class UnitsController : Controller
{
    private readonly IUnitSearchService _search;
    private readonly ILeadService _leads;
    private readonly IPaymentCalculator _calculator;
    private readonly INotificationService _notifications;
    private readonly CompareList _compare;
    private readonly MakanyDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public UnitsController(IUnitSearchService search, ILeadService leads, IPaymentCalculator calculator,
        INotificationService notifications, CompareList compare, MakanyDbContext db,
        UserManager<ApplicationUser> users)
    {
        _search = search;
        _leads = leads;
        _calculator = calculator;
        _notifications = notifications;
        _compare = compare;
        _db = db;
        _users = users;
    }

    /// <summary>Advanced search with combined filters, sorting and paging (FR-16, FR-17, FR-18).</summary>
    public async Task<IActionResult> Index(UnitSearchViewModel vm, CancellationToken ct)
    {
        var query = new UnitSearchQuery
        {
            Search = vm.Search,
            Location = vm.Location,
            MinPrice = vm.MinPrice,
            MaxPrice = vm.MaxPrice,
            MinArea = vm.MinArea,
            MaxArea = vm.MaxArea,
            Bedrooms = vm.Bedrooms,
            UnitType = vm.UnitType,
            FinishingType = vm.FinishingType,
            DeliveryBefore = vm.DeliveryBefore,
            Status = vm.Status,
            Sort = vm.Sort,
            Page = vm.Page,
            PageSize = 9
        };

        var page = await _search.SearchAsync(query, ct);
        var favorites = await FavoriteIdsAsync();
        var compareIds = _compare.Get();

        vm.Results = new PagedList<UnitCardViewModel>(
            page.Select(u => u.ToCard(favorites, compareIds)).ToList(),
            page.TotalCount, page.Page, page.PageSize);
        vm.Locations = await _search.GetLocationsAsync(ct);
        vm.FavoriteUnitIds = favorites;
        vm.CompareIds = compareIds;
        vm.CanFavorite = User.IsInRole(Roles.Customer);

        return View(vm);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var unit = await _search.GetUnitAsync(id, ct);
        if (unit is null) return NotFound();

        var media = unit.Media.ToList();
        var favorites = await FavoriteIdsAsync();

        var vm = new UnitDetailsViewModel
        {
            Unit = unit,
            ProjectName = unit.Floor?.Building?.Project?.Name ?? string.Empty,
            Location = unit.Floor?.Building?.Project?.Location ?? string.Empty,
            BuildingName = unit.Floor?.Building?.Name ?? string.Empty,
            FloorName = unit.Floor?.Name ?? $"Floor {unit.Floor?.Number}",
            ProjectId = unit.Floor?.Building?.ProjectId ?? 0,
            Images = media.Where(m => m.MediaType == MediaType.Image).ToList(),
            FloorPlan = media.FirstOrDefault(m => m.MediaType == MediaType.FloorPlan),
            Videos = media.Where(m => m.MediaType == MediaType.Video).ToList(),
            CoverImageUrl = media.FirstOrDefault(m => m.IsCover)?.Url
                            ?? media.FirstOrDefault(m => m.MediaType == MediaType.Image)?.Url,
            IsFavorite = favorites.Contains(unit.Id),
            IsCompared = _compare.Contains(unit.Id),
            CanFavorite = User.IsInRole(Roles.Customer),
            CanBookVisit = User.IsInRole(Roles.Customer) && unit.Status == UnitStatus.Available,
            SimilarUnits = (await _search.GetSimilarAsync(unit, 3, ct)).Select(u => u.ToCard(favorites)).ToList()
        };

        return View(vm);
    }

    /// <summary>FR-20: payment calculator (informational only, BR-13).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Calculate(CalculatorInput input)
    {
        // Every rule is checked here too, so a value the browser lets through (0 years, a cleared
        // field) is refused with a visible message instead of producing a made-up result.
        var errors = new List<string>();
        if (input.Price <= 0 || input.Price > 1_000_000_000 || HasModelError(nameof(input.Price)))
            errors.Add(Strings.Get("Enter a unit price greater than 0."));
        if (input.DownPaymentPercent < 0 || input.DownPaymentPercent > 100 || HasModelError(nameof(input.DownPaymentPercent)))
            errors.Add(Strings.Get("The down payment must be between 0 and 100%."));
        if (input.Years < 1 || input.Years > 30 || HasModelError(nameof(input.Years)))
            errors.Add(Strings.Get("Choose a number of years between 1 and 30."));
        if (input.AnnualInterestRate < 0 || input.AnnualInterestRate > 100 || HasModelError(nameof(input.AnnualInterestRate)))
            errors.Add(Strings.Get("The annual interest rate must be between 0 and 100%."));

        if (errors.Count > 0)
            return BadRequest(new { error = string.Join(" ", errors) });

        return Json(_calculator.Calculate(input));
    }

    /// <summary>True when binding already recorded an error for this field (an empty value, for example).</summary>
    private bool HasModelError(string key) =>
        ModelState.TryGetValue(key, out var entry) && entry!.Errors.Count > 0;

    /// <summary>FR-22: side-by-side comparison of 2 to 4 units. Customer-only (role matrix).</summary>
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> Compare(CancellationToken ct)
    {
        var ids = _compare.Get();
        var units = await _db.Units
            .Include(u => u.Media)
            .Include(u => u.PaymentPlans)
            .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .Where(u => ids.Contains(u.Id))
            .ToListAsync(ct);

        units = units.OrderBy(u => ids.IndexOf(u.Id)).ToList();
        var favorites = await FavoriteIdsAsync();

        return View(new CompareViewModel
        {
            Units = units,
            Cards = units.Select(u => u.ToCard(favorites, ids)).ToList()
        });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Customer)]
    [ValidateAntiForgeryToken]
    public IActionResult AddToCompare(int id, string? returnUrl = null)
    {
        if (_compare.Add(id))
        {
            var count = _compare.Get().Count;
            TempData["Success"] = count < 2
                ? Strings.Format("Unit added to your compare list ({0} of 4). Add at least one more unit to compare.", count)
                : Strings.Format("Unit added to your compare list ({0} of 4). Open Compare from the menu to see them side by side.", count);
        }
        else
        {
            TempData["Error"] = Strings.Get("You can compare up to 4 units. Remove one first.");
        }

        return RedirectBack(returnUrl);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Customer)]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveFromCompare(int id, string? returnUrl = null)
    {
        _compare.Remove(id);
        return RedirectBack(returnUrl);
    }

    /// <summary>FR-25 / BR-10: showing interest creates or updates the customer's lead.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Customer)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Interest(int id, string? returnUrl = null, CancellationToken ct = default)
    {
        var user = await _users.GetUserAsync(User);
        var unit = await _db.Units.Include(u => u.Floor!).ThenInclude(f => f.Building!)
            .FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null || unit is null) return NotFound();

        var lead = await _leads.EnsureLeadForCustomerAsync(user, LeadSource.Website, unit.Id,
            $"Showed interest in unit {unit.UnitNumber}.", ct);

        if (!string.IsNullOrEmpty(lead.AssignedAgentId))
            await _notifications.NotifyUserAsync(lead.AssignedAgentId, "Customer interest",
                $"{user.FullName} is interested in unit {unit.UnitNumber}.", $"/Leads/Details/{lead.Id}");
        else
            await _notifications.NotifyRoleAsync(Roles.Sales, "Customer interest",
                $"{user.FullName} is interested in unit {unit.UnitNumber}.", "/Leads");

        TempData["Success"] = Strings.Get("Thanks! A sales agent will contact you about this unit.");
        return RedirectBack(returnUrl);
    }

    /// <summary>FR-14: Manager and Admin change the unit status.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.Management)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, UnitStatus status, CancellationToken ct)
    {
        var unit = await _db.Units.Include(u => u.Floor!).ThenInclude(f => f.Building!)
            .FirstOrDefaultAsync(u => u.Id == id, ct);
        if (unit is null) return NotFound();

        if (unit.Status == status)
        {
            TempData["Info"] = Strings.Format("The unit is already {0}.", status.Label());
            return RedirectToAction(nameof(Details), new { id });
        }

        unit.Status = status;
        await _db.SaveChangesAsync(ct);

        await _notifications.NotifyRoleAsync(Roles.Sales, "Unit status changed",
            $"Unit {unit.UnitNumber} in {unit.Floor?.Building?.Project?.Name} is now {status}.",
            $"/Units/Details/{unit.Id}");

        TempData["Success"] = Strings.Format("Unit status set to {0}.", status.Label());
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<HashSet<int>> FavoriteIdsAsync()
    {
        if (!User.IsInRole(Roles.Customer)) return new HashSet<int>();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return new HashSet<int>();

        var ids = await _db.Favorites.AsNoTracking()
            .Where(f => f.CustomerId == userId)
            .Select(f => f.UnitId)
            .ToListAsync();
        return ids.ToHashSet();
    }

    private IActionResult RedirectBack(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }
}
