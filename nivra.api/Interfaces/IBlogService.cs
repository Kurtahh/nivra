using backend.Models.Requests;
using backend.Models.Responses;

namespace backend.Interfaces
{
    public interface IBlogService
    {
        Task<List<BlogPostResponse>> GetAllPostsAsync();
        Task CreatePostAsync(CreateBlogPostRequest request);
        Task<bool> DeletePostAsync(int postId, int userId);
    }
}
