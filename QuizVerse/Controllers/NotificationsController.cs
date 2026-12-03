using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizVerse.Models;
using QuizVerse.Repositories;

namespace QuizVerse.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly IRepository<Notification> _notifications;

    public NotificationsController(IRepository<Notification> notifications)
    {
        _notifications = notifications;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var items = await _notifications.FindAsync(n => n.UserId == userId);
        return View(items.OrderByDescending(n => n.CreatedOn).ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var unread = await _notifications.FindAsync(n => n.UserId == userId && !n.IsRead);

        foreach (var item in unread)
        {
            item.IsRead = true;
            await _notifications.UpdateAsync(item);
        }

        return RedirectToAction(nameof(Index));
    }
}