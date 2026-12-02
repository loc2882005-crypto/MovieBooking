
using MovieBooking.Application.Cinemas.DTOs;

namespace MovieBooking.Application.Cinemas.Interfaces
{
    public interface ICinemaService
    {
        Task<List<CinemaDto>> getAllCinemaAsync();
        Task<CinemaDto> CreateCinemaAsync(CreateCinemaDto request);
        Task<List<RoomDto>> GetRoomByCinemaIdAsync(int CinemaId);
        Task<RoomDto> CreateRoomAsync(CreateRoomDto request);
    }
}
