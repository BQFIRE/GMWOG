namespace GMWOG.Api.DTO;

public record FavoriteResponse(
    int Id,
    int ProductId,
    string Name,
    decimal Price,
    string? ImagePath,
    bool IsAvailable,
    DateTime AddedAt
);