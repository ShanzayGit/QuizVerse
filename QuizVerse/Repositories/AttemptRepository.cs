using Dapper;
using QuizVerse.Data;
using QuizVerse.Models;

namespace QuizVerse.Repositories;

public class AttemptRepository : Repository<Attempt>, IAttemptRepository
{
    private readonly DapperContext _dapper;

    public AttemptRepository(ApplicationDbContext context, DapperContext dapper) : base(context)
    {
        _dapper = dapper;
    }

    private const string SelectAttempt = @"
        SELECT a.Id, a.QuizId, a.UserId, a.Score, a.TotalMarks, a.StartTime, a.EndTime,
               q.Title AS QuizTitle, u.FullName AS UserName
        FROM Attempts a
        INNER JOIN Quizzes q ON q.Id = a.QuizId
        INNER JOIN AspNetUsers u ON u.Id = a.UserId";

    // Overrides the generic read so every attempt has the quiz title and user name
    public override async Task<IEnumerable<Attempt>> GetAllAsync()
    {
        using var connection = _dapper.CreateConnection();
        return await connection.QueryAsync<Attempt>(SelectAttempt + " ORDER BY a.EndTime DESC");
    }

    public async Task<IEnumerable<Attempt>> GetByUserAsync(string userId)
    {
        using var connection = _dapper.CreateConnection();
        return await connection.QueryAsync<Attempt>(
            SelectAttempt + " WHERE a.UserId = @UserId ORDER BY a.EndTime DESC",
            new { UserId = userId });
    }

    public async Task<AttemptStats> GetStatsByUserAsync(string userId)
    {
        const string sql = @"
            SELECT COUNT(*) AS TotalAttempts,
                   ISNULL(AVG(Score * 100.0 / NULLIF(TotalMarks, 0)), 0) AS AveragePercentage,
                   ISNULL(MAX(Score * 100.0 / NULLIF(TotalMarks, 0)), 0) AS BestPercentage
            FROM Attempts
            WHERE UserId = @UserId";

        using var connection = _dapper.CreateConnection();
        return await connection.QuerySingleAsync<AttemptStats>(sql, new { UserId = userId });
    }
}