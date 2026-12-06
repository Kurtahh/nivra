using backend.Enums;
using backend.Models;
using backend.Models.Responses;

namespace backend.Interfaces;

public interface IUserService
{
    Task<Status> SignUpUserAsync(User user);
    Task<User?> CheckIfUsernameExistsAsync(string username);
    Task<bool> CheckPasswordAsync(User inputUser, User databaseUser);
    Task<User?> GetUserByNameAsync(string name);
    Task<ProfileInfoResponse> GetUserInfoAsync(string username);
}
