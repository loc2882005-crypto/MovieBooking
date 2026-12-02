namespace MovieBooking.Application.Cinemas.DTOs;

public class RoomDto
{
    public int Id { get; set; }
    public int CinemaId { get; set; }
    public string CinemaName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int TotalRows { get; set; }
    public int TotalColumns { get; set; }
    public int TotalSeats { get; set; }
}