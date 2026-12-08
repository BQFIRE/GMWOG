namespace GMWOG.Api.DTO;

public record PickupPointResponse(
    int Id,
    string Name,
    string Address,
    string WorkingHours,
    bool IsAvailable
);