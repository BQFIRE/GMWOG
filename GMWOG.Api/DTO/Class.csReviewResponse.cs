namespace GMWOG.Api.DTO;

public record ReviewResponse(
    int Id,
    int UserId,
    string UserName,
    int ProductId,
    string ProductName,
    int Rating,
    string Comment,
    DateTime CreatedAt
);