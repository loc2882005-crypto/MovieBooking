namespace MovieBooking.Application.Showtimes.DTOs;

public class ShowtimeSeatDto
{
    public int SeatId { get; set; }
    public string SeatCode { get; set; } = string.Empty;
    public string RowLabel { get; set; } = string.Empty;
    public int ColumnNumber { get; set; }
    public string SeatType { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public bool IsBooked { get; set; }
}   