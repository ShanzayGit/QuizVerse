using QuizVerse.Models;

namespace QuizVerse.Repositories;

public interface IQuestionRepository : IRepository<Question>
{
    Task<IEnumerable<Question>> GetByQuizAsync(int quizId);
}
