using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Interfaces;

public interface IAccountController
{
    Task<IActionResult> GetAccounts();
    Task<IActionResult> GetAccountById(int id);
    Task<IActionResult> CreateAccount(Account account);
    Task<IActionResult> UpdateAccount(int id, Account account);
    Task<IActionResult> DeleteAccount(int id);
}
