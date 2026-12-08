namespace GMWOG.Api.DTO;

public record CreateReviewRequest(
    int ProductId,
    int Rating,
    string Comment
);