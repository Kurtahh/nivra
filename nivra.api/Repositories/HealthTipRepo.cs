using backend.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Repositories
{
    public class HealthTipRepo : IHealthTipRepo
    {
        private readonly AppDbContext _context;

        public HealthTipRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<HealthTip>> GetAllAsync()
        {
            return await _context.HealthTips.ToListAsync();
        }

        public async Task AddAsync(HealthTip tip)
        {
            _context.Add(tip);
            await _context.SaveChangesAsync();
        }
    }
}
