using MovieBooking.Domain.Entities;

namespace MovieBooking.Application.Common.Interfaces
{
    public interface IJwtTokenGenerator
    {
        string GenerateToken(User user);
    }
}
