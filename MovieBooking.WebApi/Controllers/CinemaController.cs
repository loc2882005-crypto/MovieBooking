using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using MovieBooking.Application.Cinemas.DTOs;
using MovieBooking.Application.Cinemas.Interfaces;
using Microsoft.AspNetCore.Authorization;
namespace MovieBooking.WebApi.Controllers;

[Route("api/[Controller]")]
[ApiController]

//kế thừa controllerBase. Lý do Web Api chỉ trả về dữ liệu JSON và mã trạng thái HTTP
public class CinemaController : ControllerBase
{
    private readonly ICinemaService _cinemaService;
    public CinemaController(ICinemaService cinemaService)
    {
        _cinemaService = cinemaService;
    }
    [HttpGet]
    public async Task<IActionResult> GetAllCinema()
    {
        var cinema = await _cinemaService.getAllCinemaAsync();
        return Ok(cinema);
    }
    [Authorize(Roles ="Admin")]
    [HttpPost]
    public async Task<IActionResult> CreateCinema([FromBody] CreateCinemaDto request)
    {
        var createCinema = await _cinemaService.CreateCinemaAsync(request);
        return Ok(createCinema);
    }

    [HttpGet("{cinemaId:int}/rooms")]
    public async Task<IActionResult> GetRoomByCinema(int cinemaId)
    {
        var rooms = await _cinemaService.GetRoomByCinemaIdAsync(cinemaId);
        return Ok(rooms);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("rooms")]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomDto request)
    {
        try
        {
            var createRoom = await _cinemaService.CreateRoomAsync(request);
            return Ok(createRoom);
        }
        catch (KeyNotFoundException ex)
        {

            return NotFound(new {message = ex.Message});
        }
        catch (ArgumentException ex)
        {

            return BadRequest(new {message = ex.Message});
        }
    }

}
