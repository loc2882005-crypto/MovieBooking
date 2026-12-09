
using MovieBooking.Application.Bookings.DTOs;

namespace MovieBooking.Application.Bookings.Interfaces
{
    public interface IBookingService
    {
       Task<BookingDto> CreateBookingAsync(CreateBookingDto request);
       Task<List<BookingDto>> GetBookingByUserIdAsync(string userId);
       Task CancelBookingAsync(int bookingId,string? currentUserId = null, bool isAdmin = false);
    }
}
