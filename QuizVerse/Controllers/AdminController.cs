using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuizVerse.Repositories;
using QuizVerse.ViewModels;

namespace QuizVerse.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IQuizRepository _quizzes;
    private readonly IUserRepository _users;
    private readonly IAttemptRepository _attempts;

    public AdminController(IQuizRepository quizzes, IUserRepository users, IAttemptRepository attempts)
    {
        _quizzes = quizzes;
        _users = users;
        _attempts = attempts;
    }

    public async Task<IActionResult> Dashboard()
    {
        var model = new AdminDashboardViewModel
        {
            TotalQuizzes = await _quizzes.CountAsync(),
            PublishedQuizzes = await _quizzes.CountAsync(q => q.IsPublished),
            TotalUsers = await _users.CountAsync(),
            TotalAttempts = await _attempts.CountAsync(),
            RecentQuizzes = (await _quizzes.GetAllAsync()).Take(5).ToList()
        };
        return View(model);
    }

    public async Task<IActionResult> Users() => View(await _users.GetAllAsync());
}