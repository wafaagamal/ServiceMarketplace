using MediatR;
using Shared.Contracts.Common;

namespace Users.API.Application.Commands;

public record UpdateUserLocationCommand(
    string UserId,
    double Latitude,
    double Longitude
) : IRequest<Result<bool>>;
