using backend.Enums;
using backend.Interfaces;
using backend.Models;

namespace backend.Services
{
    public class FriendService : IFriendService
    {
        private readonly IFriendRepo _repository;
        private readonly IUserRepo _userRepository;
        private readonly ISkinService _skinService;

        public FriendService(IFriendRepo repository, IUserRepo userRepository, ISkinService skinService)
        {
            _repository = repository;
            _userRepository = userRepository;
            _skinService = skinService;
        }

        public async Task<FriendResult> SendRequestAsync(int requesterId, string addresseeUsername)
        {
            if (string.IsNullOrWhiteSpace(addresseeUsername))
            {
                return FriendResult.UserNotFound;
            }

            User? addressee = await _userRepository.GetUserNullableAsync(addresseeUsername.Trim());
            if (addressee is null)
            {
                return FriendResult.UserNotFound;
            }

            if (addressee.Id == requesterId)
            {
                return FriendResult.CannotFriendSelf;
            }

            Friendship? existing = await _repository.GetBetweenAsync(requesterId, addressee.Id);
            if (existing is not null)
            {
                if (existing.Status == FriendStatus.Accepted)
                {
                    return FriendResult.AlreadyFriends;
                }

                // They already asked us: sending a request back means "yes".
                if (existing.AddresseeId == requesterId)
                {
                    await _repository.AcceptAsync(existing);
                    return FriendResult.Success;
                }

                return FriendResult.AlreadyRequested;
            }

            Friendship friendship = new Friendship
            {
                RequesterId = requesterId,
                AddresseeId = addressee.Id
            };

            return await _repository.AddAsync(friendship)
                ? FriendResult.Success
                : FriendResult.AlreadyRequested;
        }

        public async Task<FriendResult> AcceptRequestAsync(int userId, int friendshipId)
        {
            Friendship? friendship = await _repository.GetByIdAsync(friendshipId);
            if (friendship is null)
            {
                return FriendResult.FriendshipNotFound;
            }

            // Only the person who received the request may accept it.
            if (friendship.AddresseeId != userId)
            {
                return FriendResult.NotAllowed;
            }

            if (friendship.Status == FriendStatus.Accepted)
            {
                return FriendResult.AlreadyFriends;
            }

            await _repository.AcceptAsync(friendship);
            return FriendResult.Success;
        }

        // Decline, cancel and unfriend are all the same thing: delete the row.
        public async Task<FriendResult> RemoveAsync(int userId, int friendshipId)
        {
            Friendship? friendship = await _repository.GetByIdAsync(friendshipId);
            if (friendship is null)
            {
                return FriendResult.FriendshipNotFound;
            }

            if (friendship.RequesterId != userId && friendship.AddresseeId != userId)
            {
                return FriendResult.NotAllowed;
            }

            await _repository.DeleteAsync(friendship);
            return FriendResult.Success;
        }

        public async Task<List<FriendDto>> GetFriendsAsync(int userId)
        {
            return await ToDtosAsync(await _repository.GetFriendsAsync(userId));
        }

        public async Task<FriendRequestsResponse> GetRequestsAsync(int userId)
        {
            List<FriendDto> incoming = await ToDtosAsync(await _repository.GetIncomingAsync(userId));
            List<FriendDto> outgoing = await ToDtosAsync(await _repository.GetOutgoingAsync(userId));
            return new FriendRequestsResponse(incoming, outgoing);
        }

        public async Task<FriendRelationResponse?> GetRelationAsync(int userId, string otherUsername)
        {
            User? other = await _userRepository.GetUserNullableAsync(otherUsername);
            if (other is null)
            {
                return null;
            }

            if (other.Id == userId)
            {
                return new FriendRelationResponse("self", null);
            }

            Friendship? friendship = await _repository.GetBetweenAsync(userId, other.Id);
            if (friendship is null)
            {
                return new FriendRelationResponse("none", null);
            }

            if (friendship.Status == FriendStatus.Accepted)
            {
                return new FriendRelationResponse("friends", friendship.Id);
            }

            string status = friendship.AddresseeId == userId ? "received" : "sent";
            return new FriendRelationResponse(status, friendship.Id);
        }

        private async Task<List<FriendDto>> ToDtosAsync(List<FriendRow> rows)
        {
            List<FriendDto> result = [];
            foreach (FriendRow row in rows)
            {
                string skin = await _skinService.GetEquippedSkinNameAsync(row.UserId);
                result.Add(new FriendDto(row.FriendshipId, row.UserId, row.Username, skin));
            }

            return result;
        }
    }
}
