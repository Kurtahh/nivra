using backend.Models;

namespace backend.Interfaces;

public interface IHealthTipRepo
{
    Task<IEnumerable<HealthTip>> GetAllAsync();
    Task AddAsync(HealthTip tip);
}
