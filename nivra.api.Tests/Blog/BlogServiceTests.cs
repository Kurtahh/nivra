using backend.Enums;
using backend.Interfaces;
using backend.Models;
using backend.Models.Requests;
using backend.Models.Responses;
using backend.Services;
using Moq;

namespace nivra.api.Tests.Blog;

public class BlogServiceTests
{
    private static BlogService CreateService(
        out Mock<IBlogRepo> repository,
        out Mock<ISkinService> skinService)
    {
        repository = new Mock<IBlogRepo>();
        skinService = new Mock<ISkinService>();
        return new BlogService(repository.Object, skinService.Object);
    }

    private static CreateBlogPostRequest NewRequest(
        string title = "Healthy Breakfast",
        string content = "Eat oats with fruit.",
        BlogCategory category = BlogCategory.Recipes,
        int userId = 1)
    {
        return new CreateBlogPostRequest
        {
            Title = title,
            Content = content,
            Category = category,
            UserId = userId
        };
    }

    private static BlogPost NewPost(
        int id,
        int userId = 1,
        string username = "alice",
        string title = "Post",
        string content = "Content",
        BlogCategory category = BlogCategory.Recipes,
        DateTime? createdAt = null)
    {
        return new BlogPost
        {
            Id = id,
            UserId = userId,
            Username = username,
            Title = title,
            Content = content,
            Category = category,
            CreatedAt = createdAt ?? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreatePostAsync_RejectsBlankTitle(string title)
    {
        var service = CreateService(out var repository, out _);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreatePostAsync(NewRequest(title: title)));

        Assert.Equal("Post title cannot be empty.", exception.Message);
        repository.Verify(repo => repo.GetUserAsync(It.IsAny<int>()), Times.Never);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Never);
    }

    [Fact]
    public async Task CreatePostAsync_RejectsNullTitle()
    {
        var service = CreateService(out var repository, out _);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreatePostAsync(NewRequest(title: null!)));

        Assert.Equal("Post title cannot be empty.", exception.Message);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreatePostAsync_RejectsBlankContent(string content)
    {
        var service = CreateService(out var repository, out _);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreatePostAsync(NewRequest(content: content)));

        Assert.Equal("Post cannot be empty.", exception.Message);
        repository.Verify(repo => repo.GetUserAsync(It.IsAny<int>()), Times.Never);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Never);
    }

    [Fact]
    public async Task CreatePostAsync_RejectsNullContent()
    {
        var service = CreateService(out var repository, out _);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreatePostAsync(NewRequest(content: null!)));

        Assert.Equal("Post cannot be empty.", exception.Message);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Never);
    }

    [Fact]
    public async Task CreatePostAsync_RejectsTitleLongerThanOneHundredCharacters()
    {
        var service = CreateService(out var repository, out _);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreatePostAsync(NewRequest(title: new string('a', 101))));

        Assert.Equal("Title cannot exceed 100 characters.", exception.Message);
        repository.Verify(repo => repo.GetUserAsync(It.IsAny<int>()), Times.Never);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Never);
    }

    [Fact]
    public async Task CreatePostAsync_RejectsContentLongerThanTwentyFiveHundredCharacters()
    {
        var service = CreateService(out var repository, out _);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreatePostAsync(NewRequest(content: new string('b', 2501))));

        Assert.Equal("Content cannot exceed 2500 characters.", exception.Message);
        repository.Verify(repo => repo.GetUserAsync(It.IsAny<int>()), Times.Never);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Never);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    [InlineData(999)]
    public async Task CreatePostAsync_RejectsUndefinedCategory(int categoryValue)
    {
        var service = CreateService(out var repository, out _);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreatePostAsync(NewRequest(category: (BlogCategory)categoryValue)));

        Assert.Equal("Invalid blog category.", exception.Message);
        repository.Verify(repo => repo.GetUserAsync(It.IsAny<int>()), Times.Never);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Never);
    }

    [Fact]
    public async Task CreatePostAsync_RejectsUnknownUser()
    {
        var service = CreateService(out var repository, out _);
        repository.Setup(repo => repo.GetUserAsync(99)).ReturnsAsync((User?)null);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreatePostAsync(NewRequest(userId: 99)));

        Assert.Equal("User not found", exception.Message);
        repository.Verify(repo => repo.GetUserAsync(99), Times.Once);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Never);
    }

    [Fact]
    public async Task CreatePostAsync_AddsPostWithUserDetails()
    {
        var service = CreateService(out var repository, out _);
        repository
            .Setup(repo => repo.GetUserAsync(5))
            .ReturnsAsync(new User
            {
                Id = 5,
                Username = "alice",
                PasswordHash = "hash"
            });
        BlogPost? added = null;
        repository
            .Setup(repo => repo.AddAsync(It.IsAny<BlogPost>()))
            .Callback<BlogPost>(post => added = post)
            .Returns(Task.CompletedTask);

        await service.CreatePostAsync(NewRequest(
            title: "Healthy Breakfast",
            content: "Eat oats with fruit.",
            category: BlogCategory.Nutrition,
            userId: 5));

        Assert.NotNull(added);
        Assert.Equal(0, added!.Id);
        Assert.Equal(5, added.UserId);
        Assert.Equal("alice", added.Username);
        Assert.Equal("Healthy Breakfast", added.Title);
        Assert.Equal("Eat oats with fruit.", added.Content);
        Assert.Equal(BlogCategory.Nutrition, added.Category);
        repository.Verify(repo => repo.GetUserAsync(5), Times.Once);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Once);
    }

    [Fact]
    public async Task CreatePostAsync_AcceptsBoundaryLengths()
    {
        var service = CreateService(out var repository, out _);
        repository
            .Setup(repo => repo.GetUserAsync(1))
            .ReturnsAsync(new User { Id = 1, Username = "alice", PasswordHash = "hash" });
        BlogPost? added = null;
        repository
            .Setup(repo => repo.AddAsync(It.IsAny<BlogPost>()))
            .Callback<BlogPost>(post => added = post)
            .Returns(Task.CompletedTask);

        await service.CreatePostAsync(NewRequest(
            title: new string('a', 100),
            content: new string('b', 2500)));

        Assert.NotNull(added);
        Assert.Equal(100, added!.Title.Length);
        Assert.Equal(2500, added.Content.Length);
        repository.Verify(repo => repo.AddAsync(It.IsAny<BlogPost>()), Times.Once);
    }

    [Fact]
    public async Task GetAllPostsAsync_ReturnsEmptyListAndDoesNotLookUpSkins()
    {
        var service = CreateService(out var repository, out var skinService);
        repository.Setup(repo => repo.GetAllAsync()).ReturnsAsync([]);

        var posts = await service.GetAllPostsAsync();

        Assert.Empty(posts);
        skinService.Verify(
            item => item.GetEquippedSkinNameAsync(It.IsAny<long>()),
            Times.Never);
        repository.Verify(repo => repo.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAllPostsAsync_MapsEveryPostAndLooksUpEachUsersSkinOnce()
    {
        var service = CreateService(out var repository, out var skinService);
        var first = NewPost(
            id: 1,
            userId: 1,
            username: "alice",
            title: "First",
            content: "First content",
            category: BlogCategory.Recipes,
            createdAt: new DateTime(2026, 1, 3, 10, 0, 0, DateTimeKind.Utc));
        var second = NewPost(
            id: 2,
            userId: 2,
            username: "bob",
            title: "Second",
            content: "Second content",
            category: BlogCategory.Fitness,
            createdAt: new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc));
        var third = NewPost(
            id: 3,
            userId: 1,
            username: "alice",
            title: "Third",
            content: "Third content",
            category: BlogCategory.Other,
            createdAt: new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc));
        repository.Setup(repo => repo.GetAllAsync()).ReturnsAsync([first, second, third]);
        skinService.Setup(item => item.GetEquippedSkinNameAsync(1)).ReturnsAsync("Explorer");
        skinService.Setup(item => item.GetEquippedSkinNameAsync(2)).ReturnsAsync("Neon");

        var posts = await service.GetAllPostsAsync();

        Assert.Equal(3, posts.Count);
        Assert.Equal(new[] { 1, 2, 3 }, posts.Select(post => post.Id));

        var firstResponse = posts[0];
        Assert.Equal(1, firstResponse.Id);
        Assert.Equal("First", firstResponse.Title);
        Assert.Equal("First content", firstResponse.Content);
        Assert.Equal(BlogCategory.Recipes, firstResponse.Category);
        Assert.Equal(first.CreatedAt, firstResponse.CreatedAt);
        Assert.Equal(1, firstResponse.UserId);
        Assert.Equal("alice", firstResponse.Username);
        Assert.Equal("Explorer", firstResponse.EquippedSkin);

        Assert.Equal("Neon", posts[1].EquippedSkin);
        Assert.Equal("bob", posts[1].Username);
        Assert.Equal(BlogCategory.Fitness, posts[1].Category);
        Assert.Equal("Explorer", posts[2].EquippedSkin);
        Assert.Equal("alice", posts[2].Username);
        Assert.Equal(BlogCategory.Other, posts[2].Category);

        Assert.Equal(new[] { "Explorer", "Neon", "Explorer" }, posts.Select(post => post.EquippedSkin));
        skinService.Verify(item => item.GetEquippedSkinNameAsync(1), Times.Once);
        skinService.Verify(item => item.GetEquippedSkinNameAsync(2), Times.Once);
        skinService.Verify(
            item => item.GetEquippedSkinNameAsync(It.IsAny<long>()),
            Times.Exactly(2));
        repository.Verify(repo => repo.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task DeletePostAsync_ReturnsRepositoryResult()
    {
        var service = CreateService(out var repository, out _);
        repository.Setup(repo => repo.DeleteAsync(7, 1)).ReturnsAsync(true);
        repository.Setup(repo => repo.DeleteAsync(8, 1)).ReturnsAsync(false);

        Assert.True(await service.DeletePostAsync(7, 1));
        Assert.False(await service.DeletePostAsync(8, 1));

        repository.Verify(repo => repo.DeleteAsync(7, 1), Times.Once);
        repository.Verify(repo => repo.DeleteAsync(8, 1), Times.Once);
    }

    [Fact]
    public void Models_ExposeTheirProperties()
    {
        var request = new CreateBlogPostRequest
        {
            Title = "Title",
            Content = "Content",
            Category = BlogCategory.HealthyHabits,
            UserId = 42
        };
        Assert.Equal("Title", request.Title);
        Assert.Equal("Content", request.Content);
        Assert.Equal(BlogCategory.HealthyHabits, request.Category);
        Assert.Equal(42, request.UserId);

        var post = new BlogPost
        {
            Id = 3,
            Title = "Post title",
            Content = "Post content",
            Category = BlogCategory.PersonalExperience,
            CreatedAt = new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc),
            UserId = 7,
            Username = "alice"
        };
        Assert.Equal(3, post.Id);
        Assert.Equal("Post title", post.Title);
        Assert.Equal("Post content", post.Content);
        Assert.Equal(BlogCategory.PersonalExperience, post.Category);
        Assert.Equal(new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc), post.CreatedAt);
        Assert.Equal(7, post.UserId);
        Assert.Equal("alice", post.Username);

        var response = new BlogPostResponse(
            3,
            "Post title",
            "Post content",
            BlogCategory.PersonalExperience,
            post.CreatedAt,
            7,
            "alice",
            "Explorer");
        Assert.Equal(3, response.Id);
        Assert.Equal("Post title", response.Title);
        Assert.Equal("Post content", response.Content);
        Assert.Equal(BlogCategory.PersonalExperience, response.Category);
        Assert.Equal(post.CreatedAt, response.CreatedAt);
        Assert.Equal(7, response.UserId);
        Assert.Equal("alice", response.Username);
        Assert.Equal("Explorer", response.EquippedSkin);
    }
}
