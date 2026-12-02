
namespace MovieBooking.Application.Cinemas.DTOs;
public class CinemaDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Hotline { get; set; } = string.Empty;
}