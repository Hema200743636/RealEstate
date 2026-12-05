using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.ViewModels.Common;
using Makany.Web.ViewModels.Visits;

namespace Makany.Web.Services;

public interface IVisitService
{
    Task<ServiceResult<SiteVisit>> BookAsync(string customerId, VisitBookingViewModel model, CancellationToken ct = default);
    Task<ServiceResult> CancelAsync(int visitId, string customerId, string? reason, CancellationToken ct = default);
    Task<ServiceResult> UpdateStatusAsync(int visitId, VisitStatus status, string? reason, string? actorId, string actorName, CancellationToken ct = default);
    Task<List<SiteVisit>> ForCustomerAsync(string customerId, CancellationToken ct = default);
    Task<List<SiteVisit>> QueryAsync(VisitStatus? status, DateOnly? from, DateOnly? to, string? agentScopeId, CancellationToken ct = default);
    Task<SiteVisit?> GetAsync(int id, CancellationToken ct = default);
    Task<bool> CanManageAsync(int visitId, string userId, bool privileged, CancellationToken ct = default);
    Task<Dictionary<VisitStatus, int>> StatusCountsAsync(CancellationToken ct = default);
}

public class VisitService : IVisitService
{
    private readonly MakanyDbContext _db;
    private readonly ILeadService _leads;
    private readonly INotificationService _notifications;

    public VisitService(MakanyDbContext db, ILeadService leads, INotificationService notifications)
    {
        _db = db;
        _leads = leads;
        _notifications = notifications;
    }

    public async Task<ServiceResult<SiteVisit>> BookAsync(string customerId, VisitBookingViewModel model, CancellationToken ct = default)
    {
        var customer = await _db.Users.FirstOrDefaultAsync(u => u.Id == customerId, ct);
        if (customer is null) return ServiceResult<SiteVisit>.Fail("Customer account not found.");

        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == model.ProjectId, ct);
        if (project is null) return ServiceResult<SiteVisit>.Fail("Choose a project.");

        // BR-09 / FR-33: a visit cannot be booked in the past.
        var now = DateTime.Now;
        var requested = model.VisitDate.ToDateTime(model.VisitTime);
        if (requested < now) return ServiceResult<SiteVisit>.Fail("Choose a date and time in the future.");

        Unit? unit = null;
        if (model.UnitId.HasValue)
        {
            unit = await _db.Units.Include(u => u.Floor!).ThenInclude(f => f.Building!)
                .FirstOrDefaultAsync(u => u.Id == model.UnitId.Value, ct);
            if (unit is null) return ServiceResult<SiteVisit>.Fail("The selected unit was not found.");
            if (unit.Floor!.Building!.ProjectId != project.Id)
                return ServiceResult<SiteVisit>.Fail("The selected unit belongs to another project.");
            // BR-07: a Reserved or Sold unit cannot be booked again.
            if (unit.Status != UnitStatus.Available)
                return ServiceResult<SiteVisit>.Fail("This unit is not available any more.");
        }

        var lead = await _leads.EnsureLeadForCustomerAsync(customer, LeadSource.Website, unit?.Id,
            $"Site visit requested for {project.Name}.", ct);

        // BR-10 / FR-25: the visit is attached to the customer's lead; a new lead moves to Visit Scheduled.
        if (lead.Status is LeadStatus.New or LeadStatus.Contacted)
        {
            var previous = lead.Status;
            lead.Status = LeadStatus.VisitScheduled;
            lead.StatusChangedAt = DateTime.UtcNow;
            _db.LeadActivities.Add(new LeadActivity
            {
                LeadId = lead.Id,
                Type = LeadActivityType.StatusChanged,
                Title = "Status changed to Visit Scheduled",
                Description = "Automatic change when a site visit was booked.",
                OldStatus = previous,
                NewStatus = LeadStatus.VisitScheduled,
                CreatedAt = DateTime.UtcNow,
                CreatedById = customer.Id,
                CreatedByName = "System"
            });
        }

        var visit = new SiteVisit
        {
            LeadId = lead.Id,
            CustomerId = customer.Id,
            ProjectId = project.Id,
            UnitId = unit?.Id,
            VisitDate = model.VisitDate,
            VisitTime = model.VisitTime,
            Status = VisitStatus.Pending,
            Notes = model.Notes,
            AssignedAgentId = lead.AssignedAgentId,
            CreatedById = customer.Id
        };
        _db.SiteVisits.Add(visit);

        _db.LeadActivities.Add(new LeadActivity
        {
            LeadId = lead.Id,
            Type = LeadActivityType.Visit,
            Title = $"Visit booked for {model.VisitDate:dd MMM yyyy} at {model.VisitTime:HH:mm}",
            Description = $"{project.Name}{(unit is null ? "" : $" - unit {unit.UnitNumber}")}",
            CreatedAt = DateTime.UtcNow,
            CreatedById = customer.Id,
            CreatedByName = customer.FullName
        });

        await _db.SaveChangesAsync(ct);

        var when = $"{model.VisitDate:dd MMM yyyy} at {model.VisitTime:HH:mm}";
        if (!string.IsNullOrEmpty(lead.AssignedAgentId))
            await _notifications.NotifyUserAsync(lead.AssignedAgentId, "New visit booked",
                $"{customer.FullName} booked a visit at {project.Name} on {when}.", "/Visits/Manage");
        else
            await _notifications.NotifyRoleAsync(Roles.Sales, "New visit booked",
                $"{customer.FullName} booked a visit at {project.Name} on {when}.", "/Visits/Manage");

        await _notifications.NotifyRoleAsync(Roles.Manager, "New visit booked",
            $"{customer.FullName} booked a visit at {project.Name} on {when}.", "/Visits/Manage");

        return ServiceResult<SiteVisit>.Ok(visit);
    }

    public async Task<ServiceResult> CancelAsync(int visitId, string customerId, string? reason, CancellationToken ct = default)
    {
        var visit = await _db.SiteVisits.Include(v => v.Project).FirstOrDefaultAsync(v => v.Id == visitId, ct);
        if (visit is null || visit.CustomerId != customerId) return ServiceResult.Fail("Visit not found.");
        if (visit.Status is VisitStatus.Cancelled or VisitStatus.Completed)
            return ServiceResult.Fail("This visit can no longer be cancelled.");
        if (visit.VisitDate < DateOnly.FromDateTime(DateTime.Now))
            return ServiceResult.Fail("A visit in the past cannot be cancelled.");

        visit.Status = VisitStatus.Cancelled;
        visit.CancelledAt = DateTime.UtcNow;
        visit.CancelReason = reason;
        await _db.SaveChangesAsync(ct);

        if (visit.LeadId.HasValue)
        {
            _db.LeadActivities.Add(new LeadActivity
            {
                LeadId = visit.LeadId.Value,
                Type = LeadActivityType.Visit,
                Title = "Visit cancelled by the customer",
                Description = reason,
                CreatedAt = DateTime.UtcNow,
                CreatedById = customerId
            });
            await _db.SaveChangesAsync(ct);
        }

        if (!string.IsNullOrEmpty(visit.AssignedAgentId))
            await _notifications.NotifyUserAsync(visit.AssignedAgentId, "Visit cancelled",
                $"A visit at {visit.Project?.Name} on {visit.VisitDate:dd MMM yyyy} was cancelled.", "/Visits/Manage");

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateStatusAsync(int visitId, VisitStatus status, string? reason,
        string? actorId, string actorName, CancellationToken ct = default)
    {
        var visit = await _db.SiteVisits.Include(v => v.Project).FirstOrDefaultAsync(v => v.Id == visitId, ct);
        if (visit is null) return ServiceResult.Fail("Visit not found.");
        if (visit.Status == status) return ServiceResult.Fail("The visit already has this status.");

        visit.Status = status;
        if (status == VisitStatus.Cancelled)
        {
            visit.CancelledAt = DateTime.UtcNow;
            visit.CancelReason = reason;
        }
        await _db.SaveChangesAsync(ct);

        if (visit.LeadId.HasValue)
        {
            _db.LeadActivities.Add(new LeadActivity
            {
                LeadId = visit.LeadId.Value,
                Type = LeadActivityType.Visit,
                Title = $"Visit marked {status}",
                Description = reason,
                CreatedAt = DateTime.UtcNow,
                CreatedById = actorId,
                CreatedByName = actorName
            });
            await _db.SaveChangesAsync(ct);
        }

        await _notifications.NotifyUserAsync(visit.CustomerId, $"Visit {status}",
            $"Your visit at {visit.Project?.Name} on {visit.VisitDate:dd MMM yyyy} is now {status}.", "/Visits");

        return ServiceResult.Ok();
    }

    public Task<List<SiteVisit>> ForCustomerAsync(string customerId, CancellationToken ct = default) =>
        _db.SiteVisits.AsNoTracking()
            .Include(v => v.Project)
            .Include(v => v.Unit)
            .Include(v => v.AssignedAgent)
            .Include(v => v.Lead!).ThenInclude(l => l.AssignedAgent)
            .Where(v => v.CustomerId == customerId)
            .OrderByDescending(v => v.VisitDate).ThenByDescending(v => v.VisitTime)
            .ToListAsync(ct);

    public async Task<List<SiteVisit>> QueryAsync(VisitStatus? status, DateOnly? from, DateOnly? to, string? agentScopeId, CancellationToken ct = default)
    {
        var query = _db.SiteVisits.AsNoTracking()
            .Include(v => v.Project)
            .Include(v => v.Unit)
            .Include(v => v.Customer)
            .Include(v => v.AssignedAgent)
            .Include(v => v.Lead!).ThenInclude(l => l.AssignedAgent)
            .AsQueryable();

        // The agent who owns the visit is the agent on its lead: assignment and reassignment
        // happen on the lead, so the visit list follows the lead rather than a copy.
        if (!string.IsNullOrEmpty(agentScopeId))
            query = query.Where(v => v.Lead != null && v.Lead.AssignedAgentId == agentScopeId);
        if (status.HasValue) query = query.Where(v => v.Status == status.Value);
        if (from.HasValue) query = query.Where(v => v.VisitDate >= from.Value);
        if (to.HasValue) query = query.Where(v => v.VisitDate <= to.Value);

        return await query.OrderBy(v => v.VisitDate).ThenBy(v => v.VisitTime).ToListAsync(ct);
    }

    public Task<SiteVisit?> GetAsync(int id, CancellationToken ct = default) =>
        _db.SiteVisits.Include(v => v.Project).Include(v => v.Unit).Include(v => v.Customer)
            .Include(v => v.AssignedAgent).Include(v => v.Lead!).ThenInclude(l => l.AssignedAgent)
            .FirstOrDefaultAsync(v => v.Id == id, ct);

    public async Task<bool> CanManageAsync(int visitId, string userId, bool privileged, CancellationToken ct = default)
    {
        if (privileged) return true;
        return await _db.SiteVisits.AnyAsync(v => v.Id == visitId
            && ((v.Lead != null && v.Lead.AssignedAgentId == userId) || v.AssignedAgentId == userId), ct);
    }

    public async Task<Dictionary<VisitStatus, int>> StatusCountsAsync(CancellationToken ct = default)
    {
        var grouped = await _db.SiteVisits.AsNoTracking().GroupBy(v => v.Status)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        return grouped.ToDictionary(g => g.Key, g => g.Count);
    }
}
