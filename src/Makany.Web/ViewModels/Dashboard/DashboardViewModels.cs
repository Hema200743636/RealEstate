using Makany.Web.Resources;
using Makany.Domain.Entities;
using Makany.Domain.Enums;

namespace Makany.Web.ViewModels.Dashboard;

public class DashboardFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? ProjectId { get; set; }
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Projects { get; set; } = new();
    public string RangeLabel => From.HasValue || To.HasValue
        ? $"{From:dd MMM yyyy} - {To:dd MMM yyyy}"
        : Strings.Get("All time");
}

public class KpiCard
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public string? Url { get; set; }
    public string Tone { get; set; } = "primary";
}

public class StatusBar
{
    public LeadStatus Status { get; set; }
    public int Count { get; set; }
    public double Percent { get; set; }
}

public class AgentPerformanceRow
{
    public string AgentId { get; set; } = string.Empty;
    public string AgentName { get; set; } = string.Empty;
    public int Leads { get; set; }
    public int Visits { get; set; }
    public int Won { get; set; }
    public int Lost { get; set; }
    public double ConversionRate => Leads == 0 ? 0 : Math.Round(Won * 100.0 / Leads, 1);
    public double? AverageRating { get; set; }
    public int RatingCount { get; set; }
}

public class ProjectPerformanceRow
{
    public int ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public int Leads { get; set; }
    public int Visits { get; set; }
    public int ReservedUnits { get; set; }
    public int SoldUnits { get; set; }
    public decimal SalesValue { get; set; }
}

public class SalesDashboardViewModel
{
    public List<KpiCard> Kpis { get; set; } = new();
    public List<Lead> MyLeads { get; set; } = new();
    public List<FollowUp> TodayFollowUps { get; set; } = new();
    public List<FollowUp> OverdueFollowUps { get; set; } = new();
    public List<SiteVisit> UpcomingVisits { get; set; } = new();
    public List<LeadActivity> RecentActivity { get; set; } = new();
    public List<StatusBar> StatusBreakdown { get; set; } = new();
    public double? AverageRating { get; set; }
    public int RatingCount { get; set; }
    public DashboardFilter Filter { get; set; } = new();
}

public class ManagerDashboardViewModel
{
    public List<KpiCard> Kpis { get; set; } = new();
    public List<AgentPerformanceRow> AgentPerformance { get; set; } = new();
    public List<ProjectPerformanceRow> ProjectPerformance { get; set; } = new();
    public List<StatusBar> StatusBreakdown { get; set; } = new();
    public List<SiteVisit> UpcomingVisits { get; set; } = new();
    public double? AverageRating { get; set; }
    public int RatingCount { get; set; }
    public DashboardFilter Filter { get; set; } = new();
}

public class MonthlyPoint
{
    public string Label { get; set; } = string.Empty;
    public int Leads { get; set; }
    public int Visits { get; set; }
    public int Won { get; set; }
    public double ConversionRate { get; set; }
}

public class AnalyticsViewModel
{
    public List<KpiCard> Kpis { get; set; } = new();
    public List<MonthlyPoint> Monthly { get; set; } = new();
    public List<AgentPerformanceRow> ByAgent { get; set; } = new();
    public List<ProjectPerformanceRow> ByProject { get; set; } = new();
    public DashboardFilter Filter { get; set; } = new();
}

public class LostReasonRow
{
    public string Reason { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Percent { get; set; }
    public decimal LostValue { get; set; }
}

public class LostAnalysisViewModel
{
    public List<LostReasonRow> Rows { get; set; } = new();
    public int TotalLost { get; set; }
    public List<Lead> RecentLostLeads { get; set; } = new();
    public DashboardFilter Filter { get; set; } = new();
}
