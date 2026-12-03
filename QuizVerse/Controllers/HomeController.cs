using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using QuizVerse.Models;
using QuizVerse.Repositories;
using QuizVerse.Services;

namespace QuizVerse.Controllers;

public class HomeController : Controller
{
    private readonly IQuizRepository _quizzes;
    private readonly IMemoryCache _cache;

    public HomeController(IQuizRepository quizzes, IMemoryCache cache)
    {
        _quizzes = quizzes;
        _cache = cache;
    }

    public async Task<IActionResult> Index()
    {
        var published = await _cache.GetOrCreateAsync(CacheKeys.PublishedQuizzes, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return (await _quizzes.SearchAsync(publishedOnly: true)).ToList();
        });

        ViewBag.QuizCount = published!.Count;
        return View();
    }

    public IActionResult About() => View();

    public IActionResult Contact() => View();

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}