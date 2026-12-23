using System.Diagnostics.Metrics;
using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ChatController(IBackgroundTaskQueue queue, IChatService service, MessageMetrics metrics) : ControllerBase, IChatController
{
    [HttpPost]
    [Route("SendMessage")]
    public async Task<IActionResult> SendUserMessage(Chat chat)
    {
        metrics.MessageSent(); 
        await queue.EnqueueAsync(chat);
        return Accepted(chat);
    }

    [HttpGet]
    [Route("Messages")]
    public async Task<IActionResult> GetMessages([FromQuery] int? count)
    {
        List<ChatMessageDto> messages = [];
        if (count == null)
        {
            messages = await service.GetMessagesAsync();
        }

        if (count != null)
        {
            messages = await service.GetMessagesAsync(count.Value);
        }

        return Ok(messages);
    }
}



public class MessageMetrics
{
    public const string MeterName = "ChatMessages.Api";

    private readonly Counter<long> _messagesSent;

    public MessageMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _messagesSent = meter.CreateCounter<long>(
            "chat.messages.sent", unit: "{message}", description: "Number of messages sent");
    }

    public void MessageSent() => _messagesSent.Add(1);
}