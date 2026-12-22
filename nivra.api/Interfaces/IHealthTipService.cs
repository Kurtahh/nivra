using backend.Models;

namespace backend.Interfaces;

public interface IHealthTipService
{
    Task<HealthTip> GetRandomTipAsync();
}
