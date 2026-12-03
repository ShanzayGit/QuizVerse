namespace QuizVerse.Models;

public class Notification
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Url { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.Now;
    public bool IsRead { get; set; }
}