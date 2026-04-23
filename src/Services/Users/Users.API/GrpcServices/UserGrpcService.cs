using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts.Protos;
using Users.API.Data;
using Users.API.Models;

namespace Users.API.GrpcServices;

public class UserGrpcService : UserService.UserServiceBase
{
    private readonly UsersDbContext _context;
    private readonly ILogger<UserGrpcService> _logger;

    public UserGrpcService(UsersDbContext context, ILogger<UserGrpcService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public override async Task<UserResponse> GetUser(GetUserRequest request, ServerCallContext context)
    {
        var user = await _context.Users.FindAsync(request.UserId);
        
        if (user == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"User {request.UserId} not found"));
        }

        return MapToResponse(user);
    }

    public override async Task<UsersResponse> GetUsersByIds(GetUsersByIdsRequest request, ServerCallContext context)
    {
        var users = await _context.Users
            .Where(u => request.UserIds.Contains(u.Id))
            .ToListAsync();

        var response = new UsersResponse();
        response.Users.AddRange(users.Select(MapToResponse));
        
        return response;
    }

    public override async Task<UsersResponse> GetProvidersByLocation(
        GetProvidersByLocationRequest request, 
        ServerCallContext context)
    {
        // Simple distance calculation (for production, use spatial queries)
        var providers = await _context.Users
            .Where(u => u.UserType == Shared.Contracts.Enums.UserType.Provider 
                        && u.IsActive 
                        && u.Latitude.HasValue 
                        && u.Longitude.HasValue)
            .ToListAsync();

        var nearbyProviders = providers
            .Where(p => CalculateDistance(
                request.Latitude, request.Longitude, 
                p.Latitude!.Value, p.Longitude!.Value) <= request.RadiusKm)
            .Where(p => string.IsNullOrEmpty(request.ServiceCategory) || 
                        (p.ServiceCategories?.Contains(request.ServiceCategory) ?? false))
            .ToList();

        var response = new UsersResponse();
        response.Users.AddRange(nearbyProviders.Select(MapToResponse));
        
        return response;
    }

    public override async Task<UserResponse> UpdateUserRating(
        UpdateUserRatingRequest request, 
        ServerCallContext context)
    {
        var user = await _context.Users.FindAsync(request.UserId);
        
        if (user == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"User {request.UserId} not found"));
        }

        // Recalculate rating
        var currentTotal = user.Rating * user.TotalReviews;
        user.TotalReviews++;
        user.Rating = (currentTotal + request.NewRating) / user.TotalReviews;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated rating for user {UserId} to {Rating}", user.Id, user.Rating);

        return MapToResponse(user);
    }

    private static UserResponse MapToResponse(User user)
    {
        var response = new UserResponse
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            UserType = user.UserType == Shared.Contracts.Enums.UserType.Client 
                ? Shared.Contracts.Protos.UserType.Client 
                : Shared.Contracts.Protos.UserType.Provider,
            Rating = user.Rating,
            TotalReviews = user.TotalReviews,
            IsActive = user.IsActive,
            Latitude = user.Latitude ?? 0,
            Longitude = user.Longitude ?? 0
        };

        if (user.ServiceCategories != null)
        {
            response.ServiceCategories.AddRange(user.ServiceCategories);
        }

        return response;
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Earth's radius in km
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double deg) => deg * (Math.PI / 180);
}
