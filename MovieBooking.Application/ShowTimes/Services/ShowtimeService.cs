using Microsoft.EntityFrameworkCore;
using MovieBooking.Application.Common.Interfaces;
using MovieBooking.Application.Showtimes.DTOs;
using MovieBooking.Application.ShowTimes.Interfaces;
using MovieBooking.Domain.Entities;
using MovieBooking.Domain.Enums;

namespace MovieBooking.Application.ShowTimes.Services;
public class ShowtimeService : IShowtimeService
    {
        private readonly IApplicationDbContext _context;
        public ShowtimeService(IApplicationDbContext context)
        {
          _context = context;
        }
        public async Task<List<ShowtimeDto>> GetShowtimeAsync(int? movieId, DateTime? date)
        {
        var query = _context.Showtimes
                     .AsNoTracking()
                     .AsQueryable();

        //lọc theo phim nếu Client truyền vào movieId
        if (movieId.HasValue)
        {
            query = query.Where(e=>e.MovieId == movieId.Value);
        }

        //lọc theo ngày nếu client truyền vào date
        if(date.HasValue)
        {
            var targetDate = date.Value.Date;
            query = query.Where(r=> r.StartTime.Date == targetDate);
        }

        return await query
            .OrderBy(s => s.StartTime)
            .Select(s =>new ShowtimeDto
            {
                Id = s.Id,
                MovieId = s.MovieId,
                MovieTitle = s.Movie.Title,
                CinemaId = s.Room.CinemaId,
                CinemaName = s.Room.Cinema.Name,
                RoomId = s.RoomId,
                RoomName = s.Room.Name,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                BasePrice = s.BasePrice

            }).ToListAsync();
                 
        }
        public async Task<ShowtimeDto> CreateShowtimeAsync(CreateShowtimeDto request)
        {
        if (request.BasePrice <= 0)
        {
            throw new ArgumentException("Giá vé cơ bản phải lớn hơn 0.");
        }
        var movie = await _context.Movies.FirstOrDefaultAsync(m=> m.Id == request.MovieId && m.IsActive);
        if(movie == null)
        {
            throw new KeyNotFoundException("Không tìm thấy phim hoạt động");
        }
        var room = await _context.Rooms
            .Include(r=> r.Cinema)
            .FirstOrDefaultAsync(r=> r.Id == request.RoomId);
        if(room == null) 
        {
            throw new KeyNotFoundException($"Không tìm thấy phòng chiếu có Id = {request.RoomId}");
        }

        //tự động tính giờ kết thúc = giờ bắt đầu + thời lượng phim + 15 phút dọn phòng
        var endTime = request.StartTime.AddMinutes(movie.DurationMinutes + 15);

        //kiểm tra trùng lịch chiếu trong cùng phòng(Overlap check)
        bool isOverlapping = await _context.Showtimes.AnyAsync(s =>
             s.RoomId == request.RoomId &&
             s.StartTime < endTime &&
             s.EndTime > request.StartTime);
        if (isOverlapping)
        {
            throw new InvalidOperationException(
                $"Phòng {room.Name} đã có suất chiếu khác trong khung giờ từ {request.StartTime:HH:mm} đến {endTime:HH:mm} ngày {request.StartTime:dd/MM/yyyy}.");
        }

        var showtime = new Showtime
        {
            MovieId = request.MovieId,
            RoomId = request.RoomId,
            StartTime = request.StartTime,
            EndTime = endTime,
            BasePrice = request.BasePrice
        };

        _context.Showtimes.Add(showtime);
        await _context.SaveChangesAsync();

        return new ShowtimeDto
        {
            Id = showtime.Id,
            MovieId = movie.Id,
            MovieTitle = movie.Title,
            CinemaId = room.CinemaId,
            CinemaName = room.Cinema.Name,
            RoomId = room.Id,
            RoomName = room.Name,
            StartTime = showtime.StartTime,
            EndTime = showtime.EndTime,
            BasePrice = showtime.BasePrice
        };

    }
    
        public async Task<List<ShowtimeSeatDto>> GetSeatByShowtimeAsync(int showtimeId)
        {
        //kiểm tra suất chiếu và lấy thông tin gốc
            var showtime = await _context.Showtimes
                           .AsNoTracking()
                           .FirstOrDefaultAsync(s=> s.Id == showtimeId);
            if (showtime == null)
        {
            throw new KeyNotFoundException($"Không tìm thấy suất chiếu có Id = {showtimeId}");
        }
        // Truy vấn 1: Lấy danh sách SeatId đã được đặt (và chưa bị hủy) của suất chiếu này
        //Lọc ra ds ID các ghế đã có chủ
        var bookedSeatIds = await _context.BookingDetails
            .AsNoTracking()
            .Where(bd => bd.ShowtimeId == showtimeId && bd.Booking.Status != BookingStatus.Cancelled)
            .Select(bd => bd.SeatId)
            .ToListAsync();
        // Chuyển sang HashSet để kiểm tra Contains() với độ phức tạp O(1) trên RAM
        //Đưa ds các ghế đã đặt vào HashSet để tra cứu siêu tốc
        var bookedSeatSet = bookedSeatIds.ToHashSet();
        // Truy vấn 2: Lấy toàn bộ ghế của phòng chiếu và ghép trạng thái IsBooked + Giá vé
        var seats = await _context.Seats
            .AsNoTracking()
            .Where(s => s.RoomId == showtime.RoomId && s.IsActive)
            .OrderBy(s => s.RowLabel)
            .ThenBy(s => s.ColumnNumber)
            .Select(s => new ShowtimeSeatDto
            {
                SeatId = s.Id,
                SeatCode = s.SeatCode,
                RowLabel = s.RowLabel,
                ColumnNumber = s.ColumnNumber,
                SeatType = s.SeatType.ToString(),
                Price = s.SeatType == SeatType.VIP ? showtime.BasePrice + 20000m : showtime.BasePrice,
                IsBooked = bookedSeatSet.Contains(s.Id)
            })
            .ToListAsync();

        return seats;
    }



}

