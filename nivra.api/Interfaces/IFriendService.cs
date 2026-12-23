using backend.Enums;
using backend.Models;

namespace backend.Interfaces
{
    public interface IFriendService
    {
        Task<FriendResult> SendRequestAsync(int requesterId, string addresseeUsername);
        Task<FriendResult> AcceptRequestAsync(int userId, int friendshipId);
        Task<FriendResult> RemoveAsync(int userId, int friendshipId);
        Task<List<FriendDto>> GetFriendsAsync(int userId);
        Task<FriendRequestsResponse> GetRequestsAsync(int userId);
        Task<FriendRelationResponse?> GetRelationAsync(int userId, string otherUsername);
    }
}
