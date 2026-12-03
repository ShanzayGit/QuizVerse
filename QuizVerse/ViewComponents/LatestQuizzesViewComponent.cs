using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using QuizVerse.Repositories;
using QuizVerse.Services;

namespace QuizVerse.ViewComponents;

public class LatestQuizzesViewComponent : ViewComponent
{
    private readonly IQuizRepository _quizzes;
    private readonly IMemoryCache _cache;

    public LatestQuizzesViewComponent(IQuizRepository quizzes, IMemoryCache cache)
    {
        _quizzes = quizzes;
        _cache = cache;
    }

    public async Task<IViewComponentResult> InvokeAsync(int count = 3)
    {
        var published = await _cache.GetOrCreateAsync(CacheKeys.PublishedQuizzes, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            return (await _quizzes.SearchAsync(publishedOnly: true)).ToList();
        });

        return View(published!.Take(count).ToList());
    }
}