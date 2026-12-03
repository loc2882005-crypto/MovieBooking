namespace MovieBooking.Application.Showtimes.DTOs;

public class CreateShowtimeDto
{
    public int MovieId { get; set; }
    public int RoomId { get; set; }
    public DateTime StartTime { get; set; }
    public decimal BasePrice { get; set; }
}