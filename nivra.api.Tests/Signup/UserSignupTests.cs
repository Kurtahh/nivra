using backend.Controllers;
using backend.Enums;
using backend.Interfaces;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Signup;

public class UserSignupTests
{
    private static User NewUser()
    {
        return new User
        {
            Username = "vincent",
            CreatedAt = DateTime.Now,
            PasswordHash = "adfaf",
            Id = 3
        };
    }

    private static (UserService Service, Mock<IUserRepo> Repository) CreateService()
    {
        var repository = new Mock<IUserRepo>();
        return (
            new UserService(
                repository.Object,
                new Mock<IStepsRepo>().Object,
                new Mock<ISkinService>().Object),
            repository);
    }

    [Fact]
    public async Task SignUpReturnsSuccessIfTheRepositoryAcceptsTheUser()
    {
        var (service, repository) = CreateService();
        repository.Setup(item => item.AddAsync(It.IsAny<User>())).ReturnsAsync(Status.Success);

        var value = await service.SignUpUserAsync(NewUser());

        Assert.Equal(Status.Success, value);
        repository.Verify(item => item.AddAsync(It.IsAny<User>()), Times.Once);
    }

    [Fact]
    public async Task SignUpReturnsFailureIfTheRepositoryRejectsTheUser()
    {
        var (service, repository) = CreateService();
        repository.Setup(item => item.AddAsync(It.IsAny<User>())).ReturnsAsync(Status.Failure);

        var value = await service.SignUpUserAsync(NewUser());

        Assert.Equal(Status.Failure, value);
    }

    [Fact]
    public async Task SignUpDoesNotSendThePlainTextPasswordToTheRepository()
    {
        var (service, repository) = CreateService();
        User? savedUser = null;
        repository
            .Setup(item => item.AddAsync(It.IsAny<User>()))
            .Callback<User>(user => savedUser = user)
            .ReturnsAsync(Status.Success);

        await service.SignUpUserAsync(NewUser());

        Assert.NotNull(savedUser);
        Assert.NotEqual("adfaf", savedUser.PasswordHash);
        Assert.NotEmpty(savedUser.PasswordHash);
    }

    [Fact]
    public async Task ControllerReturnsConflictIfSignupFailed()
    {
        var service = new Mock<IUserService>();
        service
            .Setup(item => item.SignUpUserAsync(It.IsAny<User>()))
            .ReturnsAsync(Status.Failure);
        var controller = new UserController(service.Object, new Mock<IStepsService>().Object);

        var result = await controller.CreateUserOnSignUp(NewUser());

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(409, conflict.StatusCode);
    }

    [Fact]
    public async Task ControllerReturnsOkIfSignupSucceeded()
    {
        var service = new Mock<IUserService>();
        service
            .Setup(item => item.SignUpUserAsync(It.IsAny<User>()))
            .ReturnsAsync(Status.Success);
        var controller = new UserController(service.Object, new Mock<IStepsService>().Object);

        var result = await controller.CreateUserOnSignUp(NewUser());

        Assert.IsType<OkObjectResult>(result);
    }
}
