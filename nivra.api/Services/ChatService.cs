using backend.Enums;
using backend.Interfaces;
using backend.Models;

namespace backend.Services
{
    public class ChatService : IChatService
    {
        private readonly IChatRepo _repository;
        private readonly ISkinService _skinService;

        public ChatService(IChatRepo repository, ISkinService skinService)
        {
            _repository = repository;
            _skinService = skinService;
        }

        public async Task<SendStatus> SendMessageToChatAsync(Chat message, CancellationToken stoppingToken)
        {
            message.DateT = DateTime.UtcNow;
            return await _repository.AddAsync(message, stoppingToken);
        }

        public async Task<List<ChatMessageDto>> GetMessagesAsync(int count = 50)
        {
            if (count > 100)
            {
                count = 100;
            }

            List<ChatMessageDto> messages = await _repository.GetMessagesAsync(count);

            var skins = new Dictionary<long, string>();
            foreach (var userId in messages.Select(m => m.UserId).Distinct())
            {
                skins[userId] = await _skinService.GetEquippedSkinNameAsync(userId);
            }

            return messages
                .Select(m => m with { equippedSkin = skins[m.UserId] })
                .ToList();
        }
    }
}
