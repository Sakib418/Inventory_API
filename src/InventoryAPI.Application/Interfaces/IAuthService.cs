using InventoryAPI.Application.DTOs.Auth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InventoryAPI.Application.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto register);
        Task<AuthResponseDto> LoginAsync(LoginDto login);
        Task<AuthResponseDto> RefreshTokenAsync(string token,string refreshToken);
        Task LogoutAsync();
        Task<List<RoleDto>> GetRolesAsync();
    }
}
