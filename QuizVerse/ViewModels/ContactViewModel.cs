using System.ComponentModel.DataAnnotations;

namespace QuizVerse.ViewModels;

public class ContactViewModel
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 10, ErrorMessage = "The message must be between 10 and 2000 characters.")]
    public string Message { get; set; } = string.Empty;

    // Honeypot: hidden from people, but bots fill in every box they find
    public string? Website { get; set; }
}