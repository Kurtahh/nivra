using backend.Controllers;
using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Shop;

public class SkinTests
{
    private static Skin NewSkin(int id = 0, string name = "Default", int price = 10)
    {
        return new Skin { Id = id, Name = name, Price = price };
    }

    [Fact]
    public async Task GetSkins_ReturnsAllSkins()
    {
        var service = new Mock<ISkinService>();
        service
            .Setup(item => item.GetSkinsAsync())
            .ReturnsAsync(new[] { NewSkin(name: "First"), NewSkin(name: "Second") });
        var controller = new SkinController(service.Object);

        var result = await controller.GetSkins();

        var ok = Assert.IsType<OkObjectResult>(result);
        var skins = Assert.IsAssignableFrom<IEnumerable<Skin>>(ok.Value);
        Assert.Equal(new[] { "First", "Second" }, skins.Select(skin => skin.Name));
        service.Verify(item => item.GetSkinsAsync(), Times.Once);
    }

    [Fact]
    public async Task GetSkinById_ReturnsSkin_WhenItExists()
    {
        var service = new Mock<ISkinService>();
        service
            .Setup(item => item.GetSkinByIdAsync(7))
            .ReturnsAsync(NewSkin(id: 7, name: "Neon", price: 20));
        var controller = new SkinController(service.Object);

        var result = await controller.GetSkinById(7);

        var ok = Assert.IsType<OkObjectResult>(result);
        var skin = Assert.IsType<Skin>(ok.Value);
        Assert.Equal("Neon", skin.Name);
        Assert.Equal(20, skin.Price);
    }

    [Fact]
    public async Task GetSkinById_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<ISkinService>();
        service.Setup(item => item.GetSkinByIdAsync(404)).ReturnsAsync((Skin?)null);
        var controller = new SkinController(service.Object);

        var result = await controller.GetSkinById(404);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal(404, notFound.StatusCode);
    }

    [Fact]
    public async Task CreateSkin_ReturnsCreatedWithTheServiceResult()
    {
        var service = new Mock<ISkinService>();
        service
            .Setup(item => item.CreateSkinAsync(It.IsAny<Skin>()))
            .ReturnsAsync((Skin skin) =>
            {
                skin.Id = 99;
                return skin;
            });
        var controller = new SkinController(service.Object);

        var result = await controller.CreateSkin(NewSkin(name: "New", price: 10));

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var skin = Assert.IsType<Skin>(created.Value);
        Assert.Equal(99, skin.Id);
        Assert.Equal("New", skin.Name);
        Assert.Equal(10, skin.Price);
        service.Verify(item => item.CreateSkinAsync(It.IsAny<Skin>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateSkin_ReturnsBadRequest_WhenTheServiceRejectsTheName(string name)
    {
        var service = new Mock<ISkinService>();
        service
            .Setup(item => item.CreateSkinAsync(It.IsAny<Skin>()))
            .ThrowsAsync(new ArgumentException("Skin name cannot be empty."));
        var controller = new SkinController(service.Object);

        var result = await controller.CreateSkin(NewSkin(name: name));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task CreateSkin_ReturnsBadRequest_WhenTheServiceRejectsThePrice()
    {
        var service = new Mock<ISkinService>();
        service
            .Setup(item => item.CreateSkinAsync(It.IsAny<Skin>()))
            .ThrowsAsync(new ArgumentException("Skin price cannot be negative."));
        var controller = new SkinController(service.Object);

        var result = await controller.CreateSkin(NewSkin(price: -1));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task UpdateSkin_ReturnsOkWithTheServiceResult()
    {
        var service = new Mock<ISkinService>();
        service
            .Setup(item => item.UpdateSkinAsync(3, It.IsAny<Skin>()))
            .ReturnsAsync(NewSkin(id: 3, name: "Updated", price: 50));
        var controller = new SkinController(service.Object);

        var result = await controller.UpdateSkin(3, NewSkin(name: "Updated", price: 50));

        var ok = Assert.IsType<OkObjectResult>(result);
        var skin = Assert.IsType<Skin>(ok.Value);
        Assert.Equal("Updated", skin.Name);
        Assert.Equal(50, skin.Price);
        service.Verify(item => item.UpdateSkinAsync(3, It.IsAny<Skin>()), Times.Once);
    }

    [Fact]
    public async Task UpdateSkin_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<ISkinService>();
        service
            .Setup(item => item.UpdateSkinAsync(404, It.IsAny<Skin>()))
            .ReturnsAsync((Skin?)null);
        var controller = new SkinController(service.Object);

        var result = await controller.UpdateSkin(404, NewSkin());

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task UpdateSkin_ReturnsBadRequest_WhenTheServiceRejectsTheNewValues()
    {
        var service = new Mock<ISkinService>();
        service
            .Setup(item => item.UpdateSkinAsync(1, It.IsAny<Skin>()))
            .ThrowsAsync(new ArgumentException("Skin name cannot be empty."));
        var controller = new SkinController(service.Object);

        var result = await controller.UpdateSkin(1, NewSkin(name: " "));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task DeleteSkin_ReturnsNoContent_WhenTheServiceDeletesTheSkin()
    {
        var service = new Mock<ISkinService>();
        service.Setup(item => item.DeleteSkinAsync(8)).ReturnsAsync(true);
        var controller = new SkinController(service.Object);

        var result = await controller.DeleteSkin(8);

        Assert.IsType<NoContentResult>(result);
        service.Verify(item => item.DeleteSkinAsync(8), Times.Once);
    }

    [Fact]
    public async Task DeleteSkin_ReturnsNotFound_WhenItDoesNotExist()
    {
        var service = new Mock<ISkinService>();
        service.Setup(item => item.DeleteSkinAsync(404)).ReturnsAsync(false);
        var controller = new SkinController(service.Object);

        var result = await controller.DeleteSkin(404);

        Assert.IsType<NotFoundObjectResult>(result);
    }
}
