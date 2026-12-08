namespace GMWOG.Api.DTO;

public record OrderItemResponse(
    int Id,
    int ProductId,
    string Name,
    int Quantity,
    decimal PurchasePrice,
    decimal LineTotal
);