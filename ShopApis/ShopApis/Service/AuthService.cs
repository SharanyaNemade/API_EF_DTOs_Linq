using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ShopApis.Data;
using ShopApis.DTOs;
using ShopApis.Interface;
using ShopApis.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ShopApis.Service
{
    public class AuthService : IAuthService
    {
        ApplicationDbContext db;
        IConfiguration config;

        public AuthService(ApplicationDbContext db, IConfiguration config)
        {
            this.db = db;
            this.config = config;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            var username = dto.Username.Trim();
            var email = dto.Email.Trim().ToLower();

            if (await db.Users.AnyAsync(u => u.Username == username))
                throw new InvalidOperationException($"Username '{username}' is already taken.");

            if (await db.Users.AnyAsync(u => u.Email == email))
                throw new InvalidOperationException("Email is already registered.");

            var user = new User
            {
                Username = username,
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),  // hash, never plain text
                Role = "User",
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return BuildResponse(user);
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto, string? ipAddress)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == dto.Username.Trim());

            // same message for "no such user" and "wrong password" so attackers learn nothing
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                throw new UnauthorizedAccessException("Invalid username or password.");

            if (!user.isActive)
                throw new UnauthorizedAccessException("Account is disabled.");

            user.LastLoginAt = DateTime.UtcNow;
            db.LoginHistories.Add(new LoginHistory
            {
                UserId = user.Id,
                LoginTime = user.LastLoginAt.Value,
                IpAddress = ipAddress
            });
            await db.SaveChangesAsync();

            return BuildResponse(user);
        }

        // Creates the JWT and the response sent to the client
        private AuthResponseDto BuildResponse(User user)
        {
            var expires = DateTime.UtcNow.AddMinutes(config.GetValue<int>("Jwt:ExpiryMinutes"));

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

            var token = new JwtSecurityToken(
                issuer: config["Jwt:Issuer"],
                audience: config["Jwt:Audience"],
                claims: claims,
                expires: expires,
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

            return new AuthResponseDto
            {
                UserId = user.Id,
                Username = user.Username,
                Role = user.Role,
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAt = expires,
                LastLoginAt = user.LastLoginAt
            };
        }
    }
}
