using Microsoft.EntityFrameworkCore;
using QuizVerse.Data;

namespace QuizVerse.Tests;

public static class TestDb
{
    public static ApplicationDbContext CreateContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new ApplicationDbContext(options);
    }
}