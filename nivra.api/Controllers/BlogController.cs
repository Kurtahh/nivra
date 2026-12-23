using backend.Interfaces;
using backend.Models.Requests;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BlogController : ControllerBase, IBlogController
    {
        private readonly IBlogService _blogService;

        public BlogController(IBlogService blogService)
        {
            _blogService = blogService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllPosts()
        {
            var posts = await _blogService.GetAllPostsAsync();
            return Ok(posts);
        }

        [HttpPost]
        public async Task<IActionResult> CreatePost([FromBody] CreateBlogPostRequest request)
        {
            try
            {
                await _blogService.CreatePostAsync(request);
                return Ok("Post created successfully.");
            }
            catch (ArgumentException e)
            {
                return BadRequest(e.Message);
            }
        }

        [HttpDelete("{postId}")]
        public async Task<IActionResult> DeletePost(int postId, [FromQuery] int userId)
        {
            bool deleted = await _blogService.DeletePostAsync(postId, userId);

            if (!deleted)
                return NotFound("Post not found or you cannot delete it.");

            return Ok("Post deleted successfully.");
        }
    }
}
