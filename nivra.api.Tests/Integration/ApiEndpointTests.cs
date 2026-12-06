using System.Net;
using System.Net.Http.Json;
using backend.Enums;
using backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace nivra.api.Tests.Integration;

public class ApiEndpointTests
{
    private static async Task<ApiWebApplicationFactory> CreateFactoryAsync(
        Func<AppDbContext, Task>? seed = null)
    {
        var factory = new ApiWebApplicationFactory();
        if (seed is not null)
        {
            await factory.SeedAsync(seed);
        }
        else
        {
            await factory.SeedAsync(_ => Task.CompletedTask);
        }

        return factory;
    }

    private static async Task SeedDefaultSkinAsync(AppDbContext context)
    {
        context.Skins.Add(new Skin { Id = 3, Name = "Explorer", Price = 0 });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task HealthTipEndpoint_ReturnsSeededTip()
    {
        using var factory = await CreateFactoryAsync(context =>
        {
            context.HealthTips.Add(new HealthTip(1, "Drink water", TipCategory.Hydration));
            return Task.CompletedTask;
        });
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/HealthTip");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tip = await response.Content.ReadFromJsonAsync<HealthTip>();
        Assert.NotNull(tip);
        Assert.Equal("Drink water", tip.Content);
        Assert.Equal(TipCategory.Hydration, tip.Category);
    }

    [Fact]
    public async Task HealthTipEndpoint_ReturnsNotFoundWhenThereAreNoTips()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/HealthTip");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task StepsEndpoint_PersistsStepsAndReturnsThemFromTheTodayStepsEndpoint()
    {
        using var factory = await CreateFactoryAsync(context => SeedDefaultSkinAsync(context));
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync(
            "/api/Steps",
            new { stepCount = 100, userId = 42 });

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var todaySteps = await client.GetFromJsonAsync<int>("/api/User/TodaySteps/42");
        Assert.Equal(100, todaySteps);
    }

    [Fact]
    public async Task StepsEndpoint_RejectsLowerStepCountWithTheCustomExceptionPayload()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync(
            "/api/Steps",
            new { stepCount = 100, userId = 7 });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await client.PostAsJsonAsync(
            "/api/Steps",
            new { stepCount = 50, userId = 7 });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var payload = await second.Content.ReadFromJsonAsync<StepConflictResponse>();
        Assert.NotNull(payload);
        Assert.Equal("step_count_not_increased", payload.Code);
        Assert.Equal(100, payload.CurrentSteps);
        Assert.Equal(50, payload.SubmittedSteps);
        Assert.Contains("already logged 100 steps", payload.Message);
    }

    [Fact]
    public async Task StepsEndpoint_RejectsNonPositiveCounts()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Steps",
            new { stepCount = 0, userId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SignupAndAuthentication_WorkThroughTheHttpPipeline()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var signup = await client.PostAsJsonAsync(
            "/api/User",
            new { username = "alice", passwordHash = "correct-horse" });

        Assert.Equal(HttpStatusCode.OK, signup.StatusCode);

        var duplicate = await client.PostAsJsonAsync(
            "/api/User",
            new { username = "alice", passwordHash = "another-password" });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var wrongPassword = await client.PostAsJsonAsync(
            "/api/User/Authenticate",
            new { username = "alice", passwordHash = "wrong" });

        Assert.Equal(HttpStatusCode.NotFound, wrongPassword.StatusCode);

        var login = await client.PostAsJsonAsync(
            "/api/User/Authenticate",
            new { username = "alice", passwordHash = "correct-horse" });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginPayload = await login.Content.ReadFromJsonAsync<string[]>();
        Assert.NotNull(loginPayload);
        Assert.Equal("Login successful!", loginPayload[0]);
        Assert.Equal("true", loginPayload[1]);
        Assert.True(int.TryParse(loginPayload[2], out _));
    }

    [Fact]
    public async Task UserProfile_ReturnsStepsAndEquippedSkin()
    {
        using var factory = await CreateFactoryAsync(async context =>
        {
            await SeedDefaultSkinAsync(context);
            context.Users.Add(new User
            {
                Id = 1,
                Username = "alice",
                PasswordHash = "hash",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            });
            context.StepEntries.Add(new StepEntry
            {
                UserId = 1,
                Date = DateOnly.FromDateTime(DateTime.UtcNow),
                StepCount = 321
            });
            await context.SaveChangesAsync();
        });
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/User/Profile/alice");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<backend.Models.Responses.ProfileInfoResponse>();
        Assert.NotNull(profile);
        Assert.Equal(321, profile.stepsToday);
        Assert.Equal(321, profile.stepsThisMonth);
        Assert.Equal("Explorer", profile.equippedSkin);
        Assert.True(profile.accountAge >= 3);
    }

    [Fact]
    public async Task LeaderboardEndpoint_RanksUsersAndUsesUnknownForMissingUsers()
    {
        using var factory = await CreateFactoryAsync(async context =>
        {
            context.Users.AddRange(
                new User { Id = 1, Username = "alice", PasswordHash = "hash" },
                new User { Id = 2, Username = "bob", PasswordHash = "hash" });
            context.StepEntries.AddRange(
                new StepEntry { UserId = 1, Date = DateOnly.FromDateTime(DateTime.UtcNow), StepCount = 1000 },
                new StepEntry { UserId = 2, Date = DateOnly.FromDateTime(DateTime.UtcNow), StepCount = 3000 },
                new StepEntry { UserId = 3, Date = DateOnly.FromDateTime(DateTime.UtcNow), StepCount = 2000 });
            await context.SaveChangesAsync();
        });
        using var client = factory.CreateClient();

        var entries = await client.GetFromJsonAsync<List<LeaderboardEntry>>(
            "/api/Leaderboard?period=AllTime&top=10");

        Assert.NotNull(entries);
        Assert.Equal(3, entries.Count);
        Assert.Equal("bob", entries[0].Username);
        Assert.Equal(3000, entries[0].TotalSteps);
        Assert.Equal(1, entries[0].Rank);
        Assert.Equal("Unknown", entries[1].Username);
        Assert.Equal("alice", entries[2].Username);
    }

    [Fact]
    public async Task ChatEndpoints_QueueAndThenReturnMessages()
    {
        using var factory = await CreateFactoryAsync(async context =>
        {
            await SeedDefaultSkinAsync(context);
            context.Users.Add(new User { Id = 1, Username = "alice", PasswordHash = "hash" });
            await context.SaveChangesAsync();
        });
        using var client = factory.CreateClient();

        var send = await client.PostAsJsonAsync(
            "/api/Chat/SendMessage",
            new { message = "hello from integration", userId = 1 });

        Assert.Equal(HttpStatusCode.Accepted, send.StatusCode);

        List<ChatMessageDto>? messages = null;
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var response = await client.GetAsync("/api/Chat/Messages");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            messages = await response.Content.ReadFromJsonAsync<List<ChatMessageDto>>();
            if (messages is { Count: > 0 })
            {
                break;
            }

            await Task.Delay(100);
        }

        Assert.NotNull(messages);
        var message = Assert.Single(messages);
        Assert.Equal("hello from integration", message.Message);
        Assert.Equal("alice", message.Username);
        Assert.Equal("Explorer", message.equippedSkin);
    }

    [Fact]
    public async Task SkinCrud_WorksThroughTheHttpPipeline()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var create = await client.PostAsJsonAsync(
            "/api/Skin",
            new { name = "Neon", price = 25 });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<Skin>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);

        var fetched = await client.GetFromJsonAsync<Skin>($"/api/Skin/{created.Id}");
        Assert.NotNull(fetched);
        Assert.Equal("Neon", fetched.Name);

        var update = await client.PutAsJsonAsync(
            $"/api/Skin/{created.Id}",
            new { name = "Neon Plus", price = 30 });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<Skin>();
        Assert.NotNull(updated);
        Assert.Equal("Neon Plus", updated.Name);

        var delete = await client.DeleteAsync($"/api/Skin/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var missing = await client.GetAsync($"/api/Skin/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task AccountAndOrderCrud_WorkThroughTheHttpPipeline()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var account = await client.PostAsJsonAsync(
            "/api/Account",
            new { name = "Savings", balance = 100 });
        Assert.Equal(HttpStatusCode.Created, account.StatusCode);
        var createdAccount = await account.Content.ReadFromJsonAsync<Account>();
        Assert.NotNull(createdAccount);

        var accounts = await client.GetFromJsonAsync<List<Account>>("/api/Account");
        Assert.NotNull(accounts);
        Assert.Contains(accounts, item => item.Id == createdAccount.Id);

        var order = await client.PostAsJsonAsync(
            "/api/Order",
            new { name = "Shoes", price = 50 });
        Assert.Equal(HttpStatusCode.Created, order.StatusCode);
        var createdOrder = await order.Content.ReadFromJsonAsync<Order>();
        Assert.NotNull(createdOrder);

        var orders = await client.GetFromJsonAsync<List<Order>>("/api/Order");
        Assert.NotNull(orders);
        Assert.Contains(orders, item => item.Id == createdOrder.Id);

        var deleteOrder = await client.DeleteAsync($"/api/Order/{createdOrder.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteOrder.StatusCode);
    }

    [Fact]
    public async Task InvalidShopValues_ReturnBadRequest()
    {
        using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Skin",
            new { name = " ", price = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed record StepConflictResponse(
        string Code,
        string Message,
        int CurrentSteps,
        int SubmittedSteps);
}
