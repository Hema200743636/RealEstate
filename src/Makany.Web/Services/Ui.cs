using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Makany.Domain.Enums;
using Makany.Web.Resources;

namespace Makany.Web.Services;

/// <summary>
/// Small formatting helpers shared by the Razor views. The texts they produce come from
/// Resources/SharedResource.resx (English) and SharedResource.ar.resx (Arabic), so the labels
/// follow the language selected in the interface.
/// </summary>
public static class Ui
{
    /// <summary>Localized label of an enum value (the [Display] name is the resource key).</summary>
    public static string Label(this Enum value) =>
        Strings.Get(value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name
                    ?? value.ToString());

    private static readonly System.Text.RegularExpressions.Regex SeedPlanName =
        new(@"^(\d+)% down / (\d+) years$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Payment-plan name; seed-style names are rebuilt so they follow the language.</summary>
    public static string PlanLabel(string? name, decimal downPercent, int years)
    {
        if (!string.IsNullOrWhiteSpace(name) && SeedPlanName.IsMatch(name))
            return Strings.Format("{0}% down / {1} years", downPercent.ToString("0.#"), years);
        return string.IsNullOrWhiteSpace(name) ? "-" : name;
    }

    public static string Money(this decimal value) => value.ToString("N0") + " " + Strings.Get("EGP");

    public static string MoneyShort(this decimal value) =>
        value >= 1_000_000 ? (value / 1_000_000m).ToString("0.##") + " " + Strings.Get("M") + " " + Strings.Get("EGP")
        : value >= 1_000 ? (value / 1_000m).ToString("0.#") + " " + Strings.Get("K") + " " + Strings.Get("EGP")
        : value.ToString("N0") + " " + Strings.Get("EGP");

    public static string StatusClass(UnitStatus status) => status switch
    {
        UnitStatus.Available => "badge badge-success",
        UnitStatus.Reserved => "badge badge-warning",
        UnitStatus.Sold => "badge badge-danger",
        _ => "badge"
    };

    public static string StatusClass(LeadStatus status) => status switch
    {
        LeadStatus.New => "badge badge-info",
        LeadStatus.Contacted => "badge badge-primary",
        LeadStatus.VisitScheduled => "badge badge-violet",
        LeadStatus.Negotiation => "badge badge-warning",
        LeadStatus.Won => "badge badge-success",
        LeadStatus.Lost => "badge badge-danger",
        _ => "badge"
    };

    public static string StatusClass(VisitStatus status) => status switch
    {
        VisitStatus.Pending => "badge badge-warning",
        VisitStatus.Confirmed => "badge badge-success",
        VisitStatus.Completed => "badge badge-primary",
        VisitStatus.Cancelled => "badge badge-muted",
        VisitStatus.NoShow => "badge badge-danger",
        _ => "badge"
    };

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1
            ? parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant()
            : (parts[0][0].ToString() + parts[^1][0]).ToUpperInvariant();
    }

    public static string TimeAgo(DateTime utc)
    {
        var span = DateTime.UtcNow - DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        if (span.TotalMinutes < 1) return Strings.Get("just now");
        if (span.TotalMinutes < 60) return Strings.Format("{0}m ago", (int)span.TotalMinutes);
        if (span.TotalHours < 24) return Strings.Format("{0}h ago", (int)span.TotalHours);
        if (span.TotalDays < 7) return Strings.Format("{0}d ago", (int)span.TotalDays);
        return utc.ToString("dd MMM yyyy", CultureInfo.CurrentCulture);
    }

    public static string DateLabel(DateOnly? date) => date?.ToString("dd MMM yyyy") ?? "-";

    public static string DayLabel(DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (date == today) return Strings.Get("Today");
        if (date == today.AddDays(1)) return Strings.Get("Tomorrow");
        if (date == today.AddDays(-1)) return Strings.Get("Yesterday");
        return date.ToString("ddd, dd MMM");
    }

    public static string Stars(int value)
    {
        var full = new string('★', Math.Clamp(value, 0, 5));
        var empty = new string('☆', 5 - Math.Clamp(value, 0, 5));
        return full + empty;
    }

    public static string Percent(double value) => value.ToString("0.#") + "%";
}
