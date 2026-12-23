using System.Net;
using System.Net.Http.Json;
using backend.Models;

namespace nivra.api.Tests.Integration;

public class FriendEndpointTests
{
    private static async Task<ApiWebApplicationFactory> CreateFactoryAsync()
    {
        var factory = new ApiWebApplicationFactory();
        await factory.SeedAsync(context =>
        {
            context.Skins.Add(new Skin { Id = 3, Name = "Explorer", Price = 0 });
            context.Users.AddRange(
                new User { Id = 1, Username = "alice", PasswordHash = "hash" },
                new User { Id = 2, Username = "bob", PasswordHash = "hash" },
                new User { Id = 3, Username = "carol", PasswordHash = "hash" });
            return Task.CompletedTask;
        });
        return factory;
    }

    private static Task<HttpResponseMessage> SendRequestAsync(
        HttpClient client,
        int requesterId,
        string addresseeUsername)
    {
        return client.PostAsJsonAsync(
            "/api/Friend/SendRequest",
            new { requesterId, addresseeUsername });
    }

    private static async Task<FriendRelationResponse> GetRelationAsync(
        HttpClient client,
        int userId,
        string otherUsername)
    {
        var response = await client.GetAsync($"/api/Friend/Status/{userId}/{otherUsername}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var relation = await response.Content.ReadFromJsonAsync<FriendRelationResponse>();
        Assert.NotNull(relation);
        return relation!;
    }

    [Fact]
    public async Task FriendLifecycle_RequestAcceptListAndRemove()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        // Send a request from alice to bob.
        var send = await SendRequestAsync(client, 1, "bob");
        Assert.Equal(HttpStatusCode.OK, send.StatusCode);

        // Status shows sent for alice and received for bob.
        var sent = await GetRelationAsync(client, 1, "bob");
        Assert.Equal("sent", sent.Status);
        Assert.NotNull(sent.FriendshipId);
        var friendshipId = sent.FriendshipId!.Value;

        var received = await GetRelationAsync(client, 2, "alice");
        Assert.Equal("received", received.Status);
        Assert.Equal(friendshipId, received.FriendshipId);

        // Requests lists the pending request with the equipped skin.
        var aliceRequests = await client.GetFromJsonAsync<FriendRequestsResponse>("/api/Friend/Requests/1");
        Assert.NotNull(aliceRequests);
        Assert.Empty(aliceRequests!.Incoming);
        var outgoing = Assert.Single(aliceRequests.Outgoing);
        Assert.Equal(friendshipId, outgoing.FriendshipId);
        Assert.Equal(2, outgoing.UserId);
        Assert.Equal("bob", outgoing.Username);
        Assert.Equal("Explorer", outgoing.EquippedSkin);

        var bobRequests = await client.GetFromJsonAsync<FriendRequestsResponse>("/api/Friend/Requests/2");
        Assert.NotNull(bobRequests);
        Assert.Empty(bobRequests!.Outgoing);
        var incoming = Assert.Single(bobRequests.Incoming);
        Assert.Equal(friendshipId, incoming.FriendshipId);
        Assert.Equal(1, incoming.UserId);
        Assert.Equal("alice", incoming.Username);
        Assert.Equal("Explorer", incoming.EquippedSkin);

        // Self relation.
        var self = await GetRelationAsync(client, 1, "alice");
        Assert.Equal("self", self.Status);
        Assert.Null(self.FriendshipId);

        // Bob accepts alice's request.
        var accept = await client.PostAsync($"/api/Friend/Accept/2/{friendshipId}", null);
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        var friendsRelation = await GetRelationAsync(client, 1, "bob");
        Assert.Equal("friends", friendsRelation.Status);
        Assert.Equal(friendshipId, friendsRelation.FriendshipId);

        // Friend list returns bob with his equipped skin.
        var friends = await client.GetFromJsonAsync<List<FriendDto>>("/api/Friend/List/1");
        Assert.NotNull(friends);
        var friend = Assert.Single(friends!);
        Assert.Equal(friendshipId, friend.FriendshipId);
        Assert.Equal(2, friend.UserId);
        Assert.Equal("bob", friend.Username);
        Assert.Equal("Explorer", friend.EquippedSkin);

        // Requests lists no longer include the accepted friendship.
        var afterAccept = await client.GetFromJsonAsync<FriendRequestsResponse>("/api/Friend/Requests/1");
        Assert.NotNull(afterAccept);
        Assert.Empty(afterAccept!.Incoming);
        Assert.Empty(afterAccept.Outgoing);

        // Alice removes the friendship.
        var remove = await client.DeleteAsync($"/api/Friend/Remove/1/{friendshipId}");
        Assert.Equal(HttpStatusCode.OK, remove.StatusCode);

        var none = await GetRelationAsync(client, 1, "bob");
        Assert.Equal("none", none.Status);
        Assert.Null(none.FriendshipId);

        var emptyList = await client.GetFromJsonAsync<List<FriendDto>>("/api/Friend/List/1");
        Assert.NotNull(emptyList);
        Assert.Empty(emptyList!);
    }

    [Fact]
    public async Task SendRequest_UnknownUserReturnsNotFound()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await SendRequestAsync(client, 1, "ghost");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SendRequest_ToSelfReturnsBadRequest()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await SendRequestAsync(client, 1, "alice");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SendRequest_DuplicatePendingReturnsConflict()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var first = await SendRequestAsync(client, 1, "bob");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await SendRequestAsync(client, 1, "bob");

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task SendRequest_AlreadyFriendsReturnsConflict()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await SendRequestAsync(client, 1, "bob")).StatusCode);
        var relation = await GetRelationAsync(client, 1, "bob");
        var accept = await client.PostAsync($"/api/Friend/Accept/2/{relation.FriendshipId}", null);
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);

        var again = await SendRequestAsync(client, 1, "bob");

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task SendRequest_BackToAnIncomingPendingUserAcceptsTheFriendship()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await SendRequestAsync(client, 1, "bob")).StatusCode);

        var back = await SendRequestAsync(client, 2, "alice");

        Assert.Equal(HttpStatusCode.OK, back.StatusCode);
        var relation = await GetRelationAsync(client, 1, "bob");
        Assert.Equal("friends", relation.Status);
    }

    [Fact]
    public async Task Accept_WrongUserReturnsForbidden()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await SendRequestAsync(client, 1, "bob")).StatusCode);
        var relation = await GetRelationAsync(client, 1, "bob");

        var response = await client.PostAsync($"/api/Friend/Accept/1/{relation.FriendshipId}", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Accept_MissingFriendshipReturnsNotFound()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsync("/api/Friend/Accept/2/999", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Remove_MissingFriendshipReturnsNotFound()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.DeleteAsync("/api/Friend/Remove/1/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Remove_UnrelatedUserReturnsForbidden()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await SendRequestAsync(client, 1, "bob")).StatusCode);
        var relation = await GetRelationAsync(client, 1, "bob");

        var response = await client.DeleteAsync($"/api/Friend/Remove/3/{relation.FriendshipId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Status_UnknownUserReturnsNotFound()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/Friend/Status/1/ghost");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Status_NoFriendshipReturnsNone()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var relation = await GetRelationAsync(client, 1, "bob");

        Assert.Equal("none", relation.Status);
        Assert.Null(relation.FriendshipId);
    }
}
