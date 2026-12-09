using Microsoft.EntityFrameworkCore;
using MovieBooking.Application.Auth.DTOs;
using MovieBooking.Application.Auth.Interfaces;
using MovieBooking.Application.Common.Interfaces;
using MovieBooking.Domain.Entities;
using MovieBooking.Domain.Enums;
using System.Data.Common;

namespace MovieBooking.Application.Auth.Services;

public class AuthService : IAuthService
{
    private readonly IApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    public AuthService(IApplicationDbContext context,
                       IPasswordHasher passwordHasher,
                       IJwtTokenGenerator jwtTokenGenerator)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }
    public async Task<AuthResponseDto> LoginAsync(LoginDto request)
    {
        //kiểm tra đầu vào rỗng
        if(string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ArgumentException("Vui lòng nhập đầy đủ thông tin Email và mật khẩu!");
        }
        string normalizeEmail = request.Email.Trim().ToLowerInvariant();

        //Cụm 2 : Đọc User từ DB bằng AsNotracking()(chỉ đọc, tối ưu RAM)
        var user = await _context.Users
                   .AsNoTracking()
                   .FirstOrDefaultAsync(u=> u.Email==normalizeEmail);

        //Cụm 3 : Xác thực mật khẩu và chống dò tài khoản
        if(user == null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Email hoặc mật khẩu không chính xác");
        }
        //Cụm 4 : Cấp thẻ bài JWT và trả về DTO
        return BuildAuthResponse(user);
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto request)
    {
        //Cụm 1 : Vòng kiểm tra dữ liệu đầu vào & chuẩn hóa trên RAM
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            throw new ArgumentException("Họ tên không được để trống");
        }
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            throw new ArgumentException("Email không được để trống");
        }
        if(string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new ArgumentException("Mật khẩu phải có ít nhất 6 kí tự");
        }

        string normalizeEmail = request.Email.Trim().ToLowerInvariant();

        //Cụm 2 : Kiểm tra trùng email(SARGable query -> tận dụng B-Tree Index Seek)
        bool emailExists = await _context.Users
                            .AsNoTracking()
                            .AnyAsync(u=> u.Email == normalizeEmail);
        if (emailExists)
        {
            throw new InvalidOperationException("Email này đã được sử dụng");
        }

        //Cụm 3 : Băm mật khẩu, lưu DB & Bắt lỗi tranh chấp đồng thời
        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizeEmail,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            Role = UserRole.Customer,
            CreatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch(DbUpdateException)
        {
            throw new InvalidOperationException("Email này đã được sử dụng");
        }

        //Cụm 4 : Phát hành thẻ JWT luôn để khách đăng ký xong vào thẳng app
        return BuildAuthResponse(user);
        
    }

    private AuthResponseDto BuildAuthResponse(User user)
    {
        string token = _jwtTokenGenerator.GenerateToken(user);

        return new AuthResponseDto
        {
            Token = token,
            UserId = user.Id.ToString(),
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.ToString()
        };
    }
}
