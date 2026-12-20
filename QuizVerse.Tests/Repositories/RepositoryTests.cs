using QuizVerse.Models;
using QuizVerse.Repositories;
using Xunit;

namespace QuizVerse.Tests;

public class RepositoryTests
{
    // each call builds a fresh repository over the named in-memory database
    private static Repository<Notification> CreateRepo(string db) =>
        new Repository<Notification>(TestDb.CreateContext(db));

    private static Notification Make(string userId, string message, bool isRead = false) =>
        new() { UserId = userId, Message = message, IsRead = isRead };

    [Fact]
    public async Task AddAsync_SavesEntity_AndAssignsAnId()
    {
        // Arrange
        var db = Guid.NewGuid().ToString();
        var repo = CreateRepo(db);

        // Act
        var saved = await repo.AddAsync(Make("user-1", "Hello"));

        // Assert
        Assert.True(saved.Id > 0);
        Assert.Equal(1, await CreateRepo(db).CountAsync());
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsTheEntity_WhenItExists()
    {
        var db = Guid.NewGuid().ToString();
        var saved = await CreateRepo(db).AddAsync(Make("user-1", "Find me"));

        var found = await CreateRepo(db).GetByIdAsync(saved.Id);

        Assert.NotNull(found);
        Assert.Equal("Find me", found!.Message);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenItDoesNotExist()
    {
        var repo = CreateRepo(Guid.NewGuid().ToString());

        var found = await repo.GetByIdAsync(999);

        Assert.Null(found);
    }

    [Fact]
    public async Task FindAsync_ReturnsOnlyTheMatchingRows()
    {
        var db = Guid.NewGuid().ToString();
        var repo = CreateRepo(db);
        await repo.AddAsync(Make("user-1", "A"));
        await repo.AddAsync(Make("user-1", "B"));
        await repo.AddAsync(Make("user-2", "C"));

        var result = (await CreateRepo(db).FindAsync(n => n.UserId == "user-1")).ToList();

        Assert.Equal(2, result.Count);
        Assert.All(result, n => Assert.Equal("user-1", n.UserId));
    }

    [Fact]
    public async Task CountAsync_WithAPredicate_CountsOnlyMatches()
    {
        var db = Guid.NewGuid().ToString();
        var repo = CreateRepo(db);
        await repo.AddAsync(Make("user-1", "Unread"));
        await repo.AddAsync(Make("user-1", "Read", isRead: true));

        var unread = await CreateRepo(db).CountAsync(n => !n.IsRead);

        Assert.Equal(1, unread);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public async Task CountAsync_ReturnsTheNumberOfRows(int rows)
    {
        var db = Guid.NewGuid().ToString();
        var repo = CreateRepo(db);
        for (var i = 0; i < rows; i++)
            await repo.AddAsync(Make("user-1", $"Message {i}"));

        Assert.Equal(rows, await CreateRepo(db).CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_SavesTheChange()
    {
        var db = Guid.NewGuid().ToString();
        var saved = await CreateRepo(db).AddAsync(Make("user-1", "Old"));

        var repo = CreateRepo(db);
        var loaded = await repo.GetByIdAsync(saved.Id);
        loaded!.IsRead = true;
        var updated = await repo.UpdateAsync(loaded);

        Assert.True(updated);
        var reloaded = await CreateRepo(db).GetByIdAsync(saved.Id);
        Assert.True(reloaded!.IsRead);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheRow_AndReturnsTrue()
    {
        var db = Guid.NewGuid().ToString();
        var saved = await CreateRepo(db).AddAsync(Make("user-1", "Delete me"));

        var deleted = await CreateRepo(db).DeleteAsync(saved.Id);

        Assert.True(deleted);
        Assert.Equal(0, await CreateRepo(db).CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenTheRowDoesNotExist()
    {
        var repo = CreateRepo(Guid.NewGuid().ToString());

        var deleted = await repo.DeleteAsync(999);

        Assert.False(deleted);
    }
}