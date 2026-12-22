using backend.Enums;
using backend.Models;
using backend.Repositories;

namespace nivra.api.Tests.Integration;

public class RepositoryTests
{
    [Fact]
    public async Task HealthTipRepository_AddsAndReturnsTips()
    {
        var context = TestDb.Create();
        var repository = new HealthTipRepo(context);
        var tip = new HealthTip(1, "Drink water", TipCategory.Hydration);

        await repository.AddAsync(tip);

        var saved = Assert.Single(await repository.GetAllAsync());
        Assert.Equal("Drink water", saved.Content);
        Assert.Equal(TipCategory.Hydration, saved.Category);
    }

    [Fact]
    public async Task StepsRepository_UpdatesAndQueriesEntriesAfterDate()
    {
        var context = TestDb.Create();
        var repository = new StepsRepo(context);
        var first = new StepEntry { Date = new DateOnly(2026, 10, 1), StepCount = 100, UserId = 1 };
        await repository.AddAsync(first);
        await repository.AddAsync(new StepEntry { Date = new DateOnly(2026, 10, 2), StepCount = 200, UserId = 1 });
        await repository.AddAsync(new StepEntry { Date = new DateOnly(2026, 10, 3), StepCount = 300, UserId = 1 });
        await repository.AddAsync(new StepEntry { Date = new DateOnly(2026, 10, 3), StepCount = 999, UserId = 2 });

        first.StepCount = 250;
        await repository.UpdateAsync(first);
        var afterDate = await repository.EntriesAfterDateAsync(new DateOnly(2026, 10, 1), 1);

        Assert.Equal(250, (await repository.EntryByDateAsync(new DateOnly(2026, 10, 1), 1))!.StepCount);
        Assert.Equal(new[] { 200, 300 }, afterDate.Select(entry => entry.StepCount));
    }

    [Fact]
    public async Task UserRepository_RejectsDuplicateAndEmptyUsers()
    {
        var context = TestDb.Create();
        var repository = new UserRepo(context);
        var user = new User { Username = "alice", PasswordHash = "hash" };

        Assert.Equal(Status.Success, await repository.AddAsync(user));
        Assert.Equal(Status.Failure, await repository.AddAsync(user));
        Assert.Equal(
            Status.Failure,
            await repository.AddAsync(new User { Username = "", PasswordHash = "hash" }));
        Assert.Equal(
            Status.Failure,
            await repository.AddAsync(new User { Username = "bob", PasswordHash = "" }));
        Assert.Single(context.Users);
    }

    [Fact]
    public async Task LeaderboardRepository_IgnoresOldEntriesAndLimitsResults()
    {
        var context = TestDb.Create();
        context.Users.AddRange(
            new User { Id = 1, Username = "alice", PasswordHash = "hash" },
            new User { Id = 2, Username = "bob", PasswordHash = "hash" });
        context.StepEntries.AddRange(
            new StepEntry { UserId = 1, Date = new DateOnly(2026, 10, 1), StepCount = 1000 },
            new StepEntry { UserId = 2, Date = new DateOnly(2026, 10, 2), StepCount = 3000 },
            new StepEntry { UserId = 2, Date = new DateOnly(2026, 9, 1), StepCount = 9999 });
        await context.SaveChangesAsync();
        var repository = new LeaderboardRepo(context);

        var entries = await repository.GetTopWalkersAsync(new DateOnly(2026, 10, 2), 1);

        var entry = Assert.Single(entries);
        Assert.Equal("bob", entry.Username);
        Assert.Equal(3000, entry.TotalSteps);
        Assert.Equal(1, entry.Rank);
    }

    [Fact]
    public async Task ShopRepository_ReturnsTheLatestEntityMatchingAPrefix()
    {
        var context = TestDb.Create();
        var repository = new ShopRepository<Order>(context);
        await repository.AddAsync(new Order { Id = 1, Name = "equip:1:3", Price = 0 });
        await repository.AddAsync(new Order { Id = 2, Name = "equip:1:7", Price = 0 });

        var latest = await repository.GetByPrefixAsync("equip:1:");

        Assert.NotNull(latest);
        Assert.Equal("equip:1:7", latest.Name);
    }
}
