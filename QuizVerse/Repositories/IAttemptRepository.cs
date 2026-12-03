using QuizVerse.Models;

namespace QuizVerse.Repositories;

public interface IAttemptRepository : IRepository<Attempt>
{
    Task<IEnumerable<Attempt>> GetByUserAsync(string userId);
    Task<AttemptStats> GetStatsByUserAsync(string userId);
}