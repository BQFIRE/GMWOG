namespace GMWOG.Api.DTO;

public record AddCartItemRequest(
    int ProductId,
    int Quantity
);