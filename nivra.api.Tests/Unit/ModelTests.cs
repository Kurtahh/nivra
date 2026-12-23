using backend.Models;

namespace nivra.api.Tests.Unit;

public class ModelTests
{
    [Fact]
    public void UserStepsOfToday_ExposesUsernameAndStepCount()
    {
        var model = new UserStepsOfToday
        {
            Username = "alice",
            TodaySteps = 4321
        };

        Assert.Equal("alice", model.Username);
        Assert.Equal(4321, model.TodaySteps);
    }
}
