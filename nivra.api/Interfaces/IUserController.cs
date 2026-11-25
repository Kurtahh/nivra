using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Interfaces;

public interface IUserController
{
    Task<IActionResult> CreateUserOnSignUp(User user);
    Task<IActionResult> AuthenticateUser(User user);
    Task<IActionResult> GetTodaySteps(long id);
    Task<IActionResult> GetUserInfo(string username);
}
