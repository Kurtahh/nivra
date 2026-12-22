using backend.Controllers;
using backend.Exceptions;
using backend.Interfaces;
using backend.Models;
using backend.Models.Requests;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Unit;

public class ServiceUnitTests
{
    [Fact]
    public async Task AccountService_ReturnsRepositoryItems()
    {
        var repository = new Mock<IShopRepository<Account>>();
        repository
            .Setup(repo => repo.GetAllItemsAsync())
            .ReturnsAsync(new[] { new Account { Id = 1, Name = "Savings", Balance = 10 } });
        var service = new AccountService(repository.Object);

        var accounts = await service.GetAccountsAsync();

        Assert.Equal("Savings", Assert.Single(accounts).Name);
        repository.Verify(repo => repo.GetAllItemsAsync(), Times.Once);
    }

    [Fact]
    public async Task AccountService_ReturnsTheRequestedAccount()
    {
        var repository = new Mock<IShopRepository<Account>>();
        repository
            .Setup(repo => repo.GetByIdNullableAsync(3))
            .ReturnsAsync(new Account { Id = 3, Name = "Wallet", Balance = 10 });
        var service = new AccountService(repository.Object);

        var account = await service.GetAccountByIdAsync(3);

        Assert.NotNull(account);
        Assert.Equal("Wallet", account.Name);
    }

    [Fact]
    public async Task AccountService_CreatesAnAccountWithAZeroId()
    {
        var repository = new Mock<IShopRepository<Account>>();
        var service = new AccountService(repository.Object);
        var account = new Account { Id = 99, Name = "Savings", Balance = 10 };

        var created = await service.CreateAccountAsync(account);

        Assert.Same(account, created);
        Assert.Equal(0, created.Id);
        repository.Verify(repo => repo.AddAsync(account), Times.Once);
    }

    [Fact]
    public async Task AccountService_RejectsInvalidAccountBeforeTouchingTheRepository()
    {
        var repository = new Mock<IShopRepository<Account>>();
        var service = new AccountService(repository.Object);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAccountAsync(new Account { Name = " ", Balance = 1 }));
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateAccountAsync(new Account { Name = "Valid", Balance = -1 }));

        repository.Verify(repo => repo.AddAsync(It.IsAny<Account>()), Times.Never);
    }

    [Fact]
    public async Task AccountService_UpdatesAnExistingAccount()
    {
        var existing = new Account { Id = 3, Name = "Old", Balance = 5 };
        var repository = new Mock<IShopRepository<Account>>();
        repository.Setup(repo => repo.GetByIdNullableAsync(3)).ReturnsAsync(existing);
        var service = new AccountService(repository.Object);

        var updated = await service.UpdateAccountAsync(
            3,
            new Account { Name = "Updated", Balance = 50 });

        Assert.Same(existing, updated);
        Assert.Equal("Updated", existing.Name);
        Assert.Equal(50, existing.Balance);
        repository.Verify(repo => repo.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task AccountService_ReturnsNullWhenUpdatingAMissingAccount()
    {
        var repository = new Mock<IShopRepository<Account>>();
        repository
            .Setup(repo => repo.GetByIdNullableAsync(404))
            .ReturnsAsync((Account?)null);
        var service = new AccountService(repository.Object);

        var updated = await service.UpdateAccountAsync(
            404,
            new Account { Name = "Updated", Balance = 50 });

        Assert.Null(updated);
        repository.Verify(repo => repo.UpdateAsync(It.IsAny<Account>()), Times.Never);
    }

    [Fact]
    public async Task AccountService_DeletesAnExistingAccount()
    {
        var existing = new Account { Id = 8, Name = "Old", Balance = 5 };
        var repository = new Mock<IShopRepository<Account>>();
        repository.Setup(repo => repo.GetByIdNullableAsync(8)).ReturnsAsync(existing);
        var service = new AccountService(repository.Object);

        Assert.True(await service.DeleteAccountAsync(8));
        repository.Verify(repo => repo.DeleteAsync(existing), Times.Once);
    }

    [Fact]
    public async Task AccountService_DoesNotDeleteAMissingAccount()
    {
        var repository = new Mock<IShopRepository<Account>>();
        repository
            .Setup(repo => repo.GetByIdNullableAsync(404))
            .ReturnsAsync((Account?)null);
        var service = new AccountService(repository.Object);

        Assert.False(await service.DeleteAccountAsync(404));
        repository.Verify(repo => repo.DeleteAsync(It.IsAny<Account>()), Times.Never);
    }

    [Fact]
    public async Task OrderService_CreatesAndUpdatesOrders()
    {
        var existing = new Order { Id = 2, Name = "Old", Price = 5 };
        var repository = new Mock<IShopRepository<Order>>();
        repository.Setup(repo => repo.GetByIdNullableAsync(2)).ReturnsAsync(existing);
        var service = new OrderService(repository.Object);
        var newOrder = new Order { Id = 9, Name = "Shoes", Price = 50 };

        var created = await service.CreateOrderAsync(newOrder);
        var updated = await service.UpdateOrderAsync(2, new Order { Name = "Hat", Price = 20 });

        Assert.Equal(0, created.Id);
        Assert.Same(existing, updated);
        Assert.Equal("Hat", existing.Name);
        Assert.Equal(20, existing.Price);
        repository.Verify(repo => repo.AddAsync(newOrder), Times.Once);
        repository.Verify(repo => repo.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task OrderService_RejectsInvalidOrdersAndMissingUpdates()
    {
        var repository = new Mock<IShopRepository<Order>>();
        repository
            .Setup(repo => repo.GetByIdNullableAsync(404))
            .ReturnsAsync((Order?)null);
        var service = new OrderService(repository.Object);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateOrderAsync(new Order { Name = "", Price = 1 }));
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateOrderAsync(new Order { Name = "Valid", Price = -1 }));
        Assert.Null(await service.UpdateOrderAsync(404, new Order { Name = "Hat", Price = 1 }));
    }

    [Fact]
    public async Task OrderService_DeletesOrdersOnlyWhenTheyExist()
    {
        var existing = new Order { Id = 4, Name = "Shoes", Price = 10 };
        var repository = new Mock<IShopRepository<Order>>();
        repository.Setup(repo => repo.GetByIdNullableAsync(4)).ReturnsAsync(existing);
        repository
            .Setup(repo => repo.GetByIdNullableAsync(404))
            .ReturnsAsync((Order?)null);
        var service = new OrderService(repository.Object);

        Assert.True(await service.DeleteOrderAsync(4));
        Assert.False(await service.DeleteOrderAsync(404));
        repository.Verify(repo => repo.DeleteAsync(existing), Times.Once);
    }

    [Fact]
    public async Task SkinService_CreatesUpdatesAndDeletesSkins()
    {
        var existing = new Skin { Id = 2, Name = "Old", Price = 5 };
        var repository = new Mock<IShopRepository<Skin>>();
        repository.Setup(repo => repo.GetByIdNullableAsync(2)).ReturnsAsync(existing);
        var service = new SkinService(repository.Object, new Mock<IShopRepository<Order>>().Object);
        var newSkin = new Skin { Id = 9, Name = "Neon", Price = 50 };

        var created = await service.CreateSkinAsync(newSkin);
        var updated = await service.UpdateSkinAsync(2, new Skin { Name = "Gold", Price = 20 });
        Assert.True(await service.DeleteSkinAsync(2));

        Assert.Equal(0, created.Id);
        Assert.Same(existing, updated);
        Assert.Equal("Gold", existing.Name);
        Assert.Equal(20, existing.Price);
        repository.Verify(repo => repo.AddAsync(newSkin), Times.Once);
        repository.Verify(repo => repo.UpdateAsync(existing), Times.Once);
        repository.Verify(repo => repo.DeleteAsync(existing), Times.Once);
    }

    [Fact]
    public async Task SkinService_RejectsInvalidSkinsAndMissingUpdates()
    {
        var repository = new Mock<IShopRepository<Skin>>();
        repository
            .Setup(repo => repo.GetByIdNullableAsync(404))
            .ReturnsAsync((Skin?)null);
        var service = new SkinService(repository.Object, new Mock<IShopRepository<Order>>().Object);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateSkinAsync(new Skin { Name = " ", Price = 1 }));
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateSkinAsync(new Skin { Name = "Valid", Price = -1 }));
        Assert.Null(await service.UpdateSkinAsync(404, new Skin { Name = "Gold", Price = 1 }));
        Assert.False(await service.DeleteSkinAsync(404));
    }

    [Fact]
    public async Task SkinService_UsesTheDefaultSkinWhenNothingIsEquipped()
    {
        var skinRepository = new Mock<IShopRepository<Skin>>();
        skinRepository
            .Setup(repo => repo.GetByIdAsync(3))
            .ReturnsAsync(new Skin { Id = 3, Name = "Explorer", Price = 0 });
        var orderRepository = new Mock<IShopRepository<Order>>();
        orderRepository
            .Setup(repo => repo.GetByPrefixAsync("equip:7:"))
            .ReturnsAsync((Order?)null);
        var service = new SkinService(skinRepository.Object, orderRepository.Object);

        Assert.Equal("Explorer", await service.GetEquippedSkinNameAsync(7));
    }

    [Fact]
    public async Task SkinService_UsesTheSkinFromTheLatestEquipOrder()
    {
        var skinRepository = new Mock<IShopRepository<Skin>>();
        skinRepository
            .Setup(repo => repo.GetByIdAsync(12))
            .ReturnsAsync(new Skin { Id = 12, Name = "Neon", Price = 50 });
        var orderRepository = new Mock<IShopRepository<Order>>();
        orderRepository
            .Setup(repo => repo.GetByPrefixAsync("equip:7:"))
            .ReturnsAsync(new Order { Id = 4, Name = "equip:7:12", Price = 0 });
        var service = new SkinService(skinRepository.Object, orderRepository.Object);

        Assert.Equal("Neon", await service.GetEquippedSkinNameAsync(7));
    }

    [Fact]
    public async Task StepsService_ThrowsCustomExceptionWithoutUpdatingWhenStepsDoNotIncrease()
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var repository = new Mock<IStepsRepo>();
        repository
            .Setup(repo => repo.EntryByDateAsync(today, 1))
            .ReturnsAsync(new StepEntry { Id = 5, Date = today, StepCount = 100, UserId = 1 });
        var service = new StepsService(repository.Object);

        var exception = await Assert.ThrowsAsync<StepCountNotIncreasedException>(
            () => service.LogStepsAsync(50, 1));

        Assert.Equal(100, exception.CurrentSteps);
        Assert.Equal(50, exception.SubmittedSteps);
        repository.Verify(repo => repo.UpdateAsync(It.IsAny<StepEntry>()), Times.Never);
    }

    [Fact]
    public async Task StepsController_MapsTheCustomExceptionToConflict()
    {
        var service = new Mock<IStepsService>();
        service
            .Setup(stepsService => stepsService.LogStepsAsync(It.IsAny<int>(), It.IsAny<long>()))
            .ThrowsAsync(new StepCountNotIncreasedException(100, 50));
        var controller = new StepsController(service.Object);

        var result = await controller.CreateStepEntry(
            new CreateStepEntryRequest { StepCount = 50, UserId = 1 });

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(409, conflict.StatusCode);
        Assert.Equal(
            "step_count_not_increased",
            conflict.Value!.GetType().GetProperty("code")!.GetValue(conflict.Value));
    }
}
