using backend.Enums;
using backend.Models;

namespace backend.Interfaces;

public interface IChatService
{
    Task<SendStatus> SendMessageToChatAsync(Chat message, CancellationToken stoppingToken);
    Task<List<ChatMessageDto>> GetMessagesAsync(int count = 50);
}
