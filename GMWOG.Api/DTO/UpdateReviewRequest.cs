namespace GMWOG.Api.DTO;

public record UpdateReviewRequest(
    int Rating,
    string Comment
);