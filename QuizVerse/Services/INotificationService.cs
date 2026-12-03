namespace QuizVerse.Services;

public interface INotificationService
{
    Task NotifyUsersAsync(IEnumerable<string> userIds, string message, string? url = null);
    Task NotifyRoleAsync(string role, string message, string? url = null);
}