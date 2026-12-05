using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Makany.Web.Controllers;

/// <summary>
/// Switches the interface language. The choice is stored in a cookie that the request localization
/// middleware reads on every request, so it survives navigation and sign-in.
/// </summary>
[AllowAnonymous]
public class LanguageController : Controller
{
    /// <summary>Name of the cookie read by CookieRequestCultureProvider in Program.cs.</summary>
    public const string CultureCookieName = ".Makany.Culture";

    public IActionResult Set(string culture, string? returnUrl = null)
    {
        var chosen = string.Equals(culture, "ar", StringComparison.OrdinalIgnoreCase) ? "ar-EG" : "en";

        // CookieRequestCultureProvider expects the "c=<culture>|uic=<culture>" form.
        var cookieValue = $"c={chosen}|uic={chosen}";

        Response.Cookies.Append(CultureCookieName, cookieValue, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            HttpOnly = false,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
