using backend.Enums;
using backend.Interfaces;
using backend.Models;
using backend.Services;
using Moq;

namespace nivra.api.Tests.Friends;

public class FriendServiceTests
{
    private static FriendService CreateService(
        out Mock<IFriendRepo> repository,
        out Mock<IUserRepo> userRepository,
        out Mock<ISkinService> skinService)
    {
        repository = new Mock<IFriendRepo>();
        userRepository = new Mock<IUserRepo>();
        skinService = new Mock<ISkinService>();
        return new FriendService(repository.Object, userRepository.Object, skinService.Object);
    }

    private static User NewUser(int id, string username)
    {
        return new User { Id = id, Username = username, PasswordHash = "hash" };
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendRequest_ReturnsUserNotFoundForMissingUsernameWithoutARepoLookup(string? username)
    {
        var service = CreateService(out var repository, out var userRepository, out _);

        var result = await service.SendRequestAsync(1, username!);

        Assert.Equal(FriendResult.UserNotFound, result);
        userRepository.Verify(item => item.GetUserNullableAsync(It.IsAny<string>()), Times.Never);
        repository.Verify(item => item.GetBetweenAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task SendRequest_ReturnsUserNotFoundForUnknownUser()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("ghost")).ReturnsAsync((User?)null);

        var result = await service.SendRequestAsync(1, "ghost");

        Assert.Equal(FriendResult.UserNotFound, result);
        userRepository.Verify(item => item.GetUserNullableAsync("ghost"), Times.Once);
        repository.Verify(item => item.GetBetweenAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        repository.Verify(item => item.AddAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task SendRequest_TrimsTheUsernameBeforeLookingUpTheUser()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync((Friendship?)null);
        repository.Setup(item => item.AddAsync(It.IsAny<Friendship>())).ReturnsAsync(true);

        var result = await service.SendRequestAsync(1, "  bob  ");

        Assert.Equal(FriendResult.Success, result);
        userRepository.Verify(item => item.GetUserNullableAsync("bob"), Times.Once);
    }

    [Fact]
    public async Task SendRequest_CannotAddSelf()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("alice")).ReturnsAsync(NewUser(1, "alice"));

        var result = await service.SendRequestAsync(1, "alice");

        Assert.Equal(FriendResult.CannotFriendSelf, result);
        repository.Verify(item => item.GetBetweenAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        repository.Verify(item => item.AddAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task SendRequest_ReturnsAlreadyFriendsWhenAcceptedFriendshipExists()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync(new Friendship
        {
            Id = 9,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Accepted
        });

        var result = await service.SendRequestAsync(1, "bob");

        Assert.Equal(FriendResult.AlreadyFriends, result);
        repository.Verify(item => item.AcceptAsync(It.IsAny<Friendship>()), Times.Never);
        repository.Verify(item => item.AddAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task SendRequest_AcceptsAnIncomingPendingRequestWhenTheRequesterWasTheAddressee()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        var incoming = new Friendship
        {
            Id = 5,
            RequesterId = 2,
            AddresseeId = 1,
            Status = FriendStatus.Pending
        };
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync(incoming);

        var result = await service.SendRequestAsync(1, "bob");

        Assert.Equal(FriendResult.Success, result);
        repository.Verify(item => item.AcceptAsync(incoming), Times.Once);
        repository.Verify(item => item.AddAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task SendRequest_ReturnsAlreadyRequestedWhenOutgoingPendingRequestExists()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync(new Friendship
        {
            Id = 5,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Pending
        });

        var result = await service.SendRequestAsync(1, "bob");

        Assert.Equal(FriendResult.AlreadyRequested, result);
        repository.Verify(item => item.AcceptAsync(It.IsAny<Friendship>()), Times.Never);
        repository.Verify(item => item.AddAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task SendRequest_CreatesANewPendingFriendshipAndReturnsSuccess()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync((Friendship?)null);
        Friendship? captured = null;
        repository
            .Setup(item => item.AddAsync(It.IsAny<Friendship>()))
            .Callback<Friendship>(friendship => captured = friendship)
            .ReturnsAsync(true);

        var result = await service.SendRequestAsync(1, "bob");

        Assert.Equal(FriendResult.Success, result);
        Assert.NotNull(captured);
        Assert.Equal(1, captured!.RequesterId);
        Assert.Equal(2, captured.AddresseeId);
        Assert.Equal(FriendStatus.Pending, captured.Status);
        repository.Verify(item => item.AddAsync(captured), Times.Once);
    }

    [Fact]
    public async Task SendRequest_ReturnsAlreadyRequestedWhenAddAsyncRefusesTheRow()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync((Friendship?)null);
        repository.Setup(item => item.AddAsync(It.IsAny<Friendship>())).ReturnsAsync(false);

        var result = await service.SendRequestAsync(1, "bob");

        Assert.Equal(FriendResult.AlreadyRequested, result);
    }

    [Fact]
    public async Task AcceptRequest_ReturnsFriendshipNotFoundWhenTheRequestDoesNotExist()
    {
        var service = CreateService(out var repository, out _, out _);
        repository.Setup(item => item.GetByIdAsync(99)).ReturnsAsync((Friendship?)null);

        var result = await service.AcceptRequestAsync(2, 99);

        Assert.Equal(FriendResult.FriendshipNotFound, result);
        repository.Verify(item => item.AcceptAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task AcceptRequest_ReturnsNotAllowedWhenTheRequesterTriesToAccept()
    {
        var service = CreateService(out var repository, out _, out _);
        var friendship = new Friendship
        {
            Id = 4,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Pending
        };
        repository.Setup(item => item.GetByIdAsync(4)).ReturnsAsync(friendship);

        var result = await service.AcceptRequestAsync(1, 4);

        Assert.Equal(FriendResult.NotAllowed, result);
        repository.Verify(item => item.AcceptAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task AcceptRequest_ReturnsNotAllowedWhenAThirdUserTriesToAccept()
    {
        var service = CreateService(out var repository, out _, out _);
        var friendship = new Friendship
        {
            Id = 4,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Pending
        };
        repository.Setup(item => item.GetByIdAsync(4)).ReturnsAsync(friendship);

        var result = await service.AcceptRequestAsync(3, 4);

        Assert.Equal(FriendResult.NotAllowed, result);
        repository.Verify(item => item.AcceptAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task AcceptRequest_ReturnsAlreadyFriendsWhenAlreadyAccepted()
    {
        var service = CreateService(out var repository, out _, out _);
        var friendship = new Friendship
        {
            Id = 4,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Accepted
        };
        repository.Setup(item => item.GetByIdAsync(4)).ReturnsAsync(friendship);

        var result = await service.AcceptRequestAsync(2, 4);

        Assert.Equal(FriendResult.AlreadyFriends, result);
        repository.Verify(item => item.AcceptAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task AcceptRequest_AcceptsAPendingRequestForTheAddressee()
    {
        var service = CreateService(out var repository, out _, out _);
        var friendship = new Friendship
        {
            Id = 4,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Pending
        };
        repository.Setup(item => item.GetByIdAsync(4)).ReturnsAsync(friendship);

        var result = await service.AcceptRequestAsync(2, 4);

        Assert.Equal(FriendResult.Success, result);
        repository.Verify(item => item.AcceptAsync(friendship), Times.Once);
    }

    [Fact]
    public async Task Remove_ReturnsFriendshipNotFoundWhenTheRequestDoesNotExist()
    {
        var service = CreateService(out var repository, out _, out _);
        repository.Setup(item => item.GetByIdAsync(99)).ReturnsAsync((Friendship?)null);

        var result = await service.RemoveAsync(1, 99);

        Assert.Equal(FriendResult.FriendshipNotFound, result);
        repository.Verify(item => item.DeleteAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task Remove_ReturnsNotAllowedForAnUnrelatedUser()
    {
        var service = CreateService(out var repository, out _, out _);
        var friendship = new Friendship
        {
            Id = 4,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Pending
        };
        repository.Setup(item => item.GetByIdAsync(4)).ReturnsAsync(friendship);

        var result = await service.RemoveAsync(3, 4);

        Assert.Equal(FriendResult.NotAllowed, result);
        repository.Verify(item => item.DeleteAsync(It.IsAny<Friendship>()), Times.Never);
    }

    [Fact]
    public async Task Remove_AllowsTheRequesterToDelete()
    {
        var service = CreateService(out var repository, out _, out _);
        var friendship = new Friendship
        {
            Id = 4,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Pending
        };
        repository.Setup(item => item.GetByIdAsync(4)).ReturnsAsync(friendship);

        var result = await service.RemoveAsync(1, 4);

        Assert.Equal(FriendResult.Success, result);
        repository.Verify(item => item.DeleteAsync(friendship), Times.Once);
    }

    [Fact]
    public async Task Remove_AllowsTheAddresseeToDelete()
    {
        var service = CreateService(out var repository, out _, out _);
        var friendship = new Friendship
        {
            Id = 4,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Accepted
        };
        repository.Setup(item => item.GetByIdAsync(4)).ReturnsAsync(friendship);

        var result = await service.RemoveAsync(2, 4);

        Assert.Equal(FriendResult.Success, result);
        repository.Verify(item => item.DeleteAsync(friendship), Times.Once);
    }

    [Fact]
    public async Task GetFriends_MapsRowsToDtosWithEquippedSkins()
    {
        var service = CreateService(out var repository, out _, out var skinService);
        repository
            .Setup(item => item.GetFriendsAsync(1))
            .ReturnsAsync(
            [
                new FriendRow(10, 2, "bob"),
                new FriendRow(11, 3, "carol")
            ]);
        skinService.Setup(item => item.GetEquippedSkinNameAsync(2)).ReturnsAsync("Explorer");
        skinService.Setup(item => item.GetEquippedSkinNameAsync(3)).ReturnsAsync("Neon");

        var friends = await service.GetFriendsAsync(1);

        Assert.Equal(2, friends.Count);
        Assert.Equal(new FriendDto(10, 2, "bob", "Explorer"), friends[0]);
        Assert.Equal(new FriendDto(11, 3, "carol", "Neon"), friends[1]);
        skinService.Verify(item => item.GetEquippedSkinNameAsync(2), Times.Once);
        skinService.Verify(item => item.GetEquippedSkinNameAsync(3), Times.Once);
    }

    [Fact]
    public async Task GetRequests_MapsIncomingAndOutgoingWithSkins()
    {
        var service = CreateService(out var repository, out _, out var skinService);
        repository
            .Setup(item => item.GetIncomingAsync(1))
            .ReturnsAsync([new FriendRow(20, 4, "dave")]);
        repository
            .Setup(item => item.GetOutgoingAsync(1))
            .ReturnsAsync([new FriendRow(21, 2, "bob")]);
        skinService.Setup(item => item.GetEquippedSkinNameAsync(4)).ReturnsAsync("Explorer");
        skinService.Setup(item => item.GetEquippedSkinNameAsync(2)).ReturnsAsync("Neon");

        var requests = await service.GetRequestsAsync(1);

        Assert.NotNull(requests);
        Assert.Equal(new FriendDto(20, 4, "dave", "Explorer"), Assert.Single(requests.Incoming));
        Assert.Equal(new FriendDto(21, 2, "bob", "Neon"), Assert.Single(requests.Outgoing));
    }

    [Fact]
    public async Task GetRelation_ReturnsNullForUnknownOtherUser()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("ghost")).ReturnsAsync((User?)null);

        var relation = await service.GetRelationAsync(1, "ghost");

        Assert.Null(relation);
        repository.Verify(item => item.GetBetweenAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetRelation_ReturnsSelfWithNoFriendshipId()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("alice")).ReturnsAsync(NewUser(1, "alice"));

        var relation = await service.GetRelationAsync(1, "alice");

        Assert.Equal(new FriendRelationResponse("self", null), relation);
        repository.Verify(item => item.GetBetweenAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetRelation_ReturnsNoneWhenNoFriendshipExists()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync((Friendship?)null);

        var relation = await service.GetRelationAsync(1, "bob");

        Assert.Equal(new FriendRelationResponse("none", null), relation);
    }

    [Fact]
    public async Task GetRelation_ReturnsFriendsForAnAcceptedFriendship()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync(new Friendship
        {
            Id = 7,
            RequesterId = 2,
            AddresseeId = 1,
            Status = FriendStatus.Accepted
        });

        var relation = await service.GetRelationAsync(1, "bob");

        Assert.Equal(new FriendRelationResponse("friends", 7), relation);
    }

    [Fact]
    public async Task GetRelation_ReturnsReceivedWhenTheOtherUserSentThePendingRequest()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync(new Friendship
        {
            Id = 8,
            RequesterId = 2,
            AddresseeId = 1,
            Status = FriendStatus.Pending
        });

        var relation = await service.GetRelationAsync(1, "bob");

        Assert.Equal(new FriendRelationResponse("received", 8), relation);
    }

    [Fact]
    public async Task GetRelation_ReturnsSentWhenTheUserSentThePendingRequest()
    {
        var service = CreateService(out var repository, out var userRepository, out _);
        userRepository.Setup(item => item.GetUserNullableAsync("bob")).ReturnsAsync(NewUser(2, "bob"));
        repository.Setup(item => item.GetBetweenAsync(1, 2)).ReturnsAsync(new Friendship
        {
            Id = 9,
            RequesterId = 1,
            AddresseeId = 2,
            Status = FriendStatus.Pending
        });

        var relation = await service.GetRelationAsync(1, "bob");

        Assert.Equal(new FriendRelationResponse("sent", 9), relation);
    }

    [Fact]
    public void FriendModelsAndDtos_ExposeTheirValues()
    {
        var friendship = new Friendship
        {
            Id = 3,
            RequesterId = 1,
            AddresseeId = 2
        };
        Assert.Equal(3, friendship.Id);
        Assert.Equal(1, friendship.RequesterId);
        Assert.Equal(2, friendship.AddresseeId);
        Assert.Equal(FriendStatus.Pending, friendship.Status);
        Assert.NotEqual(default, friendship.CreatedAt);

        var row = new FriendRow(10, 2, "bob");
        Assert.Equal(10, row.FriendshipId);
        Assert.Equal(2, row.UserId);
        Assert.Equal("bob", row.Username);

        var dto = new FriendDto(10, 2, "bob", "Explorer");
        Assert.Equal(10, dto.FriendshipId);
        Assert.Equal(2, dto.UserId);
        Assert.Equal("bob", dto.Username);
        Assert.Equal("Explorer", dto.EquippedSkin);

        var requests = new FriendRequestsResponse([dto], []);
        Assert.Single(requests.Incoming);
        Assert.Empty(requests.Outgoing);

        var relation = new FriendRelationResponse("friends", 10);
        Assert.Equal("friends", relation.Status);
        Assert.Equal(10, relation.FriendshipId);

        var body = new SendFriendRequestBody(1, "bob");
        Assert.Equal(1, body.RequesterId);
        Assert.Equal("bob", body.AddresseeUsername);
    }
}
