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

    /// <summary>Area with the unit of measure of the current language (m² in English, م² in Arabic).</summary>
    public static string Area(decimal area) =>
        area.ToString("0") + " " + (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? "م²" : "m²");

    private static readonly System.Text.RegularExpressions.Regex StatusChangedFrom =
        new(@"^Status changed from (.+) to (.+)$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex StatusChangedTo =
        new(@"^Status changed to (.+)$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex FollowUpLogged =
        new(@"^(.+) follow-up logged$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex VisitBooked =
        new(@"^Visit booked for (.+)$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex VisitMarked =
        new(@"^Visit marked (.+)$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex ChangedBy =
        new(@"^Changed by (.+)$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly string[] StoredDateTime = { "dd MMM yyyy 'at' HH:mm" };

    /// <summary>
    /// Lead timeline entries are stored in English. The known titles are shown in the interface
    /// language; anything unrecognised is shown exactly as stored.
    /// </summary>
    public static string ActivityTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return string.Empty;

        var known = title switch
        {
            "Lead assigned" => "Lead assigned to a new agent",
            "Lead assigned to a new agent" => "Lead assigned to a new agent",
            "Lead unassigned" => "Lead unassigned",
            "Note added" => "Note added",
            "Unit interest recorded" => "Unit interest recorded",
            "Lead details updated" => "Lead details updated",
            "Lead created automatically" => "Lead created automatically",
            "Linked to a customer account" => "Linked to a customer account",
            "Lead deleted" => "Lead deleted",
            "Visit cancelled by the customer" => "Visit cancelled by the customer",
            "Follow-up marked done" => "Follow-up marked done",
            _ => null
        };
        if (known is not null) return Strings.Get(known);

        var from = StatusChangedFrom.Match(title);
        if (from.Success)
            return Strings.Format("Status changed from {0} to {1}",
                Strings.Get(from.Groups[1].Value.Trim()), Strings.Get(from.Groups[2].Value.Trim()));

        var to = StatusChangedTo.Match(title);
        if (to.Success) return Strings.Format("Status changed to {0}", Strings.Get(to.Groups[1].Value.Trim()));

        var created = LeadCreatedFrom.Match(title);
        if (created.Success)
        {
            var src = created.Groups[1].Value.Trim();
            var label = Enum.TryParse<Makany.Domain.Enums.LeadSource>(src, out var parsed) ? parsed.Label() : Strings.Get(src);
            return Strings.Format("Lead created from {0}", label);
        }

        var follow = FollowUpLogged.Match(title);
        if (follow.Success) return Strings.Format("{0} follow-up logged", Strings.Get(follow.Groups[1].Value.Trim()));

        var visit = VisitBooked.Match(title);
        if (visit.Success) return VisitBookedLine(visit.Groups[1].Value.Trim());

        var marked = VisitMarked.Match(title);
        if (marked.Success)
        {
            var status = marked.Groups[1].Value.Trim();
            var label = Enum.TryParse<VisitStatus>(status, out var parsedStatus) ? parsedStatus.Label() : Strings.Get(status);
            return Strings.Format("Visit marked {0}", label);
        }

        return title;
    }

    /// <summary>The video id of a YouTube link, so the details page can embed it; null for anything else.</summary>
    public static string? YouTubeId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var m = System.Text.RegularExpressions.Regex.Match(url,
            @"(?:youtube\.com/(?:watch\?(?:.*&)?v=|embed/|shorts/)|youtu\.be/)([A-Za-z0-9_-]{11})");
        return m.Success ? m.Groups[1].Value : null;
    }

    private static readonly System.Text.RegularExpressions.Regex LeadCreatedFrom =
        new(@"^Lead created from (.+)$", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex InterestInUnit =
        new(@"^Showed interest in unit (.+)\.$", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static readonly System.Text.RegularExpressions.Regex CreatedBy =
        new(@"^(?:Manual lead created by|Assigned to an agent by|Updated by) (.+)$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// Description line of a timeline entry. The system writes these in English when it stores them,
    /// so the known shapes are rebuilt in the language of the interface; free text (notes the user
    /// typed) is returned untouched.
    /// </summary>
    /// <summary>
    /// "10 Dec 2026 at 11:00" becomes a date and a time in the interface language, so an Arabic
    /// timeline does not carry an English month name.
    /// </summary>
    private static string VisitBookedLine(string stored)
    {
        if (DateTime.TryParseExact(stored, StoredDateTime, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var when))
        {
            return Strings.Format("Visit booked for {0} at {1}",
                when.ToString("dd MMMM yyyy", CultureInfo.CurrentUICulture), when.ToString("HH:mm"));
        }
        return Strings.Format("Visit booked for {0}", stored);
    }

    /// <summary>Identity role names in the interface language.</summary>
    public static string RoleLabel(string? role) => role switch
    {
        "Customer" => Strings.Get("Role customer"),
        "Sales" => Strings.Get("Role sales"),
        "Manager" => Strings.Get("Role manager"),
        "Admin" => Strings.Get("Role admin"),
        _ => string.IsNullOrWhiteSpace(role) ? "-" : role
    };

    /// <summary>Lost reasons are stored in English by the seed; the known ones follow the language.</summary>
    public static string ReasonLabel(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "-" : Strings.Get(name);

    public static string ActivityDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return string.Empty;
        if (System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "ar") return description;

        var interest = InterestInUnit.Match(description);
        if (interest.Success) return Strings.Format("Showed interest in unit {0}", interest.Groups[1].Value);

        var changed = ChangedBy.Match(description);
        if (changed.Success) return Strings.Format("Changed by {0}", changed.Groups[1].Value);

        var by = CreatedBy.Match(description);
        if (by.Success)
        {
            if (description.StartsWith("Manual lead created by", StringComparison.Ordinal))
                return Strings.Format("Manual lead created by {0}", by.Groups[1].Value);
            if (description.StartsWith("Assigned to an agent by", StringComparison.Ordinal))
                return Strings.Format("Assigned to an agent by {0}", by.Groups[1].Value);
            return Strings.Format("Updated by {0}", by.Groups[1].Value);
        }

        var fixedText = description switch
        {
            "Created when the customer showed interest or booked a visit." =>
                "Created when the customer showed interest or booked a visit.",
            "The customer showed interest in a unit." => "The customer showed interest in a unit.",
            "Automatic change when a site visit was booked." => "Automatic change when a site visit was booked.",
            _ => null
        };
        return fixedText is null ? description : Strings.Get(fixedText);
    }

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
