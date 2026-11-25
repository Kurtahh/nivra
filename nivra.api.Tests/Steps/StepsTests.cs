using backend.Controllers;
using backend.Exceptions;
using backend.Interfaces;
using backend.Models;
using backend.Models.Requests;
using backend.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace nivra.api.Tests.Steps;

public class StepsTests
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Now);

    [Fact]
    public async Task Service_LogsStepsForTheFirstTime()
    {
        var repository = new Mock<IStepsRepo>();
        repository
            .Setup(item => item.EntryByDateAsync(Today, 1))
            .ReturnsAsync((StepEntry?)null);
        var service = new StepsService(repository.Object);

        await service.LogStepsAsync(100, 1);

        repository.Verify(
            item => item.AddAsync(It.Is<StepEntry>(entry =>
                entry.StepCount == 100 &&
                entry.UserId == 1 &&
                entry.Date == Today)),
            Times.Once);
        repository.Verify(item => item.UpdateAsync(It.IsAny<StepEntry>()), Times.Never);
    }

    [Fact]
    public async Task Service_OverridesStepsWhenTheNewCountIsHigher()
    {
        var repository = new Mock<IStepsRepo>();
        repository
            .Setup(item => item.EntryByDateAsync(Today, 1))
            .ReturnsAsync(new StepEntry { Id = 5, Date = Today, StepCount = 100, UserId = 1 });
        var service = new StepsService(repository.Object);

        await service.LogStepsAsync(250, 1);

        repository.Verify(
            item => item.UpdateAsync(It.Is<StepEntry>(entry => entry.Id == 5 && entry.StepCount == 250)),
            Times.Once);
        repository.Verify(item => item.AddAsync(It.IsAny<StepEntry>()), Times.Never);
    }

    [Fact]
    public async Task Service_RejectsANewCountThatDoesNotExceedTheStoredCount()
    {
        var repository = new Mock<IStepsRepo>();
        repository
            .Setup(item => item.EntryByDateAsync(Today, 1))
            .ReturnsAsync(new StepEntry { Id = 5, Date = Today, StepCount = 100, UserId = 1 });
        var service = new StepsService(repository.Object);

        var exception = await Assert.ThrowsAsync<StepCountNotIncreasedException>(
            () => service.LogStepsAsync(100, 1));

        Assert.Equal(100, exception.CurrentSteps);
        Assert.Equal(100, exception.SubmittedSteps);
        repository.Verify(item => item.UpdateAsync(It.IsAny<StepEntry>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Service_RejectsNonPositiveStepCounts(int stepCount)
    {
        var repository = new Mock<IStepsRepo>();
        var service = new StepsService(repository.Object);

        await Assert.ThrowsAsync<ArgumentException>(() => service.LogStepsAsync(stepCount, 1));

        repository.Verify(item => item.EntryByDateAsync(It.IsAny<DateOnly>(), It.IsAny<long>()), Times.Never);
    }

    [Fact]
    public async Task Service_ReturnsTodaysSteps()
    {
        var repository = new Mock<IStepsRepo>();
        repository
            .Setup(item => item.EntryByDateAsync(Today, 5))
            .ReturnsAsync(new StepEntry { Date = Today, StepCount = 321, UserId = 5 });
        var service = new StepsService(repository.Object);

        Assert.Equal(321, await service.GetTodayStepsAsync(5));
    }

    [Fact]
    public async Task Service_ReturnsZeroWhenThereAreNoStepsToday()
    {
        var repository = new Mock<IStepsRepo>();
        repository
            .Setup(item => item.EntryByDateAsync(Today, 5))
            .ReturnsAsync((StepEntry?)null);
        var service = new StepsService(repository.Object);

        Assert.Equal(0, await service.GetTodayStepsAsync(5));
    }

    [Fact]
    public async Task Controller_ReturnsOkForAValidEntry()
    {
        var service = new Mock<IStepsService>();
        var controller = new StepsController(service.Object);

        var result = await controller.CreateStepEntry(
            new CreateStepEntryRequest { StepCount = 10, UserId = 1 });

        Assert.IsType<OkResult>(result);
        service.Verify(item => item.LogStepsAsync(10, 1), Times.Once);
    }

    [Fact]
    public async Task Controller_ReturnsBadRequestForAnInvalidEntry()
    {
        var service = new Mock<IStepsService>();
        service
            .Setup(item => item.LogStepsAsync(0, 1))
            .ThrowsAsync(new ArgumentException("Your step count must exceed 0"));
        var controller = new StepsController(service.Object);

        var result = await controller.CreateStepEntry(
            new CreateStepEntryRequest { StepCount = 0, UserId = 1 });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Controller_ReturnsConflictWithDetailsWhenStepsDoNotIncrease()
    {
        var service = new Mock<IStepsService>();
        service
            .Setup(item => item.LogStepsAsync(50, 1))
            .ThrowsAsync(new StepCountNotIncreasedException(100, 50));
        var controller = new StepsController(service.Object);

        var result = await controller.CreateStepEntry(
            new CreateStepEntryRequest { StepCount = 50, UserId = 1 });

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(409, conflict.StatusCode);
        Assert.Equal(
            "step_count_not_increased",
            conflict.Value!.GetType().GetProperty("code")!.GetValue(conflict.Value));
        Assert.Equal(
            100,
            conflict.Value!.GetType().GetProperty("currentSteps")!.GetValue(conflict.Value));
        Assert.Equal(
            50,
            conflict.Value!.GetType().GetProperty("submittedSteps")!.GetValue(conflict.Value));
    }
}
