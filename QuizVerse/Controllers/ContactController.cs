using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuizVerse.Models;
using QuizVerse.Repositories;
using QuizVerse.Services;
using QuizVerse.ViewModels;

namespace QuizVerse.Controllers;

public class ContactController : Controller
{
    private readonly IRepository<ContactMessage> _messages;
    private readonly INotificationService _notify;
    private readonly IContactEmailService _email;

    public ContactController(IRepository<ContactMessage> messages,
                             INotificationService notify,
                             IContactEmailService email)
    {
        _messages = messages;
        _notify = notify;
        _email = email;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var model = new ContactViewModel();
        // the contact form is for visitors and users; admins read messages in the inbox
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Messages");
        // logged-in visitors get their name and email filled in
        if (User.Identity?.IsAuthenticated == true)
        {
            model.Name = User.FindFirst("FullName")?.Value ?? string.Empty;
            model.Email = User.Identity.Name ?? string.Empty;
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("contact")]
    public async Task<IActionResult> Index(ContactViewModel model)
    {
        // A real person never sees the Website box. If it has text, it was a bot.
        if (!string.IsNullOrWhiteSpace(model.Website))
            return RedirectToAction(nameof(Index));

        if (!ModelState.IsValid) return View(model);

        var message = new ContactMessage
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            Subject = model.Subject.Trim(),
            Body = model.Message.Trim(),
            CreatedOn = DateTime.Now
        };

        await _messages.AddAsync(message);

        await _notify.NotifyRoleAsync("Admin",
            $"New message from {message.Name}: {message.Subject}", "/Messages");

        await _email.SendToAdminAsync(message);

        TempData["Success"] = "Thank you! Your message has been sent. We will read it soon.";
        return RedirectToAction(nameof(Index));
    }
}