using backend.Exceptions;
using backend.Interfaces;
using backend.Models;
using backend.Repositories;
using backend.Exceptions;

namespace backend.Services
{
    public class StepsService : IStepsService
    {
        private readonly IStepsRepo _repository;

        public StepsService(IStepsRepo repository)
        {
            _repository = repository;
        }

        private static void ValidateMinimumSteps(int minStepCount, int stepCount)
        {
            if (stepCount <= minStepCount)
            {
                throw new InvalidStepCountException(minStepCount);
            }
        }

        private async Task CreateAndSaveEntryAsync(int stepCount, long userId, DateOnly date)
        {
            var entry = new StepEntry
            {
                StepCount = stepCount,
                Date = date,
                UserId = userId
            };

            await _repository.AddAsync(entry);
        }

        private async Task OverrideEntryStepsAsync(StepEntry entry, int newStepCount)
        {
            if (newStepCount <= entry.StepCount)
            {
                throw new StepCountNotIncreasedException(entry.StepCount, newStepCount);
            }

            entry.StepCount = newStepCount;
            await _repository.UpdateAsync(entry);
        }

        public async Task LogStepsAsync(int stepCount, long userId)
        {
            ValidateMinimumSteps(0, stepCount); // minimum is 0 (not including 0)

            var currentDate = DateOnly.FromDateTime(DateTime.Now);
            StepEntry? oldStepEntry = await _repository.EntryByDateAsync(currentDate, userId);

            if (oldStepEntry == null)
                await CreateAndSaveEntryAsync(stepCount, userId, currentDate);
            else
                await OverrideEntryStepsAsync(oldStepEntry, stepCount);
        }

        public async Task<int> GetTodayStepsAsync(long id)
        {
            var dateNow = DateOnly.FromDateTime(DateTime.Now);
            var entry = await _repository.EntryByDateAsync(dateNow, id);
            return entry?.StepCount ?? 0;
        }
    }
}
