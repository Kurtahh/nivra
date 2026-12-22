using backend.Enums;
using backend.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Repositories
{
    public class UserRepo : IUserRepo
    {
        private readonly AppDbContext _context;

        public UserRepo(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Status> AddAsync(User user)
        {
            var databaseUser = await GetUserNullableAsync(user.Username);
            if (databaseUser == null && user.Username != "" && user.PasswordHash != "")
            {
                _context.Add(user);
                await _context.SaveChangesAsync();
                return Status.Success;
            }

            return Status.Failure;
        }

        public async Task<User> GetUserAsync(string username)
        {
            return await _context.Users.SingleAsync(u => u.Username == username);
        }

        public async Task<User?> GetUserNullableAsync(string username)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
        }
    }
}
