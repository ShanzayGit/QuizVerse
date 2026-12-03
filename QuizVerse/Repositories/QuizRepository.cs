using Dapper;
using QuizVerse.Data;
using QuizVerse.Models;

namespace QuizVerse.Repositories;

public class QuizRepository : Repository<Quiz>, IQuizRepository
{
    private readonly DapperContext _dapper;

    public QuizRepository(ApplicationDbContext context, DapperContext dapper) : base(context)
    {
        _dapper = dapper;
    }

    private const string SelectQuiz = @"
        SELECT q.Id, q.Title, q.Description, q.TimeLimitMinutes, q.IsPublished,
               (SELECT COUNT(*) FROM Questions WHERE QuizId = q.Id) AS QuestionCount
        FROM Quizzes AS q";

    public async Task<IEnumerable<Quiz>> SearchAsync(string? search = null, bool publishedOnly = false)
    {
        var sql = SelectQuiz + " WHERE 1 = 1";
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(search))
        {
            sql += " AND q.Title LIKE @Search";
            parameters.Add("Search", "%" + search.Trim() + "%");
        }

        if (publishedOnly)
        {
            sql += " AND q.IsPublished = 1";
        }

        sql += " ORDER BY q.Id DESC";

        using var connection = _dapper.CreateConnection();
        return await connection.QueryAsync<Quiz>(sql, parameters);
    }

    // Overrides the generic reads so every quiz comes back with its question count
    public override async Task<IEnumerable<Quiz>> GetAllAsync() => await SearchAsync();

    public override async Task<Quiz?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT q.Id, q.Title, q.Description, q.TimeLimitMinutes, q.IsPublished,
                   (SELECT COUNT(*) FROM Questions WHERE QuizId = q.Id) AS QuestionCount
            FROM Quizzes AS q
            WHERE q.Id = @Id";

        using var connection = _dapper.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Quiz>(sql, new { Id = id });
    }

    public async Task<bool> SetPublishedAsync(int id, bool isPublished)
    {
        using var connection = _dapper.CreateConnection();
        return await connection.ExecuteAsync(
            "UPDATE Quizzes SET IsPublished = @IsPublished WHERE Id = @Id",
            new { Id = id, IsPublished = isPublished }) > 0;
    }
}