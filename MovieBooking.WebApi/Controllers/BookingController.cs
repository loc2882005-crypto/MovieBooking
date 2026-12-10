using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using MovieBooking.Application.Bookings.DTOs;
using MovieBooking.Application.Bookings.Interfaces;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace MovieBooking.WebApi.Controllers;

[Authorize]//bắt buộc phải có thẻ JWT hợp lệ mới được vào bất kỳ API nào
[Route("api/[controller]")]
[ApiController]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }
    [HttpPost]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingDto request)
    {
        try
        {
            //tự động rút UserId từ mặt thẻ JWT(ClaimTypes.NameIdentifier)
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "Token không hợp lệ hoặc thiếu định danh người dùng" });
            }
            request.UserId = userId;
            var booking = await _bookingService.CreateBookingAsync(request);
            return Ok(booking);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
    //Khách không cần(và không được) truyền UserId trên URL nữa
    [HttpGet("my-bookings")]
    public async Task<IActionResult> GetMyBooking()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "Token không hợp lệ." });
        }
        var bookings = await _bookingService.GetBookingByUserIdAsync(userId);
        return Ok(bookings);
    }

    [HttpPut("{id:int}/cancel")]
    public async Task<IActionResult> CancelBooking(int id)
    {
        try
        {
            string? currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isAdmin = User.IsInRole("Admin");

            await _bookingService.CancelBookingAsync(id,currentUserId,isAdmin);
            return Ok(new { message = "Hủy đặt vé thành công." });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403,new {message = ex.Message});
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}