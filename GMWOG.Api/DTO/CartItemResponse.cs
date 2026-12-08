namespace GMWOG.Api.DTO;

public record CartItemResponse(
    int Id,
    int ProductId,
    string Name,
    decimal Price,
    int Quantity,
    decimal TotalPrice
);