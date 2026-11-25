using backend.Controllers;
using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Shop;

public class AccountTests
{
    private static Account NewAccount(int id = 0, string name = "Savings", int balance = 100)
    {
        return new Account { Id = id, Name = name, Balance = balance };
    }

    [Fact]
    public async Task GetAccounts_ReturnsAllAccounts()
    {
        var service = new Mock<IAccountService>();
        service
            .Setup(item => item.GetAccountsAsync())
            .ReturnsAsync(new[] { NewAccount(name: "First"), NewAccount(name: "Second") });
        var controller = new AccountController(service.Object);

        var result = await controller.GetAccounts();

        var ok = Assert.IsType<OkObjectResult>(result);
        var accounts = Assert.IsAssignableFrom<IEnumerable<Account>>(ok.Value);
        Assert.Equal(new[] { "First", "Second" }, accounts.Select(account => account.Name));
        service.Verify(item => item.GetAccountsAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAccountById_ReturnsAccount_WhenItExists()
    {
        var service = new Mock<IAccountService>();
        service
            .Setup(item => item.GetAccountByIdAsync(7))
            .ReturnsAsync(NewAccount(id: 7, name: "Wallet", balance: 42));
        var controller = new AccountController(service.Object);

        var result = await controller.GetAccountById(7);

        var ok = Assert.IsType<OkObjectResult>(result);
        var account = Assert.IsType<Account>(ok.Value);
        Assert.Equal("Wallet", account.Name);
        Assert.Equal(42, account.Balance);
    }

    [Fact]
    public async Task GetAccountById_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<IAccountService>();
        service.Setup(item => item.GetAccountByIdAsync(404)).ReturnsAsync((Account?)null);
        var controller = new AccountController(service.Object);

        var result = await controller.GetAccountById(404);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal(404, notFound.StatusCode);
    }

    [Fact]
    public async Task CreateAccount_ReturnsCreatedWithTheServiceResult()
    {
        var service = new Mock<IAccountService>();
        service
            .Setup(item => item.CreateAccountAsync(It.IsAny<Account>()))
            .ReturnsAsync((Account account) =>
            {
                account.Id = 99;
                return account;
            });
        var controller = new AccountController(service.Object);

        var result = await controller.CreateAccount(NewAccount(name: "New", balance: 10));

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var account = Assert.IsType<Account>(created.Value);
        Assert.Equal(99, account.Id);
        Assert.Equal("New", account.Name);
        Assert.Equal(10, account.Balance);
        service.Verify(item => item.CreateAccountAsync(It.IsAny<Account>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAccount_ReturnsBadRequest_WhenTheServiceRejectsTheName(string name)
    {
        var service = new Mock<IAccountService>();
        service
            .Setup(item => item.CreateAccountAsync(It.IsAny<Account>()))
            .ThrowsAsync(new ArgumentException("Account name cannot be empty."));
        var controller = new AccountController(service.Object);

        var result = await controller.CreateAccount(NewAccount(name: name));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreateAccount_ReturnsBadRequest_WhenTheServiceRejectsTheBalance()
    {
        var service = new Mock<IAccountService>();
        service
            .Setup(item => item.CreateAccountAsync(It.IsAny<Account>()))
            .ThrowsAsync(new ArgumentException("Account balance cannot be negative."));
        var controller = new AccountController(service.Object);

        var result = await controller.CreateAccount(NewAccount(balance: -1));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateAccount_ReturnsOkWithTheServiceResult()
    {
        var service = new Mock<IAccountService>();
        service
            .Setup(item => item.UpdateAccountAsync(3, It.IsAny<Account>()))
            .ReturnsAsync(NewAccount(id: 3, name: "Updated", balance: 50));
        var controller = new AccountController(service.Object);

        var result = await controller.UpdateAccount(3, NewAccount(name: "Updated", balance: 50));

        var ok = Assert.IsType<OkObjectResult>(result);
        var account = Assert.IsType<Account>(ok.Value);
        Assert.Equal("Updated", account.Name);
        Assert.Equal(50, account.Balance);
        service.Verify(item => item.UpdateAccountAsync(3, It.IsAny<Account>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAccount_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<IAccountService>();
        service
            .Setup(item => item.UpdateAccountAsync(404, It.IsAny<Account>()))
            .ReturnsAsync((Account?)null);
        var controller = new AccountController(service.Object);

        var result = await controller.UpdateAccount(404, NewAccount());

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task UpdateAccount_ReturnsBadRequest_WhenTheServiceRejectsTheNewValues()
    {
        var service = new Mock<IAccountService>();
        service
            .Setup(item => item.UpdateAccountAsync(1, It.IsAny<Account>()))
            .ThrowsAsync(new ArgumentException("Account name cannot be empty."));
        var controller = new AccountController(service.Object);

        var result = await controller.UpdateAccount(1, NewAccount(name: " "));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task DeleteAccount_ReturnsNoContent_WhenTheServiceDeletesTheAccount()
    {
        var service = new Mock<IAccountService>();
        service.Setup(item => item.DeleteAccountAsync(8)).ReturnsAsync(true);
        var controller = new AccountController(service.Object);

        var result = await controller.DeleteAccount(8);

        Assert.IsType<NoContentResult>(result);
        service.Verify(item => item.DeleteAccountAsync(8), Times.Once);
    }

    [Fact]
    public async Task DeleteAccount_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<IAccountService>();
        service.Setup(item => item.DeleteAccountAsync(404)).ReturnsAsync(false);
        var controller = new AccountController(service.Object);

        var result = await controller.DeleteAccount(404);

        Assert.IsType<NotFoundObjectResult>(result);
    }
}
