using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShopApis.DTOs;
using ShopApis.Interface;
using ShopApis.Service;
using System.Net;

namespace ShopApis.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        IAuthService service;
        public AuthController(IAuthService service)
        {
            this.service = service;
        }


        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            try
            {
                var result = await service.RegisterAsync(dto);
                return StatusCode(201, ApiResponse<AuthResponseDto>
                    .SuccessResponse(result, "User registered successfully", 1));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ApiResponse<object>.Fail("Registration failed", "DUPLICATE_RECORD", ex.Message));
            }
        }



        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            try
            {
                var remoteIp = HttpContext.Connection.RemoteIpAddress;
                var ip = remoteIp == null ? null
                       : remoteIp.IsIPv4MappedToIPv6 ? remoteIp.MapToIPv4().ToString()
                       : IPAddress.IsLoopback(remoteIp) ? "127.0.0.1"
                       : remoteIp.ToString();
                var result = await service.LoginAsync(dto, ip);
                return Ok(ApiResponse<AuthResponseDto>.SuccessResponse(result, "Login successful", 1));
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ApiResponse<object>.Fail("Login failed", "INVALID_CREDENTIALS", ex.Message));
            }
        }
    }
}
