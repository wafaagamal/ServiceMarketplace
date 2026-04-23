using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Orders.API.Application.Queries;

public record GetOrderQuery(string OrderId) : IRequest<Result<OrderDto>>;
