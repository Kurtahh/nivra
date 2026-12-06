using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AccountController : ControllerBase, IAccountController
{
    private readonly IAccountService _service;

    public AccountController(IAccountService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAccounts()
    {
        return Ok(await _service.GetAccountsAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetAccountById(int id)
    {
        var account = await _service.GetAccountByIdAsync(id);
        if (account == null)
        {
            return NotFound(new { message = "Account not found." });
        }

        return Ok(account);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAccount([FromBody] Account account)
    {
        try
        {
            var createdAccount = await _service.CreateAccountAsync(account);
            return CreatedAtAction(nameof(GetAccountById), new { id = createdAccount.Id }, createdAccount);
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateAccount(int id, [FromBody] Account account)
    {
        try
        {
            var updatedAccount = await _service.UpdateAccountAsync(id, account);
            if (updatedAccount == null)
            {
                return NotFound(new { message = "Account not found." });
            }

            return Ok(updatedAccount);
        }
        catch (ArgumentException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteAccount(int id)
    {
        if (!await _service.DeleteAccountAsync(id))
        {
            return NotFound(new { message = "Account not found." });
        }

        return NoContent();
    }
}
