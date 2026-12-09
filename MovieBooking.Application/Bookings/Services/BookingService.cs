using Microsoft.EntityFrameworkCore;
using MovieBooking.Application.Bookings.DTOs;
using MovieBooking.Application.Bookings.Interfaces;
using MovieBooking.Application.Common.Interfaces;
using MovieBooking.Domain.Entities;
using MovieBooking.Domain.Enums;

namespace MovieBooking.Application.Bookings.Services;

public class BookingService : IBookingService
{
    private readonly IApplicationDbContext _context;

    public BookingService(IApplicationDbContext context)
    {
        _context = context;
    }
    public async Task CancelBookingAsync(int bookingId,string? currentUserId = null, bool isAdmin = false)
    {
        var booking = await _context.Bookings
        .Include(b => b.Showtime)
        .Include(b => b.BookingDetails)
        .FirstOrDefaultAsync(b => b.Id == bookingId);

        if(booking == null)
        {
            throw new KeyNotFoundException($"Không tìm thấy đơn đặt vé có Id = {bookingId}");
        }

        //chốt chặn IDOR : chỉ chính chủ đặt vé hoặc Admim mới được phép hủy
        if(!isAdmin && !string.IsNullOrEmpty(currentUserId) && booking.UserId != currentUserId)
        {
            throw new UnauthorizedAccessException("Bạn không có quyền hủy đơn đặt vé của người khác.");
        }

        if (booking.Status == BookingStatus.Cancelled)
        {
            throw new InvalidOperationException("Đơn đặt vé này đã được hủy trước đó.");
        }

        if (booking.Showtime.StartTime <= DateTime.Now)
        {
            throw new InvalidOperationException("Không thể hủy vé khi suất chiếu đã bắt đầu hoặc đã kết thúc.");
        }

        

        booking.Status = BookingStatus.Cancelled;
        _context.BookingDetails.RemoveRange(booking.BookingDetails);

        await _context.SaveChangesAsync();
    }

    public async Task<BookingDto> CreateBookingAsync(CreateBookingDto request)
    {
        // 1. Kiểm tra danh sách ghế đầu vào và loại bỏ ID trùng lặp nếu client gửi nhầm
        if (request.SeatIds == null || request.SeatIds.Count == 0)
        {
            throw new ArgumentException("Vui lòng chọn ít nhất 1 ghế để đặt vé.");
        }
        var distinctSeatIds = request.SeatIds.Distinct().ToList();

        // 2. Kiểm tra UserId hợp lệ và Suất chiếu có tồn tại & còn hiệu lực không
        // (Sẽ nối vào bảng Users / Identity khi làm module Đăng nhập ở Giai đoạn 4)
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new ArgumentException("UserId không được để trống!");
        }

        var showtime = await _context.Showtimes
            .Include(s => s.Movie)
            .Include(s => s.Room)
                .ThenInclude(r => r.Cinema)
            .FirstOrDefaultAsync(s => s.Id == request.ShowtimeId);

        if (showtime == null)
        {
            throw new KeyNotFoundException($"Không tìm thấy suất chiếu có Id = {request.ShowtimeId}");
        }

        if (showtime.StartTime <= DateTime.Now)
        {
            throw new InvalidOperationException("Không thể đặt vé cho suất chiếu đã bắt đầu hoặc đã kết thúc.");
        }
        // 3. Lấy thông tin các ghế được chọn và xác minh chúng thuộc đúng phòng chiếu của suất này
        var selectedSeats = await _context.Seats
            .Where(s => distinctSeatIds.Contains(s.Id) && s.RoomId == showtime.RoomId && s.IsActive)
            .ToListAsync();
        if (selectedSeats.Count != distinctSeatIds.Count)
        {
            throw new ArgumentException("Một hoặc nhiều ghế được chọn không hợp lệ hoặc không thuộc phòng chiếu này.");
        }
        // 4. Kiểm tra xem có ghế nào đã bị người khác đặt trước chưa
        var alreadyBookedSeats = await _context.BookingDetails
            .AsNoTracking()
            .Where(bd => bd.ShowtimeId == request.ShowtimeId
                      && distinctSeatIds.Contains(bd.SeatId)
                      && bd.Booking.Status != BookingStatus.Cancelled)
            .Select(bd => bd.Seat.SeatCode)
            .ToListAsync();
        if (alreadyBookedSeats.Count > 0)
        {
            string occupiedList = string.Join(", ", alreadyBookedSeats);
            throw new InvalidOperationException($"Các ghế sau đã có người đặt: {occupiedList}. Vui lòng chọn ghế khác.");
        }

        //5. Tính giá từng ghế trên Server và gom Booking + BookingDetail vào một unit of work
        decimal totalAmount = 0;
        var bookingDetails = new List<BookingDetail>();
        var seatDetailDtos = new List<BookingSeatDetailDto>();

        foreach (var seat in selectedSeats)
        {
            decimal seatPrice = seat.SeatType == SeatType.VIP
                ? showtime.BasePrice + 20000m
                : showtime.BasePrice;

            totalAmount += seatPrice;

            bookingDetails.Add(new BookingDetail
            {
                ShowtimeId = showtime.Id,
                SeatId = seat.Id,
                Price = seatPrice // Nếu Entity BookingDetail của bạn đặt là UnitPrice thì sửa lại thành UnitPrice
            });

            seatDetailDtos.Add(new BookingSeatDetailDto
            {
                SeatId = seat.Id,
                SeatCode = seat.SeatCode,
                SeatType = seat.SeatType.ToString(),
                Price = seatPrice
            });

        }
        var booking = new Booking
        {
            BookingCode =$"BK-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
            UserId = request.UserId.Trim(),
            ShowtimeId=showtime.Id,
            BookingDate = DateTime.Now, // Nếu Entity Booking đặt là CreatedAt thì sửa lại thành CreatedAt
            TotalAmount = totalAmount,
            Status = BookingStatus.Confirmed,
            BookingDetails = bookingDetails
        };
        _context.Bookings.Add(booking);

        try
        {
            // EF Core tự động bọc cả Booking và danh sách BookingDetails vào 1 Transaction duy nhất
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Bắt trường hợp 2 request cùng vượt qua bước 4 tại 1 thời điểm và đụng Unique Index dưới SQL Server
            throw new InvalidOperationException("Rất tiếc, một trong các ghế bạn chọn vừa có người khác đặt trước. Vui lòng thử lại.");
        }

        return new BookingDto
        {
            Id = booking.Id,
            BookingCode = booking.BookingCode,
            UserId = booking.UserId,
            MovieTitle = showtime.Movie.Title,
            CinemaName = showtime.Room.Cinema.Name,
            RoomName = showtime.Room.Name,
            ShowtimeStart = showtime.StartTime,
            BookingDate = booking.BookingDate,
            TotalAmount = booking.TotalAmount,
            Status = booking.Status.ToString(),
            Seats = seatDetailDtos.OrderBy(s => s.SeatCode).ToList()
        };

    }

    public async Task<List<BookingDto>> GetBookingByUserIdAsync(string userId)
    {
        if(string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId không được để trống.");

        string nomalizeUserId = userId.Trim();
        return await _context.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == nomalizeUserId)
            .OrderByDescending(b => b.BookingDate)
            .Select(b => new BookingDto
            {
                Id = b.Id,
                BookingCode = b.BookingCode,
                UserId = b.UserId,
                MovieTitle = b.Showtime.Movie.Title,//khi select, EF nhìn vào các navigation properties và sẽ tự động sinh các lệnh inner join dưới SQL Server
                CinemaName = b.Showtime.Room.Cinema.Name,
                RoomName = b.Showtime.Room.Name,
                ShowtimeStart = b.Showtime.StartTime,
                BookingDate = b.BookingDate,
                TotalAmount = b.TotalAmount,
                Status = b.Status.ToString(),//chuyển kiểu Enum(0,1,2) thành các chữ dễ đọcM
                Seats = b.BookingDetails
                        .OrderBy(bd=> bd.Seat.SeatCode)
                        .Select(bd=> new BookingSeatDetailDto
                        {
                            SeatId = bd.SeatId,
                            SeatCode = bd.Seat.SeatCode,
                            SeatType = bd.Seat.SeatType.ToString(),
                            Price = bd.Price
                        }).ToList()
                        
            }).ToListAsync();
        
    }
}
