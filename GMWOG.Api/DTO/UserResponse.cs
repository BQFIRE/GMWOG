namespace GMWOG.Api.DTO;

public record UserResponse(
    int Id,
    string Login,
    int RoleId,
    string RoleName,
    DateTime CreatedAt
);