using backend.Models;

namespace backend.Interfaces
{
    public interface IBlogRepo
    {
        Task<List<BlogPost>> GetAllAsync();
        Task<User?> GetUserAsync(int userId);
        Task AddAsync(BlogPost post);
        Task<bool> DeleteAsync(int postId, int userId);
    }
}
