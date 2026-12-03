using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace QuizVerse.Hubs;

[Authorize]
public class NotificationHub : Hub
{
}