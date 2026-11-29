using ShopApis.DTOs;

namespace ShopApis.Interface
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto> LoginAsync(LoginDto dto, string? ipAddress);
    }
}
