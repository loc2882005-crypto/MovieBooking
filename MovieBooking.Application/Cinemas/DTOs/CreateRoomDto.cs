namespace MovieBooking.Application.Cinemas.DTOs;

public class CreateRoomDto
{
    public int CinemaId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TotalRows { get; set; }
    public int TotalColumns { get; set; }
}