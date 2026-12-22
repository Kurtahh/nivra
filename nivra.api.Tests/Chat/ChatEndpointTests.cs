using backend.Controllers;
using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ChatMessage = backend.Models.Chat;
using ChatMessageDto = backend.Models.ChatMessageDto;

namespace nivra.api.Tests.Chat;

public class ChatEndpointTests
{
    private static ChatMessage ValidMessage(long userId = 1)
    {
        return new ChatMessage
        {
            Message = "Hello my health-nuts",
            UserId = userId,
            DateT = default
        };
    }

    [Fact]
    public async Task SendMessage_ReturnsAccepted_WhenMessageIsValid()
    {
        var queue = new Mock<IBackgroundTaskQueue>();
        queue
            .Setup(item => item.EnqueueAsync(It.IsAny<ChatMessage>()))
            .Returns(ValueTask.CompletedTask);
        var controller = new ChatController(queue.Object, new Mock<IChatService>().Object);

        var result = await controller.SendUserMessage(ValidMessage());

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.Equal(202, accepted.StatusCode);
    }

    [Fact]
    public async Task SendMessage_EnqueuesTheMessageForBackgroundProcessing()
    {
        var queue = new Mock<IBackgroundTaskQueue>();
        queue
            .Setup(item => item.EnqueueAsync(It.IsAny<ChatMessage>()))
            .Returns(ValueTask.CompletedTask);
        var service = new Mock<IChatService>();
        var controller = new ChatController(queue.Object, service.Object);
        var message = ValidMessage(userId: 42);

        await controller.SendUserMessage(message);

        queue.Verify(item => item.EnqueueAsync(message), Times.Once);
        service.Verify(
            item => item.SendMessageToChatAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SendMessage_DefersValidationToTheBackgroundWorker()
    {
        var queue = new Mock<IBackgroundTaskQueue>();
        queue
            .Setup(item => item.EnqueueAsync(It.IsAny<ChatMessage>()))
            .Returns(ValueTask.CompletedTask);
        var controller = new ChatController(queue.Object, new Mock<IChatService>().Object);
        var message = ValidMessage();
        message.Message = "";

        var result = await controller.SendUserMessage(message);

        Assert.IsType<AcceptedResult>(result);
        queue.Verify(item => item.EnqueueAsync(message), Times.Once);
    }

    [Fact]
    public async Task GetMessages_UsesTheDefaultWindowWhenCountIsOmitted()
    {
        var expected = new List<ChatMessageDto>
        {
            new(1, DateTime.UtcNow, "hello", 1, "alice", "Explorer")
        };
        var service = new Mock<IChatService>();
        service.Setup(item => item.GetMessagesAsync(50)).ReturnsAsync(expected);
        var controller = new ChatController(new Mock<IBackgroundTaskQueue>().Object, service.Object);

        var result = await controller.GetMessages(null);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(expected, ok.Value);
        service.Verify(item => item.GetMessagesAsync(50), Times.Once);
    }

    [Fact]
    public async Task GetMessages_ReturnsRequestedNumberOfMessages()
    {
        var expected = new List<ChatMessageDto>
        {
            new(2, DateTime.UtcNow, "newer", 1, "alice", "Explorer")
        };
        var service = new Mock<IChatService>();
        service.Setup(item => item.GetMessagesAsync(2)).ReturnsAsync(expected);
        var controller = new ChatController(new Mock<IBackgroundTaskQueue>().Object, service.Object);

        var result = await controller.GetMessages(2);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(expected, ok.Value);
        service.Verify(item => item.GetMessagesAsync(2), Times.Once);
    }
}
