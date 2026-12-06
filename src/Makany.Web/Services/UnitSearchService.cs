using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.ViewModels.Common;

namespace Makany.Web.Services;

public class UnitSearchQuery
{
    public string? Search { get; set; }
    public string? Location { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinArea { get; set; }
    public decimal? MaxArea { get; set; }
    public int? Bedrooms { get; set; }
    public UnitType? UnitType { get; set; }
    public FinishingType? FinishingType { get; set; }
    public DateOnly? DeliveryBefore { get; set; }
    public UnitStatus? Status { get; set; } = UnitStatus.Available;
    public string Sort { get; set; } = "newest";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}

public interface IUnitSearchService
{
    Task<PagedList<Unit>> SearchAsync(UnitSearchQuery query, CancellationToken ct = default);
    Task<Unit?> GetUnitAsync(int id, CancellationToken ct = default);
    Task<List<string>> GetLocationsAsync(CancellationToken ct = default);
    Task<List<Unit>> GetSimilarAsync(Unit unit, int take = 3, CancellationToken ct = default);
}

public class UnitSearchService : IUnitSearchService
{
    private readonly MakanyDbContext _db;

    public UnitSearchService(MakanyDbContext db) => _db = db;

    public async Task<PagedList<Unit>> SearchAsync(UnitSearchQuery query, CancellationToken ct = default)
    {
        var units = _db.Units
            .AsNoTracking()
            .Include(u => u.Media)
            .Include(u => u.PaymentPlans)
            .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .AsQueryable();

        // FR-18: only Available units are listed by default (the query defaults to Available).
        if (query.Status.HasValue)
            units = units.Where(u => u.Status == query.Status.Value);

        // Free text over the unit number, building, project and location.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            units = units.Where(u => u.UnitNumber.Contains(term)
                || u.Floor!.Building!.Name.Contains(term)
                || u.Floor.Building.Project!.Name.Contains(term)
                || u.Floor.Building.Project.Location.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Location))
            units = units.Where(u => u.Floor!.Building!.Project!.Location == query.Location);

        if (query.MinPrice.HasValue) units = units.Where(u => u.Price >= query.MinPrice.Value);
        if (query.MaxPrice.HasValue) units = units.Where(u => u.Price <= query.MaxPrice.Value);
        if (query.MinArea.HasValue) units = units.Where(u => u.Area >= query.MinArea.Value);
        if (query.MaxArea.HasValue) units = units.Where(u => u.Area <= query.MaxArea.Value);
        if (query.Bedrooms.HasValue) units = units.Where(u => u.Bedrooms == query.Bedrooms.Value);
        if (query.UnitType.HasValue) units = units.Where(u => u.UnitType == query.UnitType.Value);
        if (query.FinishingType.HasValue) units = units.Where(u => u.FinishingType == query.FinishingType.Value);
        if (query.DeliveryBefore.HasValue) units = units.Where(u => u.DeliveryDate != null && u.DeliveryDate <= query.DeliveryBefore.Value);

        units = query.Sort switch
        {
            "price_asc" => units.OrderBy(u => (double)u.Price),
            "price_desc" => units.OrderByDescending(u => (double)u.Price),
            "area_asc" => units.OrderBy(u => u.Area),
            "area_desc" => units.OrderByDescending(u => u.Area),
            "delivery" => units.OrderBy(u => u.DeliveryDate),
            _ => units.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id)
        };

        return await PagedList<Unit>.CreateAsync(units, query.Page, query.PageSize, ct);
    }

    public Task<Unit?> GetUnitAsync(int id, CancellationToken ct = default) =>
        _db.Units
            .Include(u => u.Media.OrderBy(m => m.SortOrder))
            .Include(u => u.PaymentPlans)
            .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<List<string>> GetLocationsAsync(CancellationToken ct = default) =>
        await _db.Projects.AsNoTracking().Select(p => p.Location).Distinct().OrderBy(l => l).ToListAsync(ct);

    public async Task<List<Unit>> GetSimilarAsync(Unit unit, int take = 3, CancellationToken ct = default)
    {
        var location = unit.Floor?.Building?.Project?.Location;
        return await _db.Units
            .AsNoTracking()
            .Include(u => u.Media)
            .Include(u => u.Floor!).ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .Where(u => u.Id != unit.Id && u.Status == UnitStatus.Available)
            .Where(u => location == null || u.Floor!.Building!.Project!.Location == location)
            .OrderBy(u => Math.Abs((double)(u.Price - unit.Price)))
            .Take(take)
            .ToListAsync(ct);
    }
}
