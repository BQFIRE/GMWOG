namespace GMWOG.Api.DTO;

public record OrderResponse(
    int Id,
    int UserId,
    int StatusId,
    string StatusName,
    DateTime CreatedAt,
    decimal TotalAmount,
    string DeliveryMethod,
    string? DeliveryAddress,
    int? PickupPointId,
    List<OrderItemResponse> Items
);