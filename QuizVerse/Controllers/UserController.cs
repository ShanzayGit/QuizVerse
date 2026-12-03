using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QuizVerse.Models;
using QuizVerse.Repositories;
using QuizVerse.Services;
using QuizVerse.ViewModels;

namespace QuizVerse.Controllers;

[Authorize(Roles = "User")]
public class UserController : Controller
{
    private readonly IQuizRepository _quizzes;
    private readonly IAttemptRepository _attempts;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserController(IQuizRepository quizzes, IAttemptRepository attempts,
                          UserManager<ApplicationUser> userManager)
    {
        _quizzes = quizzes;
        _attempts = attempts;
        _userManager = userManager;
    }

    public async Task<IActionResult> Dashboard()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var model = new UserDashboardViewModel
        {
            FullName = user.FullName,
            Stats = await _attempts.GetStatsByUserAsync(user.Id),
            AvailableQuizzes = (await _quizzes.SearchAsync(publishedOnly: true)).ToList(),
            RecentAttempts = (await _attempts.GetByUserAsync(user.Id)).Take(5).ToList()
        };

        var recentIds = HttpContext.Session.GetObject<List<int>>("RecentQuizIds") ?? new List<int>();
        foreach (var quizId in recentIds)
        {
            var quiz = await _quizzes.GetByIdAsync(quizId);
            if (quiz != null && quiz.IsPublished) model.RecentQuizzes.Add(quiz);
        }

        return View(model);
    }
}