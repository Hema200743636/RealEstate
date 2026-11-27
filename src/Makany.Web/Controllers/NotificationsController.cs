using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Makany.Domain.Entities;
using Makany.Web.Services;

namespace Makany.Web.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly INotificationService _notifications;
    private readonly UserManager<ApplicationUser> _users;

    public NotificationsController(INotificationService notifications, UserManager<ApplicationUser> users)
    {
        _notifications = notifications;
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        ViewData["UnreadCount"] = await _notifications.UnreadCountAsync(userId);
        return View(await _notifications.LatestAsync(userId, 50));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id, string? returnUrl = null)
    {
        var userId = _users.GetUserId(User);
        if (!string.IsNullOrEmpty(userId)) await _notifications.MarkReadAsync(id, userId);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = _users.GetUserId(User);
        if (!string.IsNullOrEmpty(userId)) await _notifications.MarkAllReadAsync(userId);
        return RedirectToAction(nameof(Index));
    }
}
