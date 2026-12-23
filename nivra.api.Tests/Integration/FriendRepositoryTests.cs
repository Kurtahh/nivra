using backend.Models;
using backend.Repositories;
using Microsoft.EntityFrameworkCore;

namespace nivra.api.Tests.Integration;

public class FriendRepositoryTests
{
    private static void SeedUsers(AppDbContext context)
    {
        context.Users.AddRange(
            new User { Id = 1, Username = "alice", PasswordHash = "hash" },
            new User { Id = 2, Username = "bob", PasswordHash = "hash" },
            new User { Id = 3, Username = "carol", PasswordHash = "hash" },
            new User { Id = 4, Username = "dave", PasswordHash = "hash" });
    }

    [Fact]
    public async Task GetById_ReturnsTheFriendshipOrNull()
    {
        var context = TestDb.Create();
        context.Friendships.Add(new Friendship { Id = 3, RequesterId = 1, AddresseeId = 2 });
        await context.SaveChangesAsync();
        var repository = new FriendRepo(context);

        var found = await repository.GetByIdAsync(3);
        var missing = await repository.GetByIdAsync(404);

        Assert.NotNull(found);
        Assert.Equal(1, found!.RequesterId);
        Assert.Equal(2, found.AddresseeId);
        Assert.Null(missing);
    }

    [Fact]
    public async Task GetBetween_FindsTheFriendshipInEitherDirectionAndNullWhenMissing()
    {
        var context = TestDb.Create();
        context.Friendships.AddRange(
            new Friendship { Id = 1, RequesterId = 1, AddresseeId = 2 },
            new Friendship { Id = 2, RequesterId = 3, AddresseeId = 4 });
        await context.SaveChangesAsync();
        var repository = new FriendRepo(context);

        var forward = await repository.GetBetweenAsync(1, 2);
        var reverse = await repository.GetBetweenAsync(2, 1);
        var missingSamePair = await repository.GetBetweenAsync(1, 3);

        Assert.NotNull(forward);
        Assert.Equal(1, forward!.Id);
        Assert.NotNull(reverse);
        Assert.Equal(1, reverse!.Id);
        Assert.Null(missingSamePair);
    }

    [Fact]
    public async Task GetFriends_ReturnsOnlyAcceptedFriendshipsForTheUserOrderedByUsername()
    {
        var context = TestDb.Create();
        SeedUsers(context);
        context.Friendships.AddRange(
            // alice (1) and bob (2), accepted: requester is the user
            new Friendship { Id = 1, RequesterId = 1, AddresseeId = 2, Status = FriendStatus.Accepted },
            // carol (3) and alice (1), accepted: requester is the friend
            new Friendship { Id = 2, RequesterId = 3, AddresseeId = 1, Status = FriendStatus.Accepted },
            // bob (2) and dave (4), unrelated accepted friendship
            new Friendship { Id = 3, RequesterId = 2, AddresseeId = 4, Status = FriendStatus.Accepted },
            // alice (1) and dave (4), pending: must be ignored
            new Friendship { Id = 4, RequesterId = 1, AddresseeId = 4, Status = FriendStatus.Pending },
            // bob (2) and carol (3), pending: must be ignored
            new Friendship { Id = 5, RequesterId = 2, AddresseeId = 3, Status = FriendStatus.Pending });
        await context.SaveChangesAsync();
        var repository = new FriendRepo(context);

        var friends = await repository.GetFriendsAsync(1);

        Assert.Equal(2, friends.Count);
        Assert.Equal(new FriendRow(1, 2, "bob"), friends[0]);
        Assert.Equal(new FriendRow(2, 3, "carol"), friends[1]);
    }

    [Fact]
    public async Task GetIncoming_ReturnsPendingRequestsAddressedToTheUserOrderedByRequesterUsername()
    {
        var context = TestDb.Create();
        SeedUsers(context);
        context.Friendships.AddRange(
            // dave (4) -> alice (1)
            new Friendship { Id = 1, RequesterId = 4, AddresseeId = 1, Status = FriendStatus.Pending },
            // bob (2) -> alice (1)
            new Friendship { Id = 2, RequesterId = 2, AddresseeId = 1, Status = FriendStatus.Pending },
            // carol (3) -> bob (2): different addressee
            new Friendship { Id = 3, RequesterId = 3, AddresseeId = 2, Status = FriendStatus.Pending },
            // dave (4) -> alice (1) accepted: not pending
            new Friendship { Id = 4, RequesterId = 4, AddresseeId = 1, Status = FriendStatus.Accepted });
        await context.SaveChangesAsync();
        var repository = new FriendRepo(context);

        var incoming = await repository.GetIncomingAsync(1);

        Assert.Equal(2, incoming.Count);
        Assert.Equal(new FriendRow(2, 2, "bob"), incoming[0]);
        Assert.Equal(new FriendRow(1, 4, "dave"), incoming[1]);
    }

    [Fact]
    public async Task GetOutgoing_ReturnsPendingRequestsSentByTheUserOrderedByAddresseeUsername()
    {
        var context = TestDb.Create();
        SeedUsers(context);
        context.Friendships.AddRange(
            // alice (1) -> dave (4)
            new Friendship { Id = 1, RequesterId = 1, AddresseeId = 4, Status = FriendStatus.Pending },
            // alice (1) -> carol (3)
            new Friendship { Id = 2, RequesterId = 1, AddresseeId = 3, Status = FriendStatus.Pending },
            // bob (2) -> dave (4): different requester
            new Friendship { Id = 3, RequesterId = 2, AddresseeId = 4, Status = FriendStatus.Pending },
            // alice (1) -> bob (2) accepted: not pending
            new Friendship { Id = 4, RequesterId = 1, AddresseeId = 2, Status = FriendStatus.Accepted });
        await context.SaveChangesAsync();
        var repository = new FriendRepo(context);

        var outgoing = await repository.GetOutgoingAsync(1);

        Assert.Equal(2, outgoing.Count);
        Assert.Equal(new FriendRow(2, 3, "carol"), outgoing[0]);
        Assert.Equal(new FriendRow(1, 4, "dave"), outgoing[1]);
    }

    [Fact]
    public async Task Add_PersistsTheFriendshipAndReturnsTrue()
    {
        var context = TestDb.Create();
        var repository = new FriendRepo(context);
        var friendship = new Friendship { RequesterId = 1, AddresseeId = 2 };

        var added = await repository.AddAsync(friendship);

        Assert.True(added);
        Assert.True(friendship.Id > 0);
        var saved = Assert.Single(context.Friendships.AsNoTracking());
        Assert.Equal(friendship.Id, saved.Id);
        Assert.Equal(1, saved.RequesterId);
        Assert.Equal(2, saved.AddresseeId);
        Assert.Equal(FriendStatus.Pending, saved.Status);
    }

    [Fact]
    public async Task Accept_SetsStatusAcceptedAndPersistsIt()
    {
        var context = TestDb.Create();
        var friendship = new Friendship { RequesterId = 1, AddresseeId = 2 };
        context.Friendships.Add(friendship);
        await context.SaveChangesAsync();
        var repository = new FriendRepo(context);

        await repository.AcceptAsync(friendship);

        Assert.Equal(FriendStatus.Accepted, friendship.Status);
        var persisted = await context.Friendships.AsNoTracking().SingleAsync(item => item.Id == friendship.Id);
        Assert.Equal(FriendStatus.Accepted, persisted.Status);
    }

    [Fact]
    public async Task Delete_RemovesTheFriendship()
    {
        var context = TestDb.Create();
        var friendship = new Friendship { RequesterId = 1, AddresseeId = 2 };
        context.Friendships.Add(friendship);
        await context.SaveChangesAsync();
        var repository = new FriendRepo(context);

        await repository.DeleteAsync(friendship);

        Assert.Null(await repository.GetByIdAsync(friendship.Id));
        Assert.Empty(context.Friendships.AsNoTracking());
    }

    [Fact]
    public async Task Add_ReturnsFalseAndDetachesTheRowWhenTheDatabaseRejectsIt()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var context = new ThrowingSaveChangesContext(options);
        var repository = new FriendRepo(context);
        var friendship = new Friendship { RequesterId = 1, AddresseeId = 2 };

        var added = await repository.AddAsync(friendship);

        Assert.False(added);
        Assert.Equal(EntityState.Detached, context.Entry(friendship).State);
    }

    private sealed class ThrowingSaveChangesContext(DbContextOptions<AppDbContext> options)
        : AppDbContext(options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => throw new DbUpdateException("Unique pair constraint violated.");
    }
}
