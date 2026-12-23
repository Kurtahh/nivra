using backend.Enums;

namespace backend.Models.Responses;

public record BlogPostResponse(
    int Id,
    string Title,
    string Content,
    BlogCategory Category,
    DateTime CreatedAt,
    int UserId,
    string Username,
    string EquippedSkin);
