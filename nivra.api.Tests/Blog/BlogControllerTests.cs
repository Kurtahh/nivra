using backend.Controllers;
using backend.Enums;
using backend.Interfaces;
using backend.Models.Requests;
using backend.Models.Responses;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Blog;

public class BlogControllerTests
{
    private static CreateBlogPostRequest NewRequest()
    {
        return new CreateBlogPostRequest
        {
            Title = "Healthy Breakfast",
            Content = "Eat oats with fruit.",
            Category = BlogCategory.Recipes,
            UserId = 1
        };
    }

    [Fact]
    public async Task GetAllPosts_ReturnsOkWithServicePosts()
    {
        var service = new Mock<IBlogService>();
        var expected = new List<BlogPostResponse>
        {
            new(
                1,
                "First",
                "Content",
                BlogCategory.Recipes,
                new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                1,
                "alice",
                "Explorer"),
            new(
                2,
                "Second",
                "More content",
                BlogCategory.Fitness,
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                2,
                "bob",
                "Neon")
        };
        service.Setup(item => item.GetAllPostsAsync()).ReturnsAsync(expected);
        var controller = new BlogController(service.Object);

        var result = await controller.GetAllPosts();

        var ok = Assert.IsType<OkObjectResult>(result);
        var posts = Assert.IsAssignableFrom<IEnumerable<BlogPostResponse>>(ok.Value);
        Assert.Equal(expected, posts);
        service.Verify(item => item.GetAllPostsAsync(), Times.Once);
    }

    [Fact]
    public async Task CreatePost_ReturnsOkWhenServiceSucceeds()
    {
        var service = new Mock<IBlogService>();
        service
            .Setup(item => item.CreatePostAsync(It.IsAny<CreateBlogPostRequest>()))
            .Returns(Task.CompletedTask);
        var controller = new BlogController(service.Object);
        var request = NewRequest();

        var result = await controller.CreatePost(request);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Post created successfully.", ok.Value);
        service.Verify(item => item.CreatePostAsync(request), Times.Once);
    }

    [Fact]
    public async Task CreatePost_ReturnsBadRequestWithMessageWhenServiceThrows()
    {
        var service = new Mock<IBlogService>();
        service
            .Setup(item => item.CreatePostAsync(It.IsAny<CreateBlogPostRequest>()))
            .ThrowsAsync(new ArgumentException("Post title cannot be empty."));
        var controller = new BlogController(service.Object);
        var request = NewRequest();

        var result = await controller.CreatePost(request);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Post title cannot be empty.", badRequest.Value);
        service.Verify(item => item.CreatePostAsync(request), Times.Once);
    }

    [Fact]
    public async Task DeletePost_ReturnsOkWhenDeleted()
    {
        var service = new Mock<IBlogService>();
        service.Setup(item => item.DeletePostAsync(5, 3)).ReturnsAsync(true);
        var controller = new BlogController(service.Object);

        var result = await controller.DeletePost(5, 3);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Post deleted successfully.", ok.Value);
        service.Verify(item => item.DeletePostAsync(5, 3), Times.Once);
    }

    [Fact]
    public async Task DeletePost_ReturnsNotFoundWhenNotDeleted()
    {
        var service = new Mock<IBlogService>();
        service.Setup(item => item.DeletePostAsync(9, 4)).ReturnsAsync(false);
        var controller = new BlogController(service.Object);

        var result = await controller.DeletePost(9, 4);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Post not found or you cannot delete it.", notFound.Value);
        service.Verify(item => item.DeletePostAsync(9, 4), Times.Once);
    }
}
