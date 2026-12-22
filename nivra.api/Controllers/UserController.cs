using backend.Enums;
using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase, IUserController
    {
        private readonly IUserService _service;
        private readonly IStepsService _stepsService;

        public UserController(IUserService service, IStepsService serviceStepEntry)
        {
            _service = service;
            _stepsService = serviceStepEntry;
        }

        [HttpPost]
        public async Task<IActionResult> CreateUserOnSignUp(User user)
        {
            if (await _service.SignUpUserAsync(user) == Status.Failure)
            {
                return Conflict(new
                {
                    message = "Username already exist or you entered not secure password!"
                });
            }

            return Ok("Sign up was successful");
        }

        [HttpPost]
        [Route("Authenticate")]
        public async Task<IActionResult> AuthenticateUser(User user)
        {
            var databaseUser = await _service.CheckIfUsernameExistsAsync(user.Username);
            if (databaseUser == null)
            {
                Console.WriteLine("Username doesn't exist!");
                return NotFound(new[] { "Username doesn't exist!", "false" });
            }

            if (!await _service.CheckPasswordAsync(user, databaseUser))
            {
                Console.WriteLine("Password is not correct!");
                return NotFound(new[] { "Password is not correct!", "false" });
            }

            Console.WriteLine("Login successful!");
            return Ok(new[] { "Login successful!", "true", databaseUser.Id.ToString() });
        }

        [HttpGet]
        [Route("TodaySteps/{id:long}")]
        public async Task<IActionResult> GetTodaySteps(long id)
        {
            return Ok(await _stepsService.GetTodayStepsAsync(id));
        }

        [HttpGet]
        [Route("Profile/{username}")]
        public async Task<IActionResult> GetUserInfo(string username)
        {
            return Ok(await _service.GetUserInfoAsync(username));
        }
    }
}
