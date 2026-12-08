namespace GMWOG.Api.DTO;

public record CreateProductRequest(
    string Name,
    string Description,
    decimal Price,
    int CategoryId,
    string ImagePath,
    int Stock,
    int PackageQuantity,
    bool IsAvailable
);