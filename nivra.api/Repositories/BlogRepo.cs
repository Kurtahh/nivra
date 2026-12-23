using backend.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Repositories
{
    public class BlogRepo : IBlogRepo
    {
        private readonly AppDbContext _blogContext;

        public BlogRepo(AppDbContext blogContext)
        {
            _blogContext = blogContext;
        }

        public async Task<List<BlogPost>> GetAllAsync()
        {
            return await _blogContext.BlogPosts
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<User?> GetUserAsync(int userId)
        {
            return await _blogContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId);
        }

        public async Task AddAsync(BlogPost post)
        {
            _blogContext.BlogPosts.Add(post);
            await _blogContext.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(int postId, int userId)
        {
            var post = await _blogContext.BlogPosts
                .FirstOrDefaultAsync(p => p.Id == postId && p.UserId == userId);

            if (post == null)
                return false;

            _blogContext.BlogPosts.Remove(post);
            await _blogContext.SaveChangesAsync();

            return true;
        }
    }
}
