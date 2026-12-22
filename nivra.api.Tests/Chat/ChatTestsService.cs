using backend.Enums;
using backend.Interfaces;
using backend.Models;
using backend.Services;
using Moq;
using ChatMessage = backend.Models.Chat;
using ChatMessageDto = backend.Models.ChatMessageDto;

namespace nivra.api.Tests.Chat;

public class ChatTestsService
{
    private static ChatService CreateService(
        out Mock<IChatRepo> repository,
        out Mock<ISkinService> skinService)
    {
        repository = new Mock<IChatRepo>();
        skinService = new Mock<ISkinService>();
        return new ChatService(repository.Object, skinService.Object);
    }

    private static ChatMessage NewMessage(
        string text = "Hello my health-nuts",
        long userId = 1,
        DateTime? date = null)
    {
        return new ChatMessage
        {
            Message = text,
            UserId = userId,
            DateT = date ?? default
        };
    }

    [Fact]
    public async Task ServiceSavesNewMessageWithServerTime()
    {
        var service = CreateService(out var repository, out _);
        var message = NewMessage(date: new DateTime(2000, 1, 1));
        repository
            .Setup(item => item.AddAsync(message, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SendStatus.Success);

        var value = await service.SendMessageToChatAsync(message, CancellationToken.None);

        Assert.Equal(SendStatus.Success, value);
        Assert.True((DateTime.UtcNow - message.DateT).TotalSeconds < 5);
        repository.Verify(
            item => item.AddAsync(message, CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task ServicePassesRepositoryStatusThrough()
    {
        var service = CreateService(out var repository, out _);
        var message = NewMessage();
        repository
            .Setup(item => item.AddAsync(message, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SendStatus.MessageIsEmpty);

        Assert.Equal(
            SendStatus.MessageIsEmpty,
            await service.SendMessageToChatAsync(message, CancellationToken.None));
    }

    [Fact]
    public async Task ServiceReturnsEmptyListWhenThereIsNoHistory()
    {
        var service = CreateService(out var repository, out var skinService);
        repository.Setup(item => item.GetMessagesAsync(50)).ReturnsAsync([]);

        var messages = await service.GetMessagesAsync();

        Assert.Empty(messages);
        skinService.Verify(
            item => item.GetEquippedSkinNameAsync(It.IsAny<long>()),
            Times.Never);
    }

    [Fact]
    public async Task ServiceUsesFiftyMessagesWhenNoCountIsGiven()
    {
        var service = CreateService(out var repository, out var skinService);
        repository
            .Setup(item => item.GetMessagesAsync(50))
            .ReturnsAsync([new ChatMessageDto(1, DateTime.UtcNow, "hello", 1, "alice", "")]);
        skinService.Setup(item => item.GetEquippedSkinNameAsync(1)).ReturnsAsync("Explorer");

        var messages = await service.GetMessagesAsync();

        Assert.Single(messages);
        Assert.Equal("Explorer", messages[0].equippedSkin);
        repository.Verify(item => item.GetMessagesAsync(50), Times.Once);
    }

    [Fact]
    public async Task ServiceCapsRequestsAboveOneHundredMessages()
    {
        var service = CreateService(out var repository, out _);
        repository.Setup(item => item.GetMessagesAsync(100)).ReturnsAsync([]);

        await service.GetMessagesAsync(1000);

        repository.Verify(item => item.GetMessagesAsync(100), Times.Once);
    }

    [Fact]
    public async Task ServiceRequestsTheExactCountWhenItIsWithinTheLimit()
    {
        var service = CreateService(out var repository, out _);
        repository.Setup(item => item.GetMessagesAsync(2)).ReturnsAsync([]);

        await service.GetMessagesAsync(2);

        repository.Verify(item => item.GetMessagesAsync(2), Times.Once);
    }

    [Fact]
    public async Task ServiceLooksUpEachDistinctUsersSkinOnlyOnce()
    {
        var service = CreateService(out var repository, out var skinService);
        repository
            .Setup(item => item.GetMessagesAsync(50))
            .ReturnsAsync(
            [
                new ChatMessageDto(1, DateTime.UtcNow, "one", 1, "alice", ""),
                new ChatMessageDto(2, DateTime.UtcNow, "two", 1, "alice", ""),
                new ChatMessageDto(3, DateTime.UtcNow, "three", 2, "bob", "")
            ]);
        skinService.Setup(item => item.GetEquippedSkinNameAsync(1)).ReturnsAsync("Explorer");
        skinService.Setup(item => item.GetEquippedSkinNameAsync(2)).ReturnsAsync("Neon");

        var messages = await service.GetMessagesAsync();

        Assert.Equal(new[] { "Explorer", "Explorer", "Neon" }, messages.Select(item => item.equippedSkin));
        skinService.Verify(item => item.GetEquippedSkinNameAsync(1), Times.Once);
        skinService.Verify(item => item.GetEquippedSkinNameAsync(2), Times.Once);
    }
}
