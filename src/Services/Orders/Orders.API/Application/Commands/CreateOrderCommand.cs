using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Orders.API.Application.Commands;

public record CreateOrderCommand(
    string UserId,
    string? ProviderId,
    string ServiceCategory,
    string Title,
    string? Description,
    decimal Price,
    double Latitude,
    double Longitude,
    string Address,
    DateTime? ScheduledAt
) : IRequest<Result<OrderDto>>;
