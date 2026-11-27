using Microsoft.EntityFrameworkCore;
using Makany.Data;
using Makany.Domain.Entities;

namespace Makany.Web.Services;

public interface INotificationService
{
    Task NotifyUserAsync(string userId, string title, string message, string? url = null);
    Task NotifyRoleAsync(string roleName, string title, string message, string? url = null);
    Task<int> UnreadCountAsync(string userId);
    Task<List<Notification>> LatestAsync(string userId, int take = 8);
    Task<bool> MarkReadAsync(int id, string userId);
    Task MarkAllReadAsync(string userId);
}

public class NotificationService : INotificationService
{
    private readonly MakanyDbContext _db;
    private readonly Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> _userManager;

    public NotificationService(MakanyDbContext db, Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task NotifyUserAsync(string userId, string title, string message, string? url = null)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Url = url,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    public async Task NotifyRoleAsync(string roleName, string title, string message, string? url = null)
    {
        var users = await _userManager.GetUsersInRoleAsync(roleName);
        foreach (var user in users.Where(u => u.IsActive))
        {
            _db.Notifications.Add(new Notification
            {
                UserId = user.Id,
                Title = title,
                Message = message,
                Url = url,
                CreatedAt = DateTime.UtcNow
            });
        }
        await _db.SaveChangesAsync();
    }

    public Task<int> UnreadCountAsync(string userId) =>
        _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    public Task<List<Notification>> LatestAsync(string userId, int take = 8) =>
        _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .ToListAsync();

    public async Task<bool> MarkReadAsync(int id, string userId)
    {
        var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);
        if (notification is null) return false;
        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return true;
    }

    public async Task MarkAllReadAsync(string userId)
    {
        var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
    }
}
