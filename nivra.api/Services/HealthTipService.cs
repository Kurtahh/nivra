using backend.Interfaces;
using backend.Models;

namespace backend.Services
{
    public class HealthTipService : IHealthTipService
    {
        private readonly IHealthTipRepo _repository;

        public HealthTipService(IHealthTipRepo repository)
        {
            _repository = repository;
        }

        private static void ValidateIsNotEmpty(int n)
        {
            if (n <= 0)
                throw new ArgumentException("No health tips are available at the moment.");
        }

        public async Task<HealthTip> GetRandomTipAsync()
        {
            var tips = await _repository.GetAllAsync();
            var tipsList = tips.ToList();
            var count = tipsList.Count;
            ValidateIsNotEmpty(count);

            var random = new Random();
            int randomInt = random.Next(0, count);

            return tipsList[randomInt];
        }
    }
}
