using MediatR;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;
using Users.API.Data;

namespace Users.API.Application.Queries.Handlers;

public class GetNearbyProvidersQueryHandler : IRequestHandler<GetNearbyProvidersQuery, List<UserDto>>
{
    private readonly UsersDbContext _context;

    public GetNearbyProvidersQueryHandler(UsersDbContext context)
    {
        _context = context;
    }

    public async Task<List<UserDto>> Handle(GetNearbyProvidersQuery request, CancellationToken cancellationToken)
    {
        var providers = await _context.Users
            .Where(u => u.UserType == UserType.Provider 
                        && u.IsActive 
                        && u.Latitude.HasValue 
                        && u.Longitude.HasValue)
            .ToListAsync(cancellationToken);

        var nearbyProviders = providers
            .Where(p => CalculateDistance(request.Latitude, request.Longitude, p.Latitude!.Value, p.Longitude!.Value) <= request.RadiusKm)
            .Where(p => string.IsNullOrEmpty(request.ServiceCategory) || 
                        (p.ServiceCategories?.Contains(request.ServiceCategory) ?? false))
            .Select(u => new UserDto(
                u.Id,
                u.Email,
                u.FirstName,
                u.LastName,
                u.PhoneNumber,
                u.UserType,
                u.Rating,
                u.TotalReviews,
                u.IsActive,
                u.Latitude,
                u.Longitude,
                u.ServiceCategories
            ))
            .ToList();

        return nearbyProviders;
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Earth's radius in km
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRad(double deg) => deg * Math.PI / 180;
}
