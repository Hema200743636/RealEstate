using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Makany.Domain.Enums;

namespace Makany.Web.Services;

/// <summary>Small formatting helpers shared by the Razor views.</summary>
public static class Ui
{
    public static string Label(this Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();

    public static string Money(this decimal value) => value.ToString("N0") + " EGP";

    public static string MoneyShort(this decimal value) =>
        value >= 1_000_000 ? (value / 1_000_000m).ToString("0.##") + "M EGP"
        : value >= 1_000 ? (value / 1_000m).ToString("0.#") + "K EGP"
        : value.ToString("N0") + " EGP";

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
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays}d ago";
        return utc.ToString("dd MMM yyyy");
    }

    public static string DateLabel(DateOnly? date) => date?.ToString("dd MMM yyyy") ?? "-";

    public static string DayLabel(DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (date == today) return "Today";
        if (date == today.AddDays(1)) return "Tomorrow";
        if (date == today.AddDays(-1)) return "Yesterday";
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
