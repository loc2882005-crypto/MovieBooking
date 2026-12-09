
using Microsoft.EntityFrameworkCore.Storage.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MovieBooking.Application.Common.Interfaces;
using MovieBooking.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Text;

namespace MovieBooking.Infrastructure.Authentication
{
    public class JwtTokenGenerator : IJwtTokenGenerator
    {
        private readonly IConfiguration _configuration;
        public JwtTokenGenerator(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(User user)
        {
            //Cụm 1 : Đọc thông số cấu hình từ appsettings.json
            string secretKey = _configuration["JwtSettings:SecretKey"]
                ?? throw new InvalidOperationException("Chưa cấu hình JwtSettings:SecretKey trong appsettings.json");
            string issuer = _configuration["JwtSettings:Issuer"] ?? "MovieBookingApi";
            string audience = _configuration["JwtSettings:Audience"] ?? "MovieBookingClient";
            int expiryMinutes = int.TryParse(_configuration["JwtSettings:ExpiryMinutes"], out int minutes)
                ? minutes : 120;

            //Cụm 2 : Ghi thông tin định danh lên mặt thẻ(payload/Claims)
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name,user.FullName),
                new Claim(ClaimTypes.Role,user.Role.ToString())
            };

            //Cụm 3 : Tạo con dấu chữ ký HMAC-SHA256 từ SecretKey(ít nhất 32 ký tự)
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            //Cụm 4 : Đóng gói và xuất ra chuỗi Token 3 khúc(Header.Payload.Signature)
            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
                signingCredentials:credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        
    }
}
