using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using QuizVerse.Models;
using QuizVerse.Repositories;

namespace QuizVerse.ViewComponents;

public class NotificationBellViewComponent : ViewComponent
{
    private readonly IRepository<Notification> _notifications;

    public NotificationBellViewComponent(IRepository<Notification> notifications)
    {
        _notifications = notifications;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Content(string.Empty);

        var unread = await _notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
        return View(unread);
    }
}