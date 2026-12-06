using backend.Enums;
using backend.Interfaces;
using backend.Models;
using backend.Models.Responses;
using Microsoft.AspNetCore.Identity;

namespace backend.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepo _repository;
        private readonly IStepsRepo _stepsRepository;
        private readonly ISkinService _skinService;

        public UserService(
            IUserRepo repository,
            IStepsRepo stepsRepository,
            ISkinService skinService)
        {
            _repository = repository;
            _stepsRepository = stepsRepository;
            _skinService = skinService;
        }

        public async Task<Status> SignUpUserAsync(User user)
        {
            PasswordHasher<User> hasher = new PasswordHasher<User>();
            user.PasswordHash = hasher.HashPassword(user, user.PasswordHash);
            return await _repository.AddAsync(user);
        }

        public async Task<User?> CheckIfUsernameExistsAsync(string username)
        {
            return await _repository.GetUserNullableAsync(username);
        }

        public Task<bool> CheckPasswordAsync(User inputUser, User databaseUser)
        {
            var hasher = new PasswordHasher<User>();
            var result = hasher.VerifyHashedPassword(inputUser, databaseUser.PasswordHash, inputUser.PasswordHash);
            return Task.FromResult(result == PasswordVerificationResult.Success);
        }

        public async Task<User?> GetUserByNameAsync(string name)
        {
            return await _repository.GetUserNullableAsync(name);
        }

        private async Task<int> CalculateMonthStepsAsync(User u)
        {
            DateOnly oneMonthAgo = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1).Date);
            var stepsToSum = await _stepsRepository.EntriesAfterDateAsync(oneMonthAgo, u.Id);
            return stepsToSum.Sum(e => e.StepCount);
        }

        public async Task<ProfileInfoResponse> GetUserInfoAsync(string username)
        {
            User user = await _repository.GetUserAsync(username);
            ProfileInfoResponse r = new ProfileInfoResponse();
            var entryToday = await _stepsRepository.EntryByDateAsync(DateOnly.FromDateTime(DateTime.UtcNow), user.Id);
            r.createdAt = user.CreatedAt;
            r.accountAge = Math.Max(0, (int)Math.Floor((DateTime.UtcNow - r.createdAt).TotalDays));
            if (entryToday is not null)
                r.stepsToday = entryToday.StepCount;
            else
                r.stepsToday = 0;
            r.stepsThisMonth = await CalculateMonthStepsAsync(user);
            r.equippedSkin = await _skinService.GetEquippedSkinNameAsync(user.Id);

            return r;
        }
    }
}
