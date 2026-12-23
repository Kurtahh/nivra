using backend.Enums;
using backend.Interfaces;
using backend.Models;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FriendController : ControllerBase, IFriendController
    {
        private readonly IFriendService _service;

        public FriendController(IFriendService service)
        {
            _service = service;
        }

        [HttpPost]
        [Route("SendRequest")]
        public async Task<IActionResult> SendRequest(SendFriendRequestBody body)
        {
            return ToResponse(await _service.SendRequestAsync(body.RequesterId, body.AddresseeUsername));
        }

        [HttpPost]
        [Route("Accept/{userId:int}/{friendshipId:int}")]
        public async Task<IActionResult> AcceptRequest(int userId, int friendshipId)
        {
            return ToResponse(await _service.AcceptRequestAsync(userId, friendshipId));
        }

        [HttpDelete]
        [Route("Remove/{userId:int}/{friendshipId:int}")]
        public async Task<IActionResult> Remove(int userId, int friendshipId)
        {
            return ToResponse(await _service.RemoveAsync(userId, friendshipId));
        }

        [HttpGet]
        [Route("List/{userId:int}")]
        public async Task<IActionResult> GetFriends(int userId)
        {
            return Ok(await _service.GetFriendsAsync(userId));
        }

        [HttpGet]
        [Route("Requests/{userId:int}")]
        public async Task<IActionResult> GetRequests(int userId)
        {
            return Ok(await _service.GetRequestsAsync(userId));
        }

        [HttpGet]
        [Route("Status/{userId:int}/{otherUsername}")]
        public async Task<IActionResult> GetRelation(int userId, string otherUsername)
        {
            FriendRelationResponse? relation = await _service.GetRelationAsync(userId, otherUsername);
            if (relation is null)
            {
                return NotFound(new { message = "User not found." });
            }

            return Ok(relation);
        }

        private IActionResult ToResponse(FriendResult result)
        {
            return result switch
            {
                FriendResult.Success => Ok(),
                FriendResult.UserNotFound => NotFound(new { message = "No user with that username." }),
                FriendResult.FriendshipNotFound => NotFound(new { message = "That request no longer exists." }),
                FriendResult.CannotFriendSelf => BadRequest(new { message = "You cannot add yourself." }),
                FriendResult.AlreadyFriends => Conflict(new { message = "You are already friends." }),
                FriendResult.AlreadyRequested => Conflict(new { message = "A request is already pending." }),
                FriendResult.NotAllowed => StatusCode(StatusCodes.Status403Forbidden, new { message = "Not allowed." }),
                _ => StatusCode(StatusCodes.Status500InternalServerError)
            };
        }
    }
}
