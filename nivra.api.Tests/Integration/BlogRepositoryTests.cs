using backend.Enums;
using backend.Models;
using backend.Repositories;

namespace nivra.api.Tests.Integration;

public class BlogRepositoryTests
{
    private static BlogPost NewPost(
        string title,
        int userId = 1,
        string username = "alice",
        BlogCategory category = BlogCategory.Recipes,
        DateTime? createdAt = null)
    {
        return new BlogPost
        {
            Title = title,
            Content = $"{title} content",
            Category = category,
            UserId = userId,
            Username = username,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
    }

    [Fact]
    public async Task GetAllAsync_ReturnsPostsOrderedByCreatedAtDescending()
    {
        var context = TestDb.Create();
        var repository = new BlogRepo(context);
        var oldest = NewPost("Oldest", createdAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var middle = NewPost("Middle", createdAt: new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));
        var newest = NewPost("Newest", createdAt: new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
        await repository.AddAsync(oldest);
        await repository.AddAsync(newest);
        await repository.AddAsync(middle);

        var posts = await repository.GetAllAsync();

        Assert.Equal(new[] { "Newest", "Middle", "Oldest" }, posts.Select(post => post.Title));
    }

    [Fact]
    public async Task GetUserAsync_FindsExistingUserAndReturnsNullForMissingUser()
    {
        var context = TestDb.Create();
        context.Users.Add(new User
        {
            Id = 4,
            Username = "alice",
            PasswordHash = "hash"
        });
        await context.SaveChangesAsync();
        var repository = new BlogRepo(context);

        var found = await repository.GetUserAsync(4);
        var missing = await repository.GetUserAsync(999);

        Assert.NotNull(found);
        Assert.Equal("alice", found!.Username);
        Assert.Null(missing);
    }

    [Fact]
    public async Task AddAsync_PersistsPost()
    {
        var context = TestDb.Create();
        var repository = new BlogRepo(context);
        var post = NewPost("Persisted", userId: 2, username: "bob", category: BlogCategory.Fitness);

        await repository.AddAsync(post);

        var saved = Assert.Single(context.BlogPosts);
        Assert.True(saved.Id > 0);
        Assert.Equal("Persisted", saved.Title);
        Assert.Equal("Persisted content", saved.Content);
        Assert.Equal(BlogCategory.Fitness, saved.Category);
        Assert.Equal(2, saved.UserId);
        Assert.Equal("bob", saved.Username);
    }

    [Fact]
    public async Task DeleteAsync_DeletesWhenPostIdAndUserIdMatch()
    {
        var context = TestDb.Create();
        var repository = new BlogRepo(context);
        var post = NewPost("Mine", userId: 1);
        var otherPost = NewPost("Someone else's", userId: 2);
        await repository.AddAsync(post);
        await repository.AddAsync(otherPost);

        var deleted = await repository.DeleteAsync(post.Id, 1);

        Assert.True(deleted);
        var remaining = Assert.Single(context.BlogPosts);
        Assert.Equal("Someone else's", remaining.Title);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseForMissingPost()
    {
        var context = TestDb.Create();
        var repository = new BlogRepo(context);
        await repository.AddAsync(NewPost("Existing", userId: 1));

        var deleted = await repository.DeleteAsync(404, 1);

        Assert.False(deleted);
        Assert.Single(context.BlogPosts);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseForWrongUserIdAndKeepsRow()
    {
        var context = TestDb.Create();
        var repository = new BlogRepo(context);
        var post = NewPost("Mine", userId: 1);
        await repository.AddAsync(post);

        var deleted = await repository.DeleteAsync(post.Id, 2);

        Assert.False(deleted);
        var remaining = Assert.Single(context.BlogPosts);
        Assert.Equal(post.Id, remaining.Id);
        Assert.Equal(1, remaining.UserId);
    }
}
