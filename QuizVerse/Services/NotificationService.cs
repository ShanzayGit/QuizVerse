using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using QuizVerse.Hubs;
using QuizVerse.Models;
using QuizVerse.Repositories;

namespace QuizVerse.Services;

public class NotificationService : INotificationService
{
    private readonly IRepository<Notification> _notifications;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationService(IRepository<Notification> notifications,
                               IHubContext<NotificationHub> hub,
                               UserManager<ApplicationUser> userManager)
    {
        _notifications = notifications;
        _hub = hub;
        _userManager = userManager;
    }

    public async Task NotifyUsersAsync(IEnumerable<string> userIds, string message, string? url = null)
    {
        var ids = userIds.Distinct().ToList();

        foreach (var id in ids)
        {
            await _notifications.AddAsync(new Notification { UserId = id, Message = message, Url = url });
        }

        await _hub.Clients.Users(ids).SendAsync("ReceiveNotification", message, url);
    }

    public async Task NotifyRoleAsync(string role, string message, string? url = null)
    {
        var users = await _userManager.GetUsersInRoleAsync(role);
        await NotifyUsersAsync(users.Select(u => u.Id), message, url);
    }
}