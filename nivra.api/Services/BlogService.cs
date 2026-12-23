using backend.Interfaces;
using backend.Models;
using backend.Models.Requests;
using backend.Models.Responses;

namespace backend.Services
{
    public class BlogService : IBlogService
    {
        private readonly IBlogRepo _blogRepository;
        private readonly ISkinService _skinService;

        public BlogService(IBlogRepo blogRepository, ISkinService skinService)
        {
            _blogRepository = blogRepository;
            _skinService = skinService;
        }

        public async Task<List<BlogPostResponse>> GetAllPostsAsync()
        {
            List<BlogPost> posts = await _blogRepository.GetAllAsync();

            var skins = new Dictionary<int, string>();
            foreach (int userId in posts.Select(p => p.UserId).Distinct())
            {
                skins[userId] = await _skinService.GetEquippedSkinNameAsync(userId);
            }

            return posts
                .Select(p => new BlogPostResponse(
                    p.Id, p.Title, p.Content, p.Category, p.CreatedAt,
                    p.UserId, p.Username, skins[p.UserId]))
                .ToList();
        }

        public async Task CreatePostAsync(CreateBlogPostRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title))
                throw new ArgumentException("Post title cannot be empty.");

            if (string.IsNullOrWhiteSpace(request.Content))
                throw new ArgumentException("Post cannot be empty.");

            if (request.Title.Length > 100)
                throw new ArgumentException("Title cannot exceed 100 characters.");

            if (request.Content.Length > 2500)
                throw new ArgumentException("Content cannot exceed 2500 characters.");

            if (!Enum.IsDefined(request.Category))
                throw new ArgumentException("Invalid blog category.");

            var user = await _blogRepository.GetUserAsync(request.UserId);

            if (user == null)
                throw new ArgumentException("User not found");

            var post = new BlogPost
            {
                Title = request.Title,
                Content = request.Content,
                Category = request.Category,
                UserId = user.Id,
                Username = user.Username
            };

            await _blogRepository.AddAsync(post);
        }

        public async Task<bool> DeletePostAsync(int postId, int userId)
        {
            return await _blogRepository.DeleteAsync(postId, userId);
        }
    }
}
