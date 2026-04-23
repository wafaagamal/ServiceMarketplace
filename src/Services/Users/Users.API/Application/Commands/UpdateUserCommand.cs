using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Users.API.Application.Commands;

public record UpdateUserCommand(
    string UserId,
    string? FirstName,
    string? LastName,
    string? PhoneNumber,
    double? Latitude,
    double? Longitude,
    List<string>? ServiceCategories,
    bool? IsActive
) : IRequest<Result<UserDto>>;
