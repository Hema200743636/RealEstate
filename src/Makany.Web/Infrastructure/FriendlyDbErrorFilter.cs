using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Makany.Web.Resources;

namespace Makany.Web.Infrastructure;

/// <summary>
/// A database rule that a user action trips (a duplicate unique value, a row that other records still use)
/// becomes a readable page instead of a raw 500, in the language the user is browsing in.
/// Specific screens (duplicate phone, duplicate email, second rating) still show their own field message;
/// this is the net for anything they do not catch.
/// </summary>
public class FriendlyDbErrorFilter : IExceptionFilter
{
    private readonly ILogger<FriendlyDbErrorFilter> _logger;

    public FriendlyDbErrorFilter(ILogger<FriendlyDbErrorFilter> logger) => _logger = logger;

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not (DbUpdateException or DbUpdateConcurrencyException)) return;

        _logger.LogWarning(context.Exception, "Database rule rejected a user action on {Path}", context.HttpContext.Request.Path);

        var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
        {
            ["Title"] = Strings.Get("Change not saved"),
            ["Message"] = Strings.Get("That change conflicts with existing data, so nothing was saved. Check for a duplicate value, or for other records that still use it, then try again.")
        };

        context.Result = new ViewResult
        {
            ViewName = "~/Views/Shared/DbConflict.cshtml",
            StatusCode = StatusCodes.Status409Conflict,
            ViewData = viewData
        };
        context.ExceptionHandled = true;
    }
}
