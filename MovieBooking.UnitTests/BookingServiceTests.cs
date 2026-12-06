using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client;
using MovieBooking.Application.Bookings.DTOs;
using MovieBooking.Application.Bookings.Services;
using MovieBooking.Domain.Entities;
using MovieBooking.Domain.Enums;
using MovieBooking.Infrastructure.Persistence;

namespace MovieBooking.UnitTests
{
    public class BookingServiceTests
    {
        //hàm phụ tạo 1 database ảo độc lập cho từng bài test
        //dùng Guild để không bài nào đụng dữ liệu bài nào
        private ApplicationDbContext CreateSeededContext()
        {
            var option = new DbContextOptionsBuilder<ApplicationDbContext>()
                             .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                             .Options;

            var context = new ApplicationDbContext(option);

            context.Movies.Add(new Movie { Id = 1, Title = "Dune 2", DurationMinutes = 120, IsActive = true });
            context.Cinemas.Add(new Cinema { Id = 1, Name = "CGV Bà Triệu", Address = "Hà Nội", City = "Hà Nội" });
            context.Rooms.Add(new Room { Id = 1, CinemaId = 1, Name = "Phòng 01", TotalRows = 5, TotalColumns = 6 });

            //tạo 1 ghế thường(id=1) và ghế VIP(id=2)
            context.Seats.AddRange(
                new Seat { Id = 1, RoomId = 1, RowLabel = "A", ColumnNumber = 1, SeatCode = "A1", SeatType = SeatType.Standard, IsActive = true },
                new Seat { Id = 2, RoomId = 1, RowLabel = "E", ColumnNumber = 1, SeatCode = "E1", SeatType = SeatType.VIP, IsActive = true }
                );

            //tạo 1 suất chiếu ở tương lai với giá gốc 90.000đ
            context.Showtimes.Add(new Showtime
            {
                Id = 1,
                MovieId = 1,
                RoomId = 1,
                StartTime = DateTime.Now.AddDays(1),
                EndTime = DateTime.Now.AddDays(1).AddMinutes(165),
                BasePrice = 90000m
            });
            context.SaveChanges();
            return context;
        }

        [Fact]//thẻ thư viện của XUnit
        //quy tắc đặt tên : hàm _ tình-huống _ Kết-quả-kì-vọng
        public async Task CreateBookingAsync_ValidStandardAndVipSeats_CalculatesCorrectServerTotalAmount()
        {
            // 1. ARRANGE (Chuẩn bị)
            using var context = CreateSeededContext();
            var service = new BookingService(context);

            var request = new CreateBookingDto
            {
                UserId = "user-loc-01",
                ShowtimeId = 1,
                SeatIds = new List<int> { 1, 2 } // Chọn ghế A1 (90k) + ghế VIP E1 (90k + 20k = 110k)
            };

            // 2. ACT (Thực thi hàm cần test)
            var result = await service.CreateBookingAsync(request);

            // 3. ASSERT (Kiểm chứng kết quả)
            Assert.Equal(200000m, result.TotalAmount);      // 90,000 + 110,000 phải ra đúng 200,000
            Assert.Equal("Confirmed", result.Status);       // Trạng thái phải là Confirmed
            Assert.StartsWith("BK-", result.BookingCode);   // Phải tự sinh mã vé bắt đầu bằng BK-
            Assert.Equal(2, result.Seats.Count);            // Phải có đủ 2 ghế trong hóa đơn

        }

        //test chặn trùng ghế
        [Fact]
        public async Task CreateBookingAsync_SeatAlreadyBooked_ThrowsInvalidOperationException()
        {
            // 1. ARRANGE: Khách 1 đặt trước ghế A1 (Id = 1)
            using var context = CreateSeededContext();
            var service = new BookingService(context);

            await service.CreateBookingAsync(new CreateBookingDto
            {
                UserId = "user-01",
                ShowtimeId = 1,
                SeatIds = new List<int> { 1 }
            });

            // Khách 2 cố tình đặt trùng ghế A1 (Id = 1) trong cùng suất chiếu
            var duplicateRequest = new CreateBookingDto
            {
                UserId = "user-02",
                ShowtimeId = 1,
                SeatIds = new List<int> { 1 }
            };

            // 2. ACT & 3. ASSERT: Kỳ vọng hàm PHẢI ném ra InvalidOperationException
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateBookingAsync(duplicateRequest));

            Assert.Contains("A1", exception.Message); // Câu báo lỗi phải nêu rõ tên ghế A1
        }

        //test biên dữ liệu rỗng bằng [Theory] và [InlineData]
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public async Task CreateBookingAsync_InvalidUserId_ThrowsArgumentException(string? invalidUserId)
        {
            // 1. ARRANGE
            using var context = CreateSeededContext();
            var service = new BookingService(context);

            var request = new CreateBookingDto
            {
                UserId = invalidUserId!,
                ShowtimeId = 1,
                SeatIds = new List<int> { 1 }
            };

            // 2. ACT & 3. ASSERT: Cả 3 trường hợp đều phải ném ArgumentException
            await Assert.ThrowsAsync<ArgumentException>(
                () => service.CreateBookingAsync(request));
        }
       
        //test luồng liên hoàn : Hủy vé xong -> Khách khác đặt được ghế đó
        [Fact]
        public async Task CancelBookingAsync_ValidBooking_UnlocksSeatForNextUser()
        {
            // 1. ARRANGE: Khách 1 đặt ghế A1
            using var context = CreateSeededContext();
            var service = new BookingService(context);

            var firstBooking = await service.CreateBookingAsync(new CreateBookingDto
            {
                UserId = "user-01",
                ShowtimeId = 1,
                SeatIds = new List<int> { 1 }
            });

            // 2. ACT: Khách 1 hủy vé -> Khách 2 vào đặt lại đúng ghế A1 (Id = 1)
            await service.CancelBookingAsync(firstBooking.Id);

            var rebookedResult = await service.CreateBookingAsync(new CreateBookingDto
            {
                UserId = "user-02",
                ShowtimeId = 1,
                SeatIds = new List<int> { 1 }
            });

            // 3. ASSERT: Khách 2 đặt thành công & lịch sử Khách 1 ghi nhận trạng thái Cancelled
            Assert.Equal("Confirmed", rebookedResult.Status);

            var user1History = await service.GetBookingByUserIdAsync("user-01");
            Assert.Single(user1History);
            Assert.Equal("Cancelled", user1History[0].Status);
        }
    }


}
