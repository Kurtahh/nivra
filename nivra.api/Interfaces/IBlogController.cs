using backend.Models.Requests;
using Microsoft.AspNetCore.Mvc;

namespace backend.Interfaces
{
    public interface IBlogController
    {
        Task<IActionResult> GetAllPosts();
        Task<IActionResult> CreatePost(CreateBlogPostRequest request);
        Task<IActionResult> DeletePost(int postId, int userId);
    }
}
