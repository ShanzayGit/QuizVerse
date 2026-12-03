using Dapper;
using QuizVerse.Data;
using QuizVerse.Models;

namespace QuizVerse.Repositories;

public class QuestionRepository : Repository<Question>, IQuestionRepository
{
    private readonly DapperContext _dapper;

    public QuestionRepository(ApplicationDbContext context, DapperContext dapper) : base(context)
    {
        _dapper = dapper;
    }

    public async Task<IEnumerable<Question>> GetByQuizAsync(int quizId)
    {
        const string sql = @"
            SELECT Id, QuizId, [Text], Marks FROM Questions WHERE QuizId = @QuizId ORDER BY Id;

            SELECT o.Id, o.QuestionId, o.[Text], o.IsCorrect
            FROM AnswerOptions o
            INNER JOIN Questions q ON q.Id = o.QuestionId
            WHERE q.QuizId = @QuizId
            ORDER BY o.Id;";

        using var connection = _dapper.CreateConnection();
        using var multi = await connection.QueryMultipleAsync(sql, new { QuizId = quizId });

        var questions = (await multi.ReadAsync<Question>()).ToList();
        var options = (await multi.ReadAsync<AnswerOption>()).ToList();

        foreach (var question in questions)
            question.Option = options.Where(o => o.QuestionId == question.Id).ToList();

        return questions;
    }
}