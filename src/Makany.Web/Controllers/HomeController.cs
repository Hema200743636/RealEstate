using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Makany.Domain.Common;
using Makany.Web.Models;

namespace Makany.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    /// <summary>FR-05: after login every role lands on its own home page.</summary>
    public IActionResult Index()
    {
        if (User.IsInRole(Roles.Customer)) return RedirectToAction("Index", "Units");
        if (User.IsInRole(Roles.Sales)) return RedirectToAction("Sales", "Dashboard");
        if (User.IsInRole(Roles.Manager)) return RedirectToAction("Manager", "Dashboard");
        if (User.IsInRole(Roles.Admin)) return RedirectToAction("Index", "Projects", new { area = "Admin" });
        return RedirectToAction("Index", "Units");
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [AllowAnonymous]
    public IActionResult StatusCode(int code)
    {
        ViewData["StatusCode"] = code;
        return View();
    }
}
