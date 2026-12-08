namespace GMWOG.Api.DTO;

public record CreateOrderRequest(
    string DeliveryMethod,
    string? DeliveryAddress,
    int? PickupPointId
);