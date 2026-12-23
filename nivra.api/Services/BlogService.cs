using backend.Enums;
using backend.Interfaces;
using backend.Models;
using backend.Models.Requests;
using backend.Models.Responses;
using backend.Repositories;

namespace backend.Services
{
    public class BlogService
    {
        private readonly BlogRepo _blogRepository;
        private readonly ISkinService _skinService;

        public BlogService(BlogRepo blogRepository, ISkinService skinService)
        {
            _blogRepository = blogRepository;
            _skinService = skinService;
        }

        // Kept until nothing (tests included) calls it any more.
        public List<BlogPost> GetAllPosts()
        {
            return _blogRepository.GetAll();
        }

        public async Task<List<BlogPostResponse>> GetAllPostsAsync()
        {
            List<BlogPost> posts = _blogRepository.GetAll();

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

        public void CreatePost(CreateBlogPostRequest request)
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

            var user = _blogRepository.GetUser(request.UserId);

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

            _blogRepository.Add(post);
        }
        public bool DeletePost(int postId, int userId)
        {
            return _blogRepository.Delete(postId, userId);
        }
    }
}
