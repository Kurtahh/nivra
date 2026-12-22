using backend.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Repositories;

public class ShopRepository<T> : IShopRepository<T> where T : class, IShopEntity
{
    private readonly AppDbContext _context;
    private readonly DbSet<T> _table;

    public ShopRepository(AppDbContext context)
    {
        _context = context;
        _table = _context.Set<T>();
    }

    public async Task<IEnumerable<T>> GetAllItemsAsync()
    {
        return await _table.ToListAsync();
    }

    public async Task DeleteAsync(T entity)
    {
        _table.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<T?> GetByIdNullableAsync(int id)
    {
        return await _table.FindAsync(id);
    }

    public async Task<T> GetByIdAsync(int id)
    {
        return await _table.FirstAsync(e => e.Id == id);
    }

    public async Task UpdateAsync(T obj)
    {
        _table.Attach(obj);
        _context.Entry(obj).State = EntityState.Modified;
        await _context.SaveChangesAsync();
    }

    public async Task AddAsync(T value)
    {
        _table.Add(value);
        await _context.SaveChangesAsync();
    }

    public async Task<T?> GetByPrefixAsync(string prefix)
    {
        return await _table
            .Where(e => e.Name.StartsWith(prefix))
            .OrderByDescending(e => e.Id)
            .FirstOrDefaultAsync();
    }
}
