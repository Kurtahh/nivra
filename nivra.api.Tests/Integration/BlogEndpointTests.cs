using System.Net;
using System.Net.Http.Json;
using backend.Enums;
using backend.Models;
using backend.Models.Requests;
using backend.Models.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace nivra.api.Tests.Integration;

public class BlogEndpointTests
{
    private static async Task<ApiWebApplicationFactory> CreateFactoryAsync(
        Func<AppDbContext, Task>? seed = null)
    {
        var factory = new ApiWebApplicationFactory();
        await factory.SeedAsync(seed ?? (_ => Task.CompletedTask));
        return factory;
    }

    private static async Task SeedBaseDataAsync(AppDbContext context)
    {
        context.Skins.Add(new Skin { Id = 3, Name = "Explorer", Price = 0 });
        context.Users.AddRange(
            new User { Id = 1, Username = "alice", PasswordHash = "hash" },
            new User { Id = 2, Username = "bob", PasswordHash = "hash" });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task BlogEndpoints_CreateListAndDeletePosts()
    {
        using var factory = await CreateFactoryAsync(SeedBaseDataAsync);
        using var client = factory.CreateClient();

        var createPayload = new CreateBlogPostRequest
        {
            Title = "Morning Run",
            Content = "Ran five kilometers before breakfast.",
            Category = BlogCategory.Fitness,
            UserId = 1
        };
        var create = await client.PostAsJsonAsync("/api/Blog", createPayload);

        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        Assert.Equal("Post created successfully.", await create.Content.ReadAsStringAsync());

        var posts = await client.GetFromJsonAsync<List<BlogPostResponse>>("/api/Blog");
        Assert.NotNull(posts);
        var created = Assert.Single(posts!);
        Assert.True(created.Id > 0);
        Assert.Equal("Morning Run", created.Title);
        Assert.Equal("Ran five kilometers before breakfast.", created.Content);
        Assert.Equal(BlogCategory.Fitness, created.Category);
        Assert.Equal(1, created.UserId);
        Assert.Equal("alice", created.Username);
        Assert.Equal("Explorer", created.EquippedSkin);
        Assert.True(created.CreatedAt > DateTime.UtcNow.AddMinutes(-5));

        var delete = await client.DeleteAsync($"/api/Blog/{created.Id}?userId=1");
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);

        var afterDelete = await client.GetFromJsonAsync<List<BlogPostResponse>>("/api/Blog");
        Assert.NotNull(afterDelete);
        Assert.Empty(afterDelete!);
    }

    [Fact]
    public async Task BlogEndpoints_ListSeededPostsWithSkinsAndOrdering()
    {
        using var factory = await CreateFactoryAsync(async context =>
        {
            await SeedBaseDataAsync(context);
            context.BlogPosts.AddRange(
                new BlogPost
                {
                    Title = "Older",
                    Content = "Older content",
                    Category = BlogCategory.Recipes,
                    UserId = 1,
                    Username = "alice",
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new BlogPost
                {
                    Title = "Newer",
                    Content = "Newer content",
                    Category = BlogCategory.Nutrition,
                    UserId = 2,
                    Username = "bob",
                    CreatedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)
                });
            await context.SaveChangesAsync();
        });
        using var client = factory.CreateClient();

        var posts = await client.GetFromJsonAsync<List<BlogPostResponse>>("/api/Blog");

        Assert.NotNull(posts);
        Assert.Equal(2, posts!.Count);
        Assert.Equal("Newer", posts[0].Title);
        Assert.Equal("bob", posts[0].Username);
        Assert.Equal("Explorer", posts[0].EquippedSkin);
        Assert.Equal("Older", posts[1].Title);
        Assert.Equal("alice", posts[1].Username);
        Assert.Equal("Explorer", posts[1].EquippedSkin);
    }

    [Fact]
    public async Task BlogEndpoints_UseUsersEquippedSkinFromLatestOrder()
    {
        using var factory = await CreateFactoryAsync(async context =>
        {
            await SeedBaseDataAsync(context);
            context.Skins.Add(new Skin { Id = 5, Name = "Neon", Price = 25 });
            context.Orders.AddRange(
                new Order { Id = 1, Name = "equip:1:3", Price = 0 },
                new Order { Id = 2, Name = "equip:1:5", Price = 0 });
            context.BlogPosts.Add(new BlogPost
            {
                Title = "Styled",
                Content = "Content",
                Category = BlogCategory.Other,
                UserId = 1,
                Username = "alice",
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
            await context.SaveChangesAsync();
        });
        using var client = factory.CreateClient();

        var posts = await client.GetFromJsonAsync<List<BlogPostResponse>>("/api/Blog");

        Assert.NotNull(posts);
        var post = Assert.Single(posts!);
        Assert.Equal("Neon", post.EquippedSkin);
    }

    [Fact]
    public async Task DeletePost_ReturnsNotFoundForMissingPostOrWrongUser()
    {
        using var factory = await CreateFactoryAsync(SeedBaseDataAsync);
        using var client = factory.CreateClient();

        var missing = await client.DeleteAsync("/api/Blog/404?userId=1");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(
            "Post not found or you cannot delete it.",
            await missing.Content.ReadAsStringAsync());

        var createPayload = new CreateBlogPostRequest
        {
            Title = "Owned by Alice",
            Content = "Content",
            Category = BlogCategory.PersonalExperience,
            UserId = 1
        };
        var create = await client.PostAsJsonAsync("/api/Blog", createPayload);
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        var posts = await client.GetFromJsonAsync<List<BlogPostResponse>>("/api/Blog");
        var post = Assert.Single(posts!);

        var wrongUser = await client.DeleteAsync($"/api/Blog/{post.Id}?userId=2");
        Assert.Equal(HttpStatusCode.NotFound, wrongUser.StatusCode);

        var stillThere = await client.GetFromJsonAsync<List<BlogPostResponse>>("/api/Blog");
        Assert.Single(stillThere!);
    }

    [Fact]
    public async Task CreatePost_ReturnsBadRequestForBlankTitle()
    {
        using var factory = await CreateFactoryAsync(SeedBaseDataAsync);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Blog",
            new { title = "   ", content = "Some content", category = "Recipes", userId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Post title cannot be empty.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreatePost_ReturnsBadRequestForBlankContent()
    {
        using var factory = await CreateFactoryAsync(SeedBaseDataAsync);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Blog",
            new { title = "Title", content = " ", category = "Recipes", userId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Post cannot be empty.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreatePost_ReturnsBadRequestForInvalidCategory()
    {
        using var factory = await CreateFactoryAsync(SeedBaseDataAsync);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Blog",
            new { title = "Title", content = "Some content", category = 999, userId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Invalid blog category.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreatePost_ReturnsBadRequestForUnknownUser()
    {
        using var factory = await CreateFactoryAsync(SeedBaseDataAsync);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Blog",
            new { title = "Title", content = "Some content", category = "Recipes", userId = 999 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("User not found", await response.Content.ReadAsStringAsync());
    }
}
