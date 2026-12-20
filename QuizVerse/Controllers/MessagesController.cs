using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizVerse.Models;
using QuizVerse.Repositories;

namespace QuizVerse.Controllers;

[Authorize(Roles = "Admin")]
public class MessagesController : Controller
{
    private readonly IRepository<ContactMessage> _messages;

    public MessagesController(IRepository<ContactMessage> messages)
    {
        _messages = messages;
    }

    public async Task<IActionResult> Index()
    {
        var all = await _messages.GetAllAsync();
        return View(all.OrderByDescending(m => m.CreatedOn).ToList());
    }

    // Called by $.post
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(int id)
    {
        var message = await _messages.GetByIdAsync(id);
        if (message == null) return NotFound();

        message.IsRead = true;
        await _messages.UpdateAsync(message);
        return Json(new { success = true });
    }

    // Called by $.ajax with type DELETE
    [HttpDelete, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ok = await _messages.DeleteAsync(id);
        return Json(new { success = ok });
    }
}