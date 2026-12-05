using System.Globalization;
using System.Resources;

namespace Makany.Web.Resources;

/// <summary>
/// Reads the shared resources from C# code (controllers, services, enum labels, Identity messages).
/// The Razor views use IStringLocalizer&lt;SharedResource&gt; over the same .resx files; this helper
/// exists because a few call sites are static extension methods that cannot take a dependency.
/// </summary>
public static class Strings
{
    private static readonly ResourceManager Manager =
        new("Makany.Web.Resources.SharedResource", typeof(SharedResource).Assembly);

    /// <summary>The text for <paramref name="key"/> in the current UI language, or the key itself.</summary>
    public static string Get(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return key;
        return Manager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
    }

    /// <summary>The text for <paramref name="key"/> formatted with <paramref name="args"/>.</summary>
    public static string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);
}
