using backend.Enums;
using backend.Models;

namespace backend.Interfaces;

public interface IUserRepo
{
    Task<Status> AddAsync(User user);
    Task<User> GetUserAsync(string username);
    Task<User?> GetUserNullableAsync(string username);
}
