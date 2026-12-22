using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QuizVerse.Models;
using QuizVerse.Repositories;
using QuizVerse.Services;
using QuizVerse.ViewModels;

namespace QuizVerse.Controllers;

[Authorize(Policy = "CanTakeQuizzes")]
public class TakeQuizController : Controller
{
    private readonly IQuizRepository _quizzes;
    private readonly IQuestionRepository _questions;
    private readonly IAttemptRepository _attempts;
    private readonly INotificationService _notify;
    private readonly UserManager<ApplicationUser> _userManager;

    public TakeQuizController(IQuizRepository quizzes, IQuestionRepository questions,
                              IAttemptRepository attempts, INotificationService notify,
                              UserManager<ApplicationUser> userManager)
    {
        _quizzes = quizzes;
        _questions = questions;
        _attempts = attempts;
        _notify = notify;
        _userManager = userManager;
    }

    public async Task<IActionResult> Start(int id)
    {
        var quiz = await _quizzes.GetByIdAsync(id);
        if (quiz == null || !quiz.IsPublished) return NotFound();

        // when this quiz was opened, kept on the server
        HttpContext.Session.SetObject($"QuizStart_{id}", DateTime.Now);

        // recently viewed quizzes, newest first, at most five
        var recent = HttpContext.Session.GetObject<List<int>>("RecentQuizIds") ?? new List<int>();
        recent.Remove(id);
        recent.Insert(0, id);
        HttpContext.Session.SetObject("RecentQuizIds", recent.Take(5).ToList());

        return View(new TakeQuizViewModel
        {
            Quiz = quiz,
            Questions = (await _questions.GetByQuizAsync(id)).ToList()
        });
    }

    // Called by $.ajax with a JSON body
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit([FromBody] SubmitQuizRequest request)
    {
        var quiz = await _quizzes.GetByIdAsync(request.QuizId);
        if (quiz == null || !quiz.IsPublished) return NotFound();

        var questions = (await _questions.GetByQuizAsync(request.QuizId)).ToList();
        var total = questions.Sum(q => q.Marks);
        var score = 0;

        foreach (var q in questions)
        {
            var answer = request.Answers.FirstOrDefault(a => a.QuestionId == q.Id);
            if (answer != null && q.Option.Any(o => o.Id == answer.OptionId && o.IsCorrect))
                score += q.Marks;
        }

        var now = DateTime.Now;
        var started = HttpContext.Session.GetObject<DateTime?>($"QuizStart_{quiz.Id}") ?? now;

        await _attempts.AddAsync(new Attempt
        {
            QuizId = quiz.Id,
            UserId = _userManager.GetUserId(User)!,
            Score = score,
            TotalMarks = total,
            StartTime = started,
            EndTime = now
        });

        HttpContext.Session.Remove($"QuizStart_{quiz.Id}");

        var user = await _userManager.GetUserAsync(User);
        await _notify.NotifyRoleAsync("Admin",
            $"{user?.FullName} scored {score}/{total} on {quiz.Title}",
            Url.Action("Index", "Attempts"));

        return Json(new { score, total, percent = total == 0 ? 0 : score * 100 / total });
    }
}