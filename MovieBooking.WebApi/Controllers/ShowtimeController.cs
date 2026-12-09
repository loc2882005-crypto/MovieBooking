using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using MovieBooking.Application.Showtimes.DTOs;
using MovieBooking.Application.ShowTimes.Interfaces;
using MovieBooking.Application.ShowTimes.Services;
using Microsoft.AspNetCore.Authorization;

namespace MovieBooking.WebApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ShowtimesController : ControllerBase
{
    private readonly IShowtimeService _showtimeService;

    public ShowtimesController(IShowtimeService showtimeService)
    {
        _showtimeService = showtimeService;
    }

    [HttpGet]
    public async Task<IActionResult> GetShowtimes([FromQuery] int? movieId, [FromQuery] DateTime? date)
    {
        var showtimes = await _showtimeService.GetShowtimeAsync(movieId, date);
        return Ok(showtimes);
    }

    [Authorize(Roles ="Admin")]
    [HttpPost]
    public async Task<IActionResult> CreateShowtime([FromBody] CreateShowtimeDto request)
    {
        try
        {
            var created = await _showtimeService.CreateShowtimeAsync(request);
            return Ok(created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // Trả về mã 409 Conflict khi bị trùng khung giờ chiếu
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}/seats")]
    public async Task<IActionResult> GetSeatsByShowtime(int id)
    {
        try
        {
            var seats = await _showtimeService.GetSeatByShowtimeAsync(id);
            return Ok(seats);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}