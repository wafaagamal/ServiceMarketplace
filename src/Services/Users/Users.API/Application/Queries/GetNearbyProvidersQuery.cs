using MediatR;
using Shared.Contracts.DTOs;

namespace Users.API.Application.Queries;

public record GetNearbyProvidersQuery(
    double Latitude,
    double Longitude,
    double RadiusKm = 10,
    string? ServiceCategory = null
) : IRequest<List<UserDto>>;
