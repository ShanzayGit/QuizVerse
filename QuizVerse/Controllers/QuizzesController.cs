using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using QuizVerse.Models;
using QuizVerse.Repositories;
using QuizVerse.Services;

namespace QuizVerse.Controllers;

[Authorize(Policy = "CanManageQuizzes")]
public class QuizzesController : Controller
{
    private readonly IQuizRepository _quizzes;
    private readonly IMemoryCache _cache;
    private readonly INotificationService _notify;

    public QuizzesController(IQuizRepository quizzes, IMemoryCache cache, INotificationService notify)
    {
        _quizzes = quizzes;
        _cache = cache;
        _notify = notify;
    }

    public async Task<IActionResult> Index() => View(await _quizzes.GetAllAsync());

    // Called by $.get : returns only the table HTML
    [HttpGet]
    public async Task<IActionResult> Search(string? term) =>
        PartialView("_QuizTable", await _quizzes.SearchAsync(term));

    public IActionResult Create() => View("Form", new Quiz());

    public async Task<IActionResult> Edit(int id)
    {
        var quiz = await _quizzes.GetByIdAsync(id);
        return quiz == null ? NotFound() : View("Form", quiz);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Quiz quiz)
    {
        if (!ModelState.IsValid) return View("Form", quiz);

        if (quiz.Id == 0) await _quizzes.AddAsync(quiz);
        else await _quizzes.UpdateAsync(quiz);

        _cache.Remove(CacheKeys.PublishedQuizzes);
        return RedirectToAction(nameof(Index));
    }

    // Called by $.post
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublish(int id, bool publish)
    {
        var ok = await _quizzes.SetPublishedAsync(id, publish);

        if (ok)
        {
            _cache.Remove(CacheKeys.PublishedQuizzes);

            if (publish)
            {
                var quiz = await _quizzes.GetByIdAsync(id);
                if (quiz != null)
                {
                    await _notify.NotifyRoleAsync("User", $"New quiz published: {quiz.Title}",
                        Url.Action("Start", "TakeQuiz", new { id }));
                }
            }
        }

        return Json(new { success = ok, isPublished = publish });
    }

    // Called by $.ajax with type DELETE
    [HttpDelete, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ok = await _quizzes.DeleteAsync(id);
        if (ok) _cache.Remove(CacheKeys.PublishedQuizzes);

        return Json(new { success = ok });
    }
}