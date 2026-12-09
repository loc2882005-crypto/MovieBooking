

using System.Text.Json.Serialization;

namespace MovieBooking.Application.Bookings.DTOs
{
    public class CreateBookingDto
    {
        //Ẩn UserId trên Swagger JSON
        [JsonIgnore] //ẩn khỏi JSON Body trên Swagger, không cho client tự truyền giả tạo
        public string UserId { get; set; } = string.Empty;  
        public int ShowtimeId { get; set; }
        public List<int> SeatIds { get; set; } = new();
    }
}
