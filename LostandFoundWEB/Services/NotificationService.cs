using Microsoft.AspNetCore.Identity;
using LostandFoundWEB.Data;
using LostandFoundWEB.Models;

namespace LostandFoundWEB.Services;

public interface INotificationService
{
    /// <summary>Queues a notification. The caller must call SaveChangesAsync.</summary>
    void Notify(string userId, string message, string? url = null);

    /// <summary>Queues a notification for every administrator. The caller must call SaveChangesAsync.</summary>
    Task NotifyAdminsAsync(string message, string? url = null);
}

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public NotificationService(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public void Notify(string userId, string message, string? url = null)
    {
        _db.Notifications.Add(new Notification { UserId = userId, Message = message, Url = url });
    }

    public async Task NotifyAdminsAsync(string message, string? url = null)
    {
        var admins = await _users.GetUsersInRoleAsync(AppRoles.Administrator);
        foreach (var a in admins) Notify(a.Id, message, url);
    }
}
