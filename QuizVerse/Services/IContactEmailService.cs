using QuizVerse.Models;

namespace QuizVerse.Services;

public interface IContactEmailService
{
    Task SendToAdminAsync(ContactMessage message);
}

// Default: does nothing. Replace it with the SMTP version in Step 9 if you want real emails.
public class NoEmailService : IContactEmailService
{
    public Task SendToAdminAsync(ContactMessage message) => Task.CompletedTask;
}