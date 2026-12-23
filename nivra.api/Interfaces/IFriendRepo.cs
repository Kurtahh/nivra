using backend.Models;

namespace backend.Interfaces
{
    public interface IFriendRepo
    {
        Task<Friendship?> GetByIdAsync(int friendshipId);
        Task<Friendship?> GetBetweenAsync(int userA, int userB);
        Task<List<FriendRow>> GetFriendsAsync(int userId);
        Task<List<FriendRow>> GetIncomingAsync(int userId);
        Task<List<FriendRow>> GetOutgoingAsync(int userId);
        Task<bool> AddAsync(Friendship friendship);
        Task AcceptAsync(Friendship friendship);
        Task DeleteAsync(Friendship friendship);
    }
}
