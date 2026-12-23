namespace backend.Models;

// What the repository returns: a friendship row joined with the other user's name.
public record FriendRow(int FriendshipId, int UserId, string Username);

// What the API returns to the frontend.
public record FriendDto(int FriendshipId, int UserId, string Username, string EquippedSkin);

public record FriendRequestsResponse(List<FriendDto> Incoming, List<FriendDto> Outgoing);

// Status is one of: "none", "sent", "received", "friends", "self".
public record FriendRelationResponse(string Status, int? FriendshipId);

public record SendFriendRequestBody(int RequesterId, string AddresseeUsername);
