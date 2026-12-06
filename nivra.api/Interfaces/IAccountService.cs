using backend.Models;

namespace backend.Interfaces;

public interface IAccountService
{
    Task<IEnumerable<Account>> GetAccountsAsync();
    Task<Account?> GetAccountByIdAsync(int id);
    Task<Account> CreateAccountAsync(Account account);
    Task<Account?> UpdateAccountAsync(int id, Account account);
    Task<bool> DeleteAccountAsync(int id);
}
