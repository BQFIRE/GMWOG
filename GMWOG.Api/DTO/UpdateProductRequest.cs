namespace GMWOG.Api.DTO;

public record UpdateProductRequest(
    string Name,
    string Description,
    decimal Price,
    int CategoryId,
    string ImagePath,
    int Stock,
    int PackageQuantity,
    bool IsAvailable
);