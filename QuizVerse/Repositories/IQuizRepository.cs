using QuizVerse.Models;

namespace QuizVerse.Repositories;

public interface IQuizRepository : IRepository<Quiz>
{
    Task<IEnumerable<Quiz>> SearchAsync(string? search = null, bool publishedOnly = false);
    Task<bool> SetPublishedAsync(int id, bool isPublished);
}


