using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;

namespace Orders.API.Application.Commands;

public record UpdateOrderStatusCommand(
    string OrderId,
    string UserId,
    OrderStatus NewStatus
) : IRequest<Result<OrderDto>>;
