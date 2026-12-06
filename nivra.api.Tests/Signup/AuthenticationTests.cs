using backend.Controllers;
using backend.Enums;
using backend.Interfaces;
using backend.Models;
using backend.Models.Responses;
using backend.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Signup;

public class AuthenticationTests
{
    private static User NewUser(string username = "vincent", string password = "secret")
    {
        return new User { Username = username, PasswordHash = password };
    }

    private static (UserService Service, Mock<IUserRepo> Repository, Mock<IStepsRepo> Steps, Mock<ISkinService> Skins)
        CreateService()
    {
        var repository = new Mock<IUserRepo>();
        var steps = new Mock<IStepsRepo>();
        var skins = new Mock<ISkinService>();
        return (new UserService(repository.Object, steps.Object, skins.Object), repository, steps, skins);
    }

    private static UserController CreateController(
        Mock<IUserService>? service = null,
        Mock<IStepsService>? stepsService = null)
    {
        return new UserController(
            (service ?? new Mock<IUserService>()).Object,
            (stepsService ?? new Mock<IStepsService>()).Object);
    }

    [Fact]
    public async Task SignUp_HashesThePasswordBeforeCallingTheRepository()
    {
        var (service, repository, _, _) = CreateService();
        User? savedUser = null;
        repository
            .Setup(item => item.AddAsync(It.IsAny<User>()))
            .Callback<User>(user => savedUser = user)
            .ReturnsAsync(Status.Success);

        var status = await service.SignUpUserAsync(NewUser());

        Assert.Equal(Status.Success, status);
        Assert.NotNull(savedUser);
        Assert.NotEqual("secret", savedUser.PasswordHash);
        repository.Verify(item => item.AddAsync(It.IsAny<User>()), Times.Once);
    }

    [Fact]
    public async Task CheckPassword_ReturnsTrueForTheCorrectPassword()
    {
        var (service, _, _, _) = CreateService();
        var databaseUser = NewUser("vincent", "correct");
        databaseUser.PasswordHash = new PasswordHasher<User>()
            .HashPassword(databaseUser, "correct");

        Assert.True(await service.CheckPasswordAsync(NewUser(password: "correct"), databaseUser));
    }

    [Fact]
    public async Task CheckPassword_ReturnsFalseForAWrongPassword()
    {
        var (service, _, _, _) = CreateService();
        var databaseUser = NewUser("vincent", "correct");
        databaseUser.PasswordHash = new PasswordHasher<User>()
            .HashPassword(databaseUser, "correct");

        Assert.False(await service.CheckPasswordAsync(NewUser(password: "wrong"), databaseUser));
    }

    [Fact]
    public async Task CheckIfUsernameExists_ReturnsTheRepositoryUserOrNull()
    {
        var (service, repository, _, _) = CreateService();
        repository
            .Setup(item => item.GetUserNullableAsync("alice"))
            .ReturnsAsync(NewUser("alice"));
        repository
            .Setup(item => item.GetUserNullableAsync("nobody"))
            .ReturnsAsync((User?)null);

        Assert.NotNull(await service.CheckIfUsernameExistsAsync("alice"));
        Assert.Null(await service.CheckIfUsernameExistsAsync("nobody"));
    }

    [Fact]
    public async Task GetUserByName_ReturnsTheRepositoryUserOrNull()
    {
        var (service, repository, _, _) = CreateService();
        repository
            .Setup(item => item.GetUserNullableAsync("alice"))
            .ReturnsAsync(NewUser("alice"));
        repository
            .Setup(item => item.GetUserNullableAsync("nobody"))
            .ReturnsAsync((User?)null);

        Assert.Equal("alice", (await service.GetUserByNameAsync("alice"))!.Username);
        Assert.Null(await service.GetUserByNameAsync("nobody"));
    }

    [Fact]
    public async Task Authenticate_ReturnsNotFoundWhenTheUsernameDoesNotExist()
    {
        var userService = new Mock<IUserService>();
        userService
            .Setup(item => item.CheckIfUsernameExistsAsync("nobody"))
            .ReturnsAsync((User?)null);
        var controller = CreateController(userService);

        var result = await controller.AuthenticateUser(NewUser("nobody", "secret"));

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal(404, notFound.StatusCode);
    }

    [Fact]
    public async Task Authenticate_ReturnsNotFoundWhenThePasswordIsWrong()
    {
        var databaseUser = NewUser("alice", "hashed");
        var userService = new Mock<IUserService>();
        userService
            .Setup(item => item.CheckIfUsernameExistsAsync("alice"))
            .ReturnsAsync(databaseUser);
        userService
            .Setup(item => item.CheckPasswordAsync(It.IsAny<User>(), databaseUser))
            .ReturnsAsync(false);
        var controller = CreateController(userService);

        var result = await controller.AuthenticateUser(NewUser("alice", "wrong"));

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal(404, notFound.StatusCode);
    }

    [Fact]
    public async Task Authenticate_ReturnsOkWithTheUserIdWhenCredentialsAreCorrect()
    {
        var databaseUser = NewUser("alice", "hashed");
        databaseUser.Id = 12;
        var userService = new Mock<IUserService>();
        userService
            .Setup(item => item.CheckIfUsernameExistsAsync("alice"))
            .ReturnsAsync(databaseUser);
        userService
            .Setup(item => item.CheckPasswordAsync(It.IsAny<User>(), databaseUser))
            .ReturnsAsync(true);
        var controller = CreateController(userService);

        var result = await controller.AuthenticateUser(NewUser("alice", "correct"));

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsType<string[]>(ok.Value);
        Assert.Equal(new[] { "Login successful!", "true", "12" }, payload);
    }

    [Fact]
    public async Task CreateUserOnSignUp_ReturnsOkForANewUser()
    {
        var userService = new Mock<IUserService>();
        userService
            .Setup(item => item.SignUpUserAsync(It.IsAny<User>()))
            .ReturnsAsync(Status.Success);
        var controller = CreateController(userService);

        var result = await controller.CreateUserOnSignUp(NewUser("alice", "correct"));

        Assert.IsType<OkObjectResult>(result);
        userService.Verify(item => item.SignUpUserAsync(It.IsAny<User>()), Times.Once);
    }

    [Fact]
    public async Task CreateUserOnSignUp_ReturnsConflictForADuplicateUser()
    {
        var userService = new Mock<IUserService>();
        userService
            .Setup(item => item.SignUpUserAsync(It.IsAny<User>()))
            .ReturnsAsync(Status.Failure);
        var controller = CreateController(userService);

        var result = await controller.CreateUserOnSignUp(NewUser("alice", "correct"));

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(409, conflict.StatusCode);
    }

    [Fact]
    public async Task GetTodaySteps_ReturnsTheStepsFromTheStepsService()
    {
        var stepsService = new Mock<IStepsService>();
        stepsService.Setup(item => item.GetTodayStepsAsync(12)).ReturnsAsync(555);
        var controller = CreateController(stepsService: stepsService);

        var result = await controller.GetTodaySteps(12);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(555, ok.Value);
    }

    [Fact]
    public async Task GetUserInfo_ReturnsProfileStatsAndEquippedSkin()
    {
        var (service, repository, steps, skins) = CreateService();
        var user = NewUser("alice");
        user.Id = 4;
        user.CreatedAt = DateTime.UtcNow.AddDays(-5);
        repository.Setup(item => item.GetUserAsync("alice")).ReturnsAsync(user);
        steps
            .Setup(item => item.EntryByDateAsync(It.IsAny<DateOnly>(), 4))
            .ReturnsAsync(new StepEntry { UserId = 4, StepCount = 123, Date = DateOnly.FromDateTime(DateTime.UtcNow) });
        steps
            .Setup(item => item.EntriesAfterDateAsync(It.IsAny<DateOnly>(), 4))
            .ReturnsAsync([new StepEntry { UserId = 4, StepCount = 500, Date = DateOnly.FromDateTime(DateTime.UtcNow) }]);
        skins.Setup(item => item.GetEquippedSkinNameAsync(4)).ReturnsAsync("Explorer");

        var result = await service.GetUserInfoAsync("alice");

        Assert.Equal(123, result.stepsToday);
        Assert.Equal(500, result.stepsThisMonth);
        Assert.Equal("Explorer", result.equippedSkin);
        Assert.True(result.accountAge >= 5);
    }

    [Fact]
    public async Task GetUserInfoEndpoint_ReturnsOkWithTheProfile()
    {
        var profile = new ProfileInfoResponse
        {
            stepsToday = 321,
            equippedSkin = "Explorer"
        };
        var userService = new Mock<IUserService>();
        userService.Setup(item => item.GetUserInfoAsync("alice")).ReturnsAsync(profile);
        var controller = CreateController(userService);

        var result = await controller.GetUserInfo("alice");

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(profile, ok.Value);
    }
}
