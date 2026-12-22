using backend.Controllers;
using backend.Enums;
using backend.Exceptions;
using backend.Extensions;
using backend.Interfaces;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.HealthTips;

public class HealthTipTests
{
    [Fact]
    public async Task Service_ReturnsTheOnlyAvailableTip()
    {
        var repository = new Mock<IHealthTipRepo>();
        repository
            .Setup(item => item.GetAllAsync())
            .ReturnsAsync(new[] { new HealthTip(1, "Sleep well", TipCategory.Sleep) });
        var service = new HealthTipService(repository.Object);

        var tip = await service.GetRandomTipAsync();

        Assert.Equal("Sleep well", tip.Content);
        Assert.Equal(TipCategory.Sleep, tip.Category);
        repository.Verify(item => item.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task Service_ThrowsWhenThereAreNoTips()
    {
        var repository = new Mock<IHealthTipRepo>();
        repository.Setup(item => item.GetAllAsync()).ReturnsAsync(Array.Empty<HealthTip>());
        var service = new HealthTipService(repository.Object);

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetRandomTipAsync());
    }

    [Fact]
    public async Task Controller_ReturnsOkWithATip()
    {
        var service = new Mock<IHealthTipService>();
        service
            .Setup(item => item.GetRandomTipAsync())
            .ReturnsAsync(new HealthTip(1, "Stretch", TipCategory.Exercise));
        var controller = new HealthTipController(service.Object);

        var result = await controller.GetRandomTip();

        var ok = Assert.IsType<OkObjectResult>(result);
        var tip = Assert.IsType<HealthTip>(ok.Value);
        Assert.Equal("Stretch", tip.Content);
    }

    [Fact]
    public async Task Controller_ReturnsNotFoundWhenNoTipsExist()
    {
        var service = new Mock<IHealthTipService>();
        service
            .Setup(item => item.GetRandomTipAsync())
            .ThrowsAsync(new ArgumentException("No health tips are available at the moment."));
        var controller = new HealthTipController(service.Object);

        var result = await controller.GetRandomTip();

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task Controller_ReturnsInternalServerErrorForAnInvalidCategory()
    {
        var service = new Mock<IHealthTipService>();
        service
            .Setup(item => item.GetRandomTipAsync())
            .ThrowsAsync(new InvalidTipCategoryException("unknown", Enum.GetNames<TipCategory>()));
        var controller = new HealthTipController(service.Object);

        var result = await controller.GetRandomTip();

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(500, objectResult.StatusCode);
        Assert.Equal(
            "invalid_tip_category",
            objectResult.Value!.GetType().GetProperty("code")!.GetValue(objectResult.Value));
        Assert.Equal(
            "unknown",
            objectResult.Value!.GetType().GetProperty("invalidValue")!.GetValue(objectResult.Value));
    }

    [Theory]
    [InlineData("nutrition", TipCategory.Nutrition)]
    [InlineData("EXERCISE", TipCategory.Exercise)]
    [InlineData("Sleep", TipCategory.Sleep)]
    public void StringExtensions_ParseCategoriesIgnoringCase(string text, TipCategory expected)
    {
        Assert.Equal(expected, text.ToTipCategory());
    }

    [Fact]
    public void StringExtensions_ThrowForAnUnknownCategory()
    {
        var exception = Assert.Throws<InvalidTipCategoryException>(() => "junk".ToTipCategory());

        Assert.Equal("junk", exception.InvalidValue);
        Assert.Contains("junk", exception.Message);
        Assert.Contains("Nutrition", exception.Message);
    }
}
