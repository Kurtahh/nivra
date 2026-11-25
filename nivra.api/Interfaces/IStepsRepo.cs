using backend.Models;

namespace backend.Interfaces;

public interface IStepsRepo
{
    Task<StepEntry?> EntryByDateAsync(DateOnly date, long userId);
    Task AddAsync(StepEntry entry);
    Task UpdateAsync(StepEntry entry);
    Task<List<StepEntry>> EntriesAfterDateAsync(DateOnly dateToSearchUntil, long userid);
}
