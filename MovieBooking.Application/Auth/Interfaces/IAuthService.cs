
using MovieBooking.Application.Auth.DTOs;

namespace MovieBooking.Application.Auth.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto request);
    Task<AuthResponseDto> LoginAsync(LoginDto request);

}
