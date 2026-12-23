using backend.Controllers;
using backend.Enums;
using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Friends;

public class FriendControllerTests
{
    public static IEnumerable<object[]> AllResultCases()
    {
        yield return [FriendResult.Success];
        yield return [FriendResult.UserNotFound];
        yield return [FriendResult.FriendshipNotFound];
        yield return [FriendResult.CannotFriendSelf];
        yield return [FriendResult.AlreadyFriends];
        yield return [FriendResult.AlreadyRequested];
        yield return [FriendResult.NotAllowed];
        yield return [(FriendResult)999];
    }

    private static void AssertMappedResult(IActionResult result, FriendResult expected)
    {
        switch (expected)
        {
            case FriendResult.Success:
                Assert.IsType<OkResult>(result);
                break;
            case FriendResult.UserNotFound:
            case FriendResult.FriendshipNotFound:
                var notFound = Assert.IsType<NotFoundObjectResult>(result);
                Assert.Equal(404, notFound.StatusCode);
                break;
            case FriendResult.CannotFriendSelf:
                var badRequest = Assert.IsType<BadRequestObjectResult>(result);
                Assert.Equal(400, badRequest.StatusCode);
                break;
            case FriendResult.AlreadyFriends:
            case FriendResult.AlreadyRequested:
                var conflict = Assert.IsType<ConflictObjectResult>(result);
                Assert.Equal(409, conflict.StatusCode);
                break;
            case FriendResult.NotAllowed:
                var forbidden = Assert.IsType<ObjectResult>(result);
                Assert.Equal(403, forbidden.StatusCode);
                break;
            default:
                var serverError = Assert.IsAssignableFrom<StatusCodeResult>(result);
                Assert.Equal(500, serverError.StatusCode);
                break;
        }
    }

    [Theory]
    [MemberData(nameof(AllResultCases))]
    public async Task SendRequest_MapsEveryResultToTheCorrectHttpResponse(FriendResult serviceResult)
    {
        var service = new Mock<IFriendService>();
        service
            .Setup(item => item.SendRequestAsync(1, "bob"))
            .ReturnsAsync(serviceResult);
        var controller = new FriendController(service.Object);

        var result = await controller.SendRequest(new SendFriendRequestBody(1, "bob"));

        AssertMappedResult(result, serviceResult);
        service.Verify(item => item.SendRequestAsync(1, "bob"), Times.Once);
    }

    [Theory]
    [MemberData(nameof(AllResultCases))]
    public async Task AcceptRequest_MapsEveryResultToTheCorrectHttpResponse(FriendResult serviceResult)
    {
        var service = new Mock<IFriendService>();
        service
            .Setup(item => item.AcceptRequestAsync(2, 5))
            .ReturnsAsync(serviceResult);
        var controller = new FriendController(service.Object);

        var result = await controller.AcceptRequest(2, 5);

        AssertMappedResult(result, serviceResult);
        service.Verify(item => item.AcceptRequestAsync(2, 5), Times.Once);
    }

    [Theory]
    [MemberData(nameof(AllResultCases))]
    public async Task Remove_MapsEveryResultToTheCorrectHttpResponse(FriendResult serviceResult)
    {
        var service = new Mock<IFriendService>();
        service
            .Setup(item => item.RemoveAsync(1, 5))
            .ReturnsAsync(serviceResult);
        var controller = new FriendController(service.Object);

        var result = await controller.Remove(1, 5);

        AssertMappedResult(result, serviceResult);
        service.Verify(item => item.RemoveAsync(1, 5), Times.Once);
    }

    [Fact]
    public async Task GetFriends_ReturnsOkWithTheServiceList()
    {
        var service = new Mock<IFriendService>();
        var friends = new List<FriendDto> { new(10, 2, "bob", "Explorer") };
        service.Setup(item => item.GetFriendsAsync(1)).ReturnsAsync(friends);
        var controller = new FriendController(service.Object);

        var result = await controller.GetFriends(1);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsAssignableFrom<List<FriendDto>>(ok.Value);
        Assert.Same(friends, payload);
        service.Verify(item => item.GetFriendsAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetRequests_ReturnsOkWithTheServiceResponse()
    {
        var service = new Mock<IFriendService>();
        var requests = new FriendRequestsResponse(
            [new FriendDto(11, 3, "carol", "Explorer")],
            [new FriendDto(12, 2, "bob", "Neon")]);
        service.Setup(item => item.GetRequestsAsync(1)).ReturnsAsync(requests);
        var controller = new FriendController(service.Object);

        var result = await controller.GetRequests(1);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<FriendRequestsResponse>(ok.Value);
        Assert.Same(requests, payload);
        service.Verify(item => item.GetRequestsAsync(1), Times.Once);
    }

    [Fact]
    public async Task GetRelation_ReturnsNotFoundWhenTheServiceReturnsNull()
    {
        var service = new Mock<IFriendService>();
        service
            .Setup(item => item.GetRelationAsync(1, "ghost"))
            .ReturnsAsync((FriendRelationResponse?)null);
        var controller = new FriendController(service.Object);

        var result = await controller.GetRelation(1, "ghost");

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal(404, notFound.StatusCode);
        service.Verify(item => item.GetRelationAsync(1, "ghost"), Times.Once);
    }

    [Fact]
    public async Task GetRelation_ReturnsOkWithTheRelation()
    {
        var service = new Mock<IFriendService>();
        var relation = new FriendRelationResponse("friends", 12);
        service.Setup(item => item.GetRelationAsync(1, "bob")).ReturnsAsync(relation);
        var controller = new FriendController(service.Object);

        var result = await controller.GetRelation(1, "bob");

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(relation, ok.Value);
        service.Verify(item => item.GetRelationAsync(1, "bob"), Times.Once);
    }
}
