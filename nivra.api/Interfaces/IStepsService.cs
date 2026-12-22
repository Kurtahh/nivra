namespace backend.Interfaces;

public interface IStepsService
{
    Task LogStepsAsync(int stepCount, long userId);
    Task<int> GetTodayStepsAsync(long id);
}
