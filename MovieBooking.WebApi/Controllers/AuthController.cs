using Microsoft.AspNetCore.Mvc;
using MovieBooking.Application.Auth.DTOs;
using MovieBooking.Application.Auth.Interfaces;

namespace MovieBooking.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto request)
    {
        try
        {
            var result = await _authService.RegisterAsync(request);
            return Ok(result);
        }
        catch(ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch(InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody]  LoginDto request)
    {
        try
        {
            var result = await _authService.LoginAsync(request);
            return Ok(result);
        }
        catch(ArgumentException ex)
        {
            return BadRequest(new {message  = ex.Message});
        }
        catch(UnauthorizedAccessException ex)
        {
            return Unauthorized(new {message  = ex.Message});
        }
    }

}
