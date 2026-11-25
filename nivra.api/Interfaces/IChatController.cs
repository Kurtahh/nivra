using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Interfaces;

public interface IChatController
{
    Task<IActionResult> SendUserMessage(Chat chat);
    Task<IActionResult> GetMessages(int? count);
}
