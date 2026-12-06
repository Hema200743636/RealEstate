using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Common;
using Makany.Domain.Entities;
using Makany.Domain.Enums;
using Makany.Web.ViewModels.Dashboard;
using Makany.Web.Resources;

namespace Makany.Web.Services;

public interface IDashboardService
{
    Task<DashboardFilter> BuildFilterAsync(DateOnly? from, DateOnly? to, int? projectId, CancellationToken ct = default);
    Task<SalesDashboardViewModel> SalesAsync(string agentId, DashboardFilter filter, CancellationToken ct = default);
    Task<ManagerDashboardViewModel> ManagerAsync(DashboardFilter filter, CancellationToken ct = default);
    Task<AnalyticsViewModel> AnalyticsAsync(DashboardFilter filter, CancellationToken ct = default);
    Task<LostAnalysisViewModel> LostAnalysisAsync(DashboardFilter filter, CancellationToken ct = default);
}

public class DashboardService : IDashboardService
{
    private readonly MakanyDbContext _db;
    private readonly IRatingService _ratings;

    public DashboardService(MakanyDbContext db, IRatingService ratings)
    {
        _db = db;
        _ratings = ratings;
    }

    public async Task<DashboardFilter> BuildFilterAsync(DateOnly? from, DateOnly? to, int? projectId, CancellationToken ct = default)
    {
        var projects = await _db.Projects.AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new SelectListItem(p.Name, p.Id.ToString()))
            .ToListAsync(ct);

        return new DashboardFilter { From = from, To = to, ProjectId = projectId, Projects = projects };
    }

    private IQueryable<Lead> FilteredLeads(DashboardFilter filter)
    {
        var query = _db.Leads.AsNoTracking().AsQueryable();

        if (filter.From.HasValue)
        {
            var from = filter.From.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(l => l.CreatedAt >= from);
        }
        if (filter.To.HasValue)
        {
            var to = filter.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(l => l.CreatedAt < to);
        }
        if (filter.ProjectId.HasValue)
            query = query.Where(l => l.Interests.Any(i => i.Unit!.Floor!.Building!.ProjectId == filter.ProjectId.Value));

        return query;
    }

    private IQueryable<SiteVisit> FilteredVisits(DashboardFilter filter)
    {
        var query = _db.SiteVisits.AsNoTracking().AsQueryable();
        if (filter.From.HasValue) query = query.Where(v => v.VisitDate >= filter.From.Value);
        if (filter.To.HasValue) query = query.Where(v => v.VisitDate <= filter.To.Value);
        if (filter.ProjectId.HasValue) query = query.Where(v => v.ProjectId == filter.ProjectId.Value);
        return query;
    }

    private static List<StatusBar> BuildStatusBreakdown(IEnumerable<Lead> leads)
    {
        var list = leads.ToList();
        var total = list.Count;
        return Enum.GetValues<LeadStatus>()
            .Select(status => new StatusBar
            {
                Status = status,
                Count = list.Count(l => l.Status == status),
                Percent = total == 0 ? 0 : Math.Round(list.Count(l => l.Status == status) * 100.0 / total, 1)
            })
            .ToList();
    }

    public async Task<SalesDashboardViewModel> SalesAsync(string agentId, DashboardFilter filter, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var myLeads = await FilteredLeads(filter)
            .Include(l => l.Interests).ThenInclude(i => i.Unit!).ThenInclude(u => u.Floor!)
                .ThenInclude(f => f.Building!).ThenInclude(b => b.Project)
            .Where(l => l.AssignedAgentId == agentId)
            .OrderByDescending(l => l.StatusChangedAt ?? l.CreatedAt)
            .ToListAsync(ct);

        var myLeadIds = myLeads.Select(l => l.Id).ToList();

        var followUps = await _db.FollowUps.AsNoTracking()
            .Include(f => f.Lead)
            .Where(f => myLeadIds.Contains(f.LeadId) && f.NextFollowUpDate != null)
            .ToListAsync(ct);

        var visits = await _db.SiteVisits.AsNoTracking()
            .Include(v => v.Project).Include(v => v.Customer).Include(v => v.Unit)
            .Where(v => v.AssignedAgentId == agentId && v.VisitDate >= today &&
                        (v.Status == VisitStatus.Pending || v.Status == VisitStatus.Confirmed))
            .OrderBy(v => v.VisitDate).ThenBy(v => v.VisitTime)
            .ToListAsync(ct);

        var activity = await _db.LeadActivities.AsNoTracking()
            .Where(a => myLeadIds.Contains(a.LeadId))
            .OrderByDescending(a => a.CreatedAt)
            .Take(10)
            .ToListAsync(ct);

        var ratingAverage = await _ratings.AverageForAgentAsync(agentId, ct);
        var ratingCount = await _db.AgentRatings.CountAsync(r => r.AgentId == agentId, ct);

        var openLeads = myLeads.Count(l => l.Status is not (LeadStatus.Won or LeadStatus.Lost));
        var won = myLeads.Count(l => l.Status == LeadStatus.Won);
        var lost = myLeads.Count(l => l.Status == LeadStatus.Lost);

        return new SalesDashboardViewModel
        {
            Filter = filter,
            MyLeads = myLeads.Take(8).ToList(),
            TodayFollowUps = followUps.Where(f => f.NextFollowUpDate == today).OrderBy(f => f.NextFollowUpDate).ToList(),
            OverdueFollowUps = followUps.Where(f => f.NextFollowUpDate < today).OrderBy(f => f.NextFollowUpDate).ToList(),
            UpcomingVisits = visits.Take(6).ToList(),
            RecentActivity = activity,
            StatusBreakdown = BuildStatusBreakdown(myLeads),
            AverageRating = ratingAverage,
            RatingCount = ratingCount,
            Kpis = new List<KpiCard>
            {
                new() { Label = Strings.Get("Open leads"), Value = openLeads.ToString(), Hint = Strings.Get("New, contacted, visit, negotiation"), Url = "/Leads", Tone = "primary" },
                new() { Label = Strings.Get("Won"), Value = won.ToString(), Hint = Strings.Get("Closed deals in range"), Tone = "success" },
                new() { Label = Strings.Get("Lost"), Value = lost.ToString(), Hint = Strings.Get("Lost leads in range"), Tone = "danger" },
                new() { Label = Strings.Get("Upcoming visits"), Value = visits.Count.ToString(), Hint = Strings.Get("From today, any date (not filtered by the range)"), Url = "/Visits/Manage", Tone = "info" },
                new() { Label = Strings.Get("Follow-ups today"), Value = followUps.Count(f => f.NextFollowUpDate == today).ToString(),
                        Hint = Strings.Format("{0} overdue", followUps.Count(f => f.NextFollowUpDate < today)), Url = "/Leads/MyFollowUps", Tone = "warning" },
                new() { Label = Strings.Get("Customer rating"), Value = ratingAverage?.ToString("0.0") ?? "-",
                        Hint = ratingCount == 0 ? Strings.Get("No ratings yet") : Strings.Format("{0} rating(s), all time", ratingCount), Tone = "dark" }
            }
        };
    }

    public async Task<ManagerDashboardViewModel> ManagerAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var leads = await FilteredLeads(filter)
            .Include(l => l.Interests).ThenInclude(i => i.Unit!)
            .Include(l => l.AssignedAgent)
            .ToListAsync(ct);

        var visits = await FilteredVisits(filter).ToListAsync(ct);
        var won = leads.Count(l => l.Status == LeadStatus.Won);
        var lost = leads.Count(l => l.Status == LeadStatus.Lost);

        var salesUsers = await _db.Users.AsNoTracking()
            .Where(u => u.IsActive && _db.UserRoles.Any(ur => ur.UserId == u.Id &&
                _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Sales)))
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

        var ratings = await _ratings.AveragesByAgentAsync(ct);

        var agentRows = salesUsers.Select(agent =>
        {
            var agentLeads = leads.Where(l => l.AssignedAgentId == agent.Id).ToList();
            ratings.TryGetValue(agent.Id, out var rating);
            return new AgentPerformanceRow
            {
                AgentId = agent.Id,
                AgentName = agent.FullName,
                Leads = agentLeads.Count,
                Visits = visits.Count(v => v.AssignedAgentId == agent.Id),
                Won = agentLeads.Count(l => l.Status == LeadStatus.Won),
                Lost = agentLeads.Count(l => l.Status == LeadStatus.Lost),
                AverageRating = rating.Count == 0 ? null : rating.Average,
                RatingCount = rating.Count
            };
        }).OrderByDescending(r => r.Won).ThenByDescending(r => r.Leads).ToList();

        var unassigned = leads.Count(l => l.AssignedAgentId == null);
        if (unassigned > 0)
        {
            agentRows.Add(new AgentPerformanceRow { AgentName = Strings.Get("Unassigned"), Leads = unassigned });
        }

        var projectRows = new List<ProjectPerformanceRow>();
        foreach (var project in await _db.Projects.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct))
        {
            var projectLeadIds = leads.Where(l => l.Interests.Any(i => i.Unit?.Floor?.Building?.ProjectId == project.Id))
                                      .Select(l => l.Id).ToHashSet();
            var units = await _db.Units.AsNoTracking()
                .Where(u => u.Floor!.Building!.ProjectId == project.Id)
                .ToListAsync(ct);

            projectRows.Add(new ProjectPerformanceRow
            {
                ProjectId = project.Id,
                ProjectName = project.Name,
                Leads = projectLeadIds.Count,
                Visits = visits.Count(v => v.ProjectId == project.Id),
                ReservedUnits = units.Count(u => u.Status == UnitStatus.Reserved),
                SoldUnits = units.Count(u => u.Status == UnitStatus.Sold),
                SalesValue = units.Where(u => u.Status == UnitStatus.Sold).Sum(u => u.Price)
            });
        }

        var upcomingVisits = await _db.SiteVisits.AsNoTracking()
            .Include(v => v.Project).Include(v => v.Customer).Include(v => v.AssignedAgent)
            .Where(v => v.VisitDate >= today && (v.Status == VisitStatus.Pending || v.Status == VisitStatus.Confirmed))
            .Where(v => !filter.ProjectId.HasValue || v.ProjectId == filter.ProjectId.Value)
            .OrderBy(v => v.VisitDate).ThenBy(v => v.VisitTime)
            .Take(8)
            .ToListAsync(ct);

        var overallRating = await _ratings.OverallAverageAsync(ct);
        var ratingCount = await _db.AgentRatings.CountAsync(ct);
        var reservedUnits = projectRows.Sum(p => p.ReservedUnits);
        var soldUnits = projectRows.Sum(p => p.SoldUnits);

        return new ManagerDashboardViewModel
        {
            Filter = filter,
            AgentPerformance = agentRows,
            ProjectPerformance = projectRows.OrderByDescending(p => p.Leads).ToList(),
            StatusBreakdown = BuildStatusBreakdown(leads),
            UpcomingVisits = upcomingVisits,
            AverageRating = overallRating,
            RatingCount = ratingCount,
            Kpis = new List<KpiCard>
            {
                new() { Label = Strings.Get("Total leads"), Value = leads.Count.ToString(), Hint = Strings.Format("{0} new", leads.Count(l => l.Status == LeadStatus.New)), Url = "/Leads", Tone = "primary" },
                new() { Label = Strings.Get("Site visits"), Value = visits.Count.ToString(), Hint = Strings.Get("In the selected range"), Url = "/Visits/Manage", Tone = "info" },
                new() { Label = Strings.Get("Won / lost"), Value = $"{won} / {lost}", Hint = Strings.Format("Conversion {0}%", leads.Count == 0 ? "0" : Math.Round(won * 100.0 / leads.Count, 1).ToString("0.0")), Tone = "success" },
                new() { Label = Strings.Get("Reserved units"), Value = reservedUnits.ToString(), Hint = Strings.Format("{0} sold, current status", soldUnits), Tone = "warning" },
                new() { Label = Strings.Get("Avg agent rating"), Value = overallRating?.ToString("0.0") ?? "-",
                        Hint = ratingCount == 0 ? Strings.Get("No ratings yet") : Strings.Format("{0} rating(s), all time", ratingCount), Url = "/Ratings/Overview", Tone = "dark" }
            }
        };
    }

    public async Task<AnalyticsViewModel> AnalyticsAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var leads = await FilteredLeads(filter).Include(l => l.Interests).ThenInclude(i => i.Unit!).ToListAsync(ct);
        var visits = await FilteredVisits(filter).ToListAsync(ct);

        var end = filter.To?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Now;
        var start = filter.From?.ToDateTime(TimeOnly.MinValue) ?? new DateTime(end.Year, end.Month, 1).AddMonths(-5);

        var months = new List<MonthlyPoint>();
        for (var cursor = new DateTime(start.Year, start.Month, 1); cursor <= end; cursor = cursor.AddMonths(1))
        {
            var next = cursor.AddMonths(1);
            var monthLeads = leads.Where(l => l.CreatedAt >= cursor && l.CreatedAt < next).ToList();
            var monthVisits = visits.Where(v => v.VisitDate >= DateOnly.FromDateTime(cursor) && v.VisitDate < DateOnly.FromDateTime(next)).ToList();
            var monthWon = monthLeads.Count(l => l.Status == LeadStatus.Won);
            months.Add(new MonthlyPoint
            {
                Label = cursor.ToString("MMM yyyy"),
                Leads = monthLeads.Count,
                Visits = monthVisits.Count,
                Won = monthWon,
                ConversionRate = monthLeads.Count == 0 ? 0 : Math.Round(monthWon * 100.0 / monthLeads.Count, 1)
            });
        }

        var manager = await ManagerAsync(filter, ct);
        var totalWon = leads.Count(l => l.Status == LeadStatus.Won);
        var totalLost = leads.Count(l => l.Status == LeadStatus.Lost);

        return new AnalyticsViewModel
        {
            Filter = filter,
            Monthly = months,
            ByAgent = manager.AgentPerformance,
            ByProject = manager.ProjectPerformance,
            Kpis = new List<KpiCard>
            {
                new() { Label = Strings.Get("Leads"), Value = leads.Count.ToString(), Tone = "primary" },
                new() { Label = Strings.Get("Visits"), Value = visits.Count.ToString(), Tone = "info" },
                new() { Label = Strings.Get("Won"), Value = totalWon.ToString(), Tone = "success" },
                new() { Label = Strings.Get("Conversion rate"), Value = (leads.Count == 0 ? "0" : Math.Round(totalWon * 100.0 / leads.Count, 1).ToString("0.0")) + "%", Tone = "success" },
                new() { Label = Strings.Get("Lost"), Value = totalLost.ToString(), Hint = Strings.Get("See lost lead analysis"), Url = "/Dashboard/LostAnalysis", Tone = "danger" }
            }
        };
    }

    public async Task<LostAnalysisViewModel> LostAnalysisAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        var lostLeads = await FilteredLeads(filter)
            .Include(l => l.LostReason)
            .Include(l => l.Interests).ThenInclude(i => i.Unit!)
            .Include(l => l.AssignedAgent)
            .Where(l => l.Status == LeadStatus.Lost)
            .OrderByDescending(l => l.StatusChangedAt ?? l.CreatedAt)
            .ToListAsync(ct);

        var total = lostLeads.Count;
        var rows = lostLeads
            .GroupBy(l => l.LostReason?.Name ?? "No reason recorded")
            .Select(g => new LostReasonRow
            {
                Reason = Strings.Get(g.Key),
                Count = g.Count(),
                Percent = total == 0 ? 0 : Math.Round(g.Count() * 100.0 / total, 1),
                LostValue = g.SelectMany(l => l.Interests).Sum(i => i.Unit?.Price ?? 0)
            })
            .OrderByDescending(r => r.Count)
            .ToList();

        return new LostAnalysisViewModel
        {
            Filter = filter,
            Rows = rows,
            TotalLost = total,
            RecentLostLeads = lostLeads.Take(10).ToList()
        };
    }
}
