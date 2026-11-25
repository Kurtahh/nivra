using backend.Enums;
using backend.Models;

namespace backend.Interfaces;

public interface IChatRepo
{
    Task<SendStatus> AddAsync(Chat message, CancellationToken stoppingToken);
    Task<List<ChatMessageDto>> GetMessagesAsync(int count);
}
