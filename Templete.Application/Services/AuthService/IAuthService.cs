using Template.Domain.Models;

namespace Template.Application.AuthService
{
    public interface IAuthService
    {
        Task<AuthResponse> RegisterAsync(UserRequest model);
        Task<AuthResponse> EditUser(EditUserRequest model);
        Task<AuthResponse> GetTokenAsync(TokenRequest model);
        Task<string> AddRoleAsync(AddRoleRequest model);
        Task<AuthResponse> RefreshTokenAsync(string token);
        Task<bool> RevokeTokenAsync(string token);
        //Task<DisplayRolePermissions> GetRolePermissionsAsync(int roleId);
        //Task<DisplayRolePermissions> AddPermissionsToRole(DisplayRolePermissions rolePermissions);
    }
}
