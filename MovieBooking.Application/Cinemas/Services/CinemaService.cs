
using Microsoft.EntityFrameworkCore;
using MovieBooking.Application.Cinemas.DTOs;
using MovieBooking.Application.Cinemas.Interfaces;
using MovieBooking.Application.Common.Interfaces;
using MovieBooking.Domain.Entities;
using MovieBooking.Domain.Enums;

namespace MovieBooking.Application.Cinemas.Services
{
    public class CinemaService : ICinemaService
    {
        private readonly IApplicationDbContext _context;   
        public CinemaService(IApplicationDbContext context)//nhận kết nối từ hệ thống DI
        {
            _context = context;//lưu giữ công cụ kết nối để dùng xuyên suốt class
        }

        public async Task<List<CinemaDto>> getAllCinemaAsync()
        {
            return await _context.Cinemas
                .AsNoTracking() //ở hàm GET chỉ đọc dữ liệu
                .Select(c => new CinemaDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Address = c.Address,
                    City = c.City,
                    Hotline = c.Hotline ?? string.Empty
                })
                .ToListAsync();
        }

        public async Task<List<RoomDto>> GetRoomByCinemaIdAsync(int CinemaId)
        {
            return await _context.Rooms
                .AsNoTracking()
                .Where(e => e.CinemaId == CinemaId)
                .Select(r => new RoomDto
                {
                    Id = r.Id,
                    CinemaId = r.CinemaId,
                    CinemaName = r.Cinema.Name,
                    Name = r.Name,
                    TotalRows = r.TotalRows,
                    TotalColumns = r.TotalColumns,
                    TotalSeats = r.TotalRows * r.TotalColumns
                }).ToListAsync();
        }
        public async Task<CinemaDto> CreateCinemaAsync(CreateCinemaDto request)
        {
            var cinema = new Cinema
            {
                Name = request.Name,
                Address = request.Address,
                City = request.City,
                Hotline = request.Hotline
            };
            _context.Cinemas.Add(cinema);
            await _context.SaveChangesAsync();

            return new CinemaDto
            {
                Id = cinema.Id,
                Name = cinema.Name,
                Address = cinema.Address,
                City = cinema.City,
                Hotline = cinema.Hotline ?? string.Empty
            };
        }
     

        public async Task<RoomDto> CreateRoomAsync(CreateRoomDto request)
        {
            var cinema = await _context.Cinemas.FindAsync(request.CinemaId);
            if(cinema == null)
            {
                throw new KeyNotFoundException($"Không tìm thấy cụm rạp có Id = {request.CinemaId}");
            }
            if(request.TotalRows < 1 || request.TotalRows > 26 || request.TotalColumns < 1 || request.TotalColumns > 30)
            {
                throw new ArgumentException("Số hàng phải từ 1-26 và số cột phải từ 1-30");
            }

            var room = new Room
            {
                CinemaId = cinema.Id,
                Name = request.Name,
                TotalRows = request.TotalRows,
                TotalColumns = request.TotalColumns
            };
            //lưu phòng chiếu trước để lấy room.Id
            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            var seats = new List<Seat>();
            int vipStartRowIndex = request.TotalRows >= 4 ? request.TotalRows-2 : request.TotalRows;
            
            for(int r = 0; r < request.TotalRows; r++)
            {
                string rowLabel = ((char)('A' + r)).ToString();
                SeatType seatType = r >= vipStartRowIndex ? SeatType.VIP : SeatType.Standard;
                for (int c = 1; c <= request.TotalColumns; c++)
                {
                    seats.Add(new Seat
                    {
                        RoomId = room.Id,
                        RowLabel = rowLabel,
                        ColumnNumber = c,
                        SeatCode = $"{rowLabel}{c}",
                        SeatType = seatType,
                        IsActive = true


                    });
                }
            }
            _context.Seats.AddRange(seats);//lưu hàng loạt
            await _context.SaveChangesAsync();

            return new RoomDto
            {
                Id = room.Id,
                CinemaId = room.CinemaId,
                CinemaName = room.Cinema.Name,
                Name = room.Name,
                TotalRows = room.TotalRows,
                TotalColumns = room.TotalColumns,
                TotalSeats = seats.Count
            };

            
        }

    }
}
