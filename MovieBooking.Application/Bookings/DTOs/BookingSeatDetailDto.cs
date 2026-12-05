using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieBooking.Application.Bookings.DTOs
{
    public class BookingSeatDetailDto
    {
        public int SeatId { get; set; }
        public string SeatCode { get; set; } = string.Empty;
        public string SeatType { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}
