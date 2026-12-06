namespace backend.Interfaces;

public interface IShopRepository<T> where T : class, IShopEntity
{
    public Task<IEnumerable<T>> GetAllItemsAsync();
    public Task DeleteAsync(T obj);
    public Task<T?> GetByIdNullableAsync(int id);
    public Task<T> GetByIdAsync(int id);
    public Task UpdateAsync(T obj);
    public Task AddAsync(T value);
    public Task<T?> GetByPrefixAsync(string prefix);
}
