using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Orders.API.Application.Commands;

public record AcceptOrderCommand(
    string OrderId,
    string ProviderId
) : IRequest<Result<OrderDto>>;
