using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Interfaces
{
    public interface IFriendController
    {
        Task<IActionResult> SendRequest(SendFriendRequestBody body);
        Task<IActionResult> AcceptRequest(int userId, int friendshipId);
        Task<IActionResult> Remove(int userId, int friendshipId);
        Task<IActionResult> GetFriends(int userId);
        Task<IActionResult> GetRequests(int userId);
        Task<IActionResult> GetRelation(int userId, string otherUsername);
    }
}
