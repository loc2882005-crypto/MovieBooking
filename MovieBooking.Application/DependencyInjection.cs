using Microsoft.Extensions.DependencyInjection;
using MovieBooking.Application.Auth.Interfaces;
using MovieBooking.Application.Auth.Services;
using MovieBooking.Application.Bookings.Interfaces;
using MovieBooking.Application.Bookings.Services;
using MovieBooking.Application.Cinemas.DTOs;
using MovieBooking.Application.Cinemas.Interfaces;
using MovieBooking.Application.Cinemas.Services;
using MovieBooking.Application.Movies.Interfaces;
using MovieBooking.Application.Movies.Services;
using MovieBooking.Application.ShowTimes.Interfaces;
using MovieBooking.Application.ShowTimes.Services;

namespace MovieBooking.Application;

//dependency Injection : đăng ký các Services của tầng Application vào DI Container, để những 
//thành phần khác có thể sử dụng mà không cần tạo đối tượng new
public static class DependencyInjection
{
    /*
     AddApplicationServices : phương thức mở rộng để đăng ký Services
     Program.cs: Gọi AddApplicationServices() để đưa các đăng ký vào DI Container
     */
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        //khi có thành phần yêu cầu IMovieService, DI sẽ cung cấp một đối tượng MovieService để xử lý
        services.AddScoped<IMovieService, MovieService>();
        services.AddScoped<ICinemaService, CinemaService>();
        services.AddScoped<IShowtimeService, ShowtimeService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IAuthService, AuthService>();      
        return services;
    }
}