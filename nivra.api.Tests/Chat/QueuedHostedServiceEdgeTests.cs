using System.Diagnostics.CodeAnalysis;
using backend.DataStructures;
using backend.Enums;
using backend.Interfaces;
using backend.Services;
using ChatMessage = backend.Models.Chat;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace nivra.api.Tests.Chat;

public class QueuedHostedServiceEdgeTests
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(5);

    private static Mock<IServiceScopeFactory> CreateScopeFactory(IChatService chatService)
    {
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider
            .Setup(provider => provider.GetService(typeof(IChatService)))
            .Returns(chatService);

        var scope = new Mock<IServiceScope>();
        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);

        var scopeFactory = new Mock<IServiceScopeFactory>();
        scopeFactory.Setup(factory => factory.CreateScope()).Returns(scope.Object);
        return scopeFactory;
    }

    private static async Task<SendStatus> WaitForCancellationAsync(CancellationToken token)
    {
        await Task.Delay(Timeout.Infinite, token);
        return SendStatus.Success;
    }

    [Fact]
    public async Task HostedService_LogsGenericFailureAndContinuesWithTheNextMessage()
    {
        var queue = new BackgroundTaskQueue();
        var badMessage = new ChatMessage { Id = 1, Message = "bad", UserId = 1 };
        var goodMessage = new ChatMessage { Id = 2, Message = "good", UserId = 1 };
        var goodProcessed = new TaskCompletionSource<ChatMessage>(TaskCreationOptions.RunContinuationsAsynchronously);

        var chatService = new Mock<IChatService>();
        chatService
            .Setup(service => service.SendMessageToChatAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()))
            .Returns((ChatMessage message, CancellationToken _) =>
            {
                if (message.Id == badMessage.Id)
                {
                    return Task.FromException<SendStatus>(new InvalidOperationException("boom"));
                }

                goodProcessed.TrySetResult(message);
                return Task.FromResult(SendStatus.Success);
            });

        var logger = new Mock<ILogger<QueuedHostedService>>();
        var hostedService = new QueuedHostedService(
            queue,
            CreateScopeFactory(chatService.Object).Object,
            logger.Object);

        await hostedService.StartAsync(CancellationToken.None);
        try
        {
            await queue.EnqueueAsync(badMessage);
            await queue.EnqueueAsync(goodMessage);

            var completed = await Task.WhenAny(goodProcessed.Task, Task.Delay(TestTimeout));
            Assert.Same(goodProcessed.Task, completed);
            Assert.Same(goodMessage, await goodProcessed.Task);

            chatService.Verify(
                service => service.SendMessageToChatAsync(badMessage, It.IsAny<CancellationToken>()),
                Times.Once);
            chatService.Verify(
                service => service.SendMessageToChatAsync(goodMessage, It.IsAny<CancellationToken>()),
                Times.Once);
            logger.Verify(
                log => log.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.Is<Exception>(exception => exception.Message == "boom"),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
        finally
        {
            await hostedService.StopAsync(CancellationToken.None).WaitAsync(TestTimeout);
            hostedService.Dispose();
        }
    }

    [Fact]
    public async Task HostedService_StopsGracefullyWhenCancelledDuringMessageProcessing()
    {
        var queue = new BackgroundTaskQueue();
        var message = new ChatMessage { Id = 11, Message = "slow", UserId = 1 };
        var processingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var chatService = new Mock<IChatService>();
        chatService
            .Setup(service => service.SendMessageToChatAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()))
            .Returns((ChatMessage _, CancellationToken token) =>
            {
                processingStarted.TrySetResult();
                return WaitForCancellationAsync(token);
            });

        var logger = new Mock<ILogger<QueuedHostedService>>();
        var hostedService = new QueuedHostedService(
            queue,
            CreateScopeFactory(chatService.Object).Object,
            logger.Object);

        await hostedService.StartAsync(CancellationToken.None);
        var stopped = false;
        try
        {
            await queue.EnqueueAsync(message);

            var started = await Task.WhenAny(processingStarted.Task, Task.Delay(TestTimeout));
            Assert.Same(processingStarted.Task, started);

            var stopTask = hostedService.StopAsync(CancellationToken.None);
            await stopTask.WaitAsync(TestTimeout);
            stopped = true;

            Assert.True(stopTask.IsCompletedSuccessfully);
            chatService.Verify(
                service => service.SendMessageToChatAsync(message, It.IsAny<CancellationToken>()),
                Times.Once);
            logger.Verify(
                log => log.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) =>
                        state!.ToString()!.Contains("cancelled during shutdown")),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
        finally
        {
            if (!stopped)
            {
                await hostedService.StopAsync(CancellationToken.None).WaitAsync(TestTimeout);
            }

            hostedService.Dispose();
        }
    }

    [Fact]
    public async Task HostedService_StopsGracefullyWhenCancelledWhileQueueIsEmpty()
    {
        var queue = new SignalingEmptyQueue();
        var chatService = new Mock<IChatService>();
        var logger = new Mock<ILogger<QueuedHostedService>>();
        var hostedService = new QueuedHostedService(
            queue,
            CreateScopeFactory(chatService.Object).Object,
            logger.Object);

        await hostedService.StartAsync(CancellationToken.None);
        var stopped = false;
        try
        {
            var polled = await Task.WhenAny(queue.Polled.Task, Task.Delay(TestTimeout));
            Assert.Same(queue.Polled.Task, polled);

            var stopTask = hostedService.StopAsync(CancellationToken.None);
            await stopTask.WaitAsync(TestTimeout);
            stopped = true;

            Assert.True(stopTask.IsCompletedSuccessfully);
            chatService.Verify(
                service => service.SendMessageToChatAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()),
                Times.Never);
            logger.Verify(
                log => log.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => state!.ToString()!.Contains("Queued hosted service stopped.")),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }
        finally
        {
            if (!stopped)
            {
                await hostedService.StopAsync(CancellationToken.None).WaitAsync(TestTimeout);
            }

            hostedService.Dispose();
        }
    }

    [Fact]
    public async Task HostedService_DoesNotPollQueueWhenStartedWithAlreadyCancelledToken()
    {
        var queue = new SignalingEmptyQueue();
        var chatService = new Mock<IChatService>();
        var hostedService = new QueuedHostedService(
            queue,
            CreateScopeFactory(chatService.Object).Object,
            Mock.Of<ILogger<QueuedHostedService>>());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        try
        {
            await hostedService.StartAsync(cancellation.Token).WaitAsync(TestTimeout);

            Assert.False(queue.Polled.Task.IsCompleted);
            chatService.Verify(
                service => service.SendMessageToChatAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }
        finally
        {
            await hostedService.StopAsync(CancellationToken.None).WaitAsync(TestTimeout);
            hostedService.Dispose();
        }
    }

    private sealed class SignalingEmptyQueue : IBackgroundTaskQueue
    {
        public TaskCompletionSource Polled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ValueTask EnqueueAsync(ChatMessage message)
        {
            throw new NotSupportedException();
        }

        public bool TryDequeue([NotNullWhen(true)] out ChatMessage? message)
        {
            Polled.TrySetResult();
            message = null;
            return false;
        }
    }
}
