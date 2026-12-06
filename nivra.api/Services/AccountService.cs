using backend.Interfaces;
using backend.Models;

namespace backend.Services;

public class AccountService : IAccountService
{
    private readonly IShopRepository<Account> _repository;

    public AccountService(IShopRepository<Account> repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<Account>> GetAccountsAsync()
    {
        return await _repository.GetAllItemsAsync();
    }

    public async Task<Account?> GetAccountByIdAsync(int id)
    {
        return await _repository.GetByIdNullableAsync(id);
    }

    public async Task<Account> CreateAccountAsync(Account account)
    {
        ValidateAccount(account);

        account.Id = 0;
        await _repository.AddAsync(account);

        return account;
    }

    public async Task<Account?> UpdateAccountAsync(int id, Account account)
    {
        ValidateAccount(account);

        var existingAccount = await _repository.GetByIdNullableAsync(id);
        if (existingAccount == null)
        {
            return null;
        }

        existingAccount.Name = account.Name;
        existingAccount.Balance = account.Balance;

        await _repository.UpdateAsync(existingAccount);

        return existingAccount;
    }

    public async Task<bool> DeleteAccountAsync(int id)
    {
        var existingAccount = await _repository.GetByIdNullableAsync(id);
        if (existingAccount == null)
        {
            return false;
        }

        await _repository.DeleteAsync(existingAccount);

        return true;
    }

    private static void ValidateAccount(Account account)
    {
        if (string.IsNullOrWhiteSpace(account.Name))
        {
            throw new ArgumentException("Account name cannot be empty.");
        }

        if (account.Balance < 0)
        {
            throw new ArgumentException("Account balance cannot be negative.");
        }
    }
}
