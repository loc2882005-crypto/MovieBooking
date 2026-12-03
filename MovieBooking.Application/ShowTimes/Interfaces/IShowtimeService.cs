using MovieBooking.Application.Showtimes.DTOs;

namespace MovieBooking.Application.ShowTimes.Interfaces
{
    public interface IShowtimeService
    {
        Task<List<ShowtimeDto>> GetShowtimeAsync(int? movieId, DateTime? date);
        Task<ShowtimeDto> CreateShowtimeAsync(CreateShowtimeDto request);
        Task<List<ShowtimeSeatDto>> GetSeatByShowtimeAsync(int showtimeId);
    }
}
