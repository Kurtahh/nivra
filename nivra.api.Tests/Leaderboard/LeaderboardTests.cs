using backend.Controllers;
using backend.Extensions;
using backend.Interfaces;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Leaderboard;

public class LeaderboardTests
{
    [Theory]
    [InlineData(TimePeriod.Daily)]
    [InlineData(TimePeriod.Weekly)]
    [InlineData(TimePeriod.Monthly)]
    [InlineData(TimePeriod.AllTime)]
    public async Task Service_UsesTheStartDateForTheRequestedPeriod(TimePeriod period)
    {
        var repository = new Mock<ILeaderboardRepo>();
        repository
            .Setup(repo => repo.GetTopWalkersAsync(It.IsAny<DateOnly>(), It.IsAny<int>()))
            .ReturnsAsync([]);
        var service = new LeaderboardService(repository.Object);

        await service.GetLeaderboardAsync(period, 5);

        repository.Verify(
            repo => repo.GetTopWalkersAsync(DateUtils.GetStartDate(period), 5),
            Times.Once);
    }

    [Fact]
    public async Task Service_UsesWeeklyPeriodAndTopTenByDefault()
    {
        var repository = new Mock<ILeaderboardRepo>();
        repository
            .Setup(repo => repo.GetTopWalkersAsync(It.IsAny<DateOnly>(), It.IsAny<int>()))
            .ReturnsAsync([]);
        var service = new LeaderboardService(repository.Object);

        await service.GetLeaderboardAsync();

        repository.Verify(
            repo => repo.GetTopWalkersAsync(DateUtils.GetStartDate(TimePeriod.Weekly), 10),
            Times.Once);
    }

    [Fact]
    public async Task Service_ReturnsTheRepositoryEntries()
    {
        var expected = new List<LeaderboardEntry>
        {
            new(2, "bob", 3000, 1),
            new(1, "alice", 1500, 2)
        };
        var repository = new Mock<ILeaderboardRepo>();
        repository
            .Setup(repo => repo.GetTopWalkersAsync(It.IsAny<DateOnly>(), It.IsAny<int>()))
            .ReturnsAsync(expected);
        var service = new LeaderboardService(repository.Object);

        var entries = await service.GetLeaderboardAsync(TimePeriod.AllTime, 10);

        Assert.Same(expected, entries);
    }

    [Fact]
    public async Task Controller_ReturnsOkWithTheLeaderboard()
    {
        var expected = new List<LeaderboardEntry> { new(2, "bob", 3000, 1) };
        var service = new Mock<ILeaderboardService>();
        service
            .Setup(item => item.GetLeaderboardAsync(TimePeriod.AllTime, 10))
            .ReturnsAsync(expected);
        var controller = new LeaderboardController(service.Object);

        var result = await controller.GetLeaderboard(TimePeriod.AllTime, 10);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(expected, ok.Value);
    }

    [Fact]
    public void DateUtils_ReturnsStartDatesForEveryPeriod()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.Equal(today, DateUtils.GetStartDate(TimePeriod.Daily));
        Assert.Equal(today.AddDays(-7), DateUtils.GetStartDate(TimePeriod.Weekly));
        Assert.Equal(today.AddMonths(-1), DateUtils.GetStartDate(TimePeriod.Monthly));
        Assert.Equal(DateOnly.MinValue, DateUtils.GetStartDate(TimePeriod.AllTime));
    }

    [Fact]
    public void DateUtils_FallsBackToWeeklyForAnUnknownPeriod()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.Equal(today.AddDays(-7), DateUtils.GetStartDate((TimePeriod)999));
    }
}
