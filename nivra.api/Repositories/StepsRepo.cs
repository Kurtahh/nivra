using backend.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Repositories
{
    public class StepsRepo : IStepsRepo
    {
        private readonly AppDbContext _context;

        public StepsRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<StepEntry?> EntryByDateAsync(DateOnly date, long userId)
        {
            return await _context.StepEntries
                .SingleOrDefaultAsync(e => e.UserId == userId && e.Date == date);
        }

        public async Task AddAsync(StepEntry entry)
        {
            _context.Add(entry);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(StepEntry entry)
        {
            _context.StepEntries.Update(entry);
            await _context.SaveChangesAsync();
        }

        public async Task<List<StepEntry>> EntriesAfterDateAsync(DateOnly date, long userid)
        {
            return await _context.StepEntries
                .Where(e => e.UserId == userid && e.Date > date)
                .ToListAsync();
        }
    }
}
