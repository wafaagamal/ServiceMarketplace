using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orders.API.Application.Commands;
using Orders.API.Application.Queries;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Orders.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrdersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderDto>>> GetOrders([FromQuery] OrderFilterDto filter)
    {
        var query = new GetOrdersQuery(
            filter.Status,
            filter.ServiceCategory,
            filter.FromDate,
            filter.ToDate,
            filter.Page,
            filter.PageSize
        );

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrder(string id)
    {
        var result = await _mediator.Send(new GetOrderQuery(id));

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "Order.NotFound" => NotFound(new { error = result.Error.Code, message = result.Error.Message }),
                _ => BadRequest(new { error = result.Error.Code, message = result.Error.Message })
            };
        }

        return Ok(result.Value);
    }

    [Authorize]
    [HttpGet("my-orders")]
    public async Task<ActionResult<PagedResult<OrderDto>>> GetMyOrders([FromQuery] OrderFilterDto filter)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var query = new GetMyOrdersQuery(
            userId,
            filter.Status,
            filter.Page,
            filter.PageSize
        );

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var command = new CreateOrderCommand(
            userId,
            request.ProviderId,
            request.ServiceCategory,
            request.Title,
            request.Description,
            request.Price,
            request.Latitude,
            request.Longitude,
            request.Address,
            request.ScheduledAt
        );

        var result = await _mediator.Send(command);

        if (result.IsFailure)
        {
            if (result.Error is ValidationError validationError)
            {
                return BadRequest(new
                {
                    error = "Validation.Failed",
                    message = "One or more validation errors occurred",
                    errors = validationError.Errors
                });
            }
            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return CreatedAtAction(nameof(GetOrder), new { id = result.Value!.Id }, result.Value);
    }

    [Authorize]
    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateOrderStatus(string id, [FromBody] UpdateOrderStatusDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var command = new UpdateOrderStatusCommand(id, userId, request.NewStatus);
        var result = await _mediator.Send(command);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "Order.NotFound" => NotFound(new { error = result.Error.Code, message = result.Error.Message }),
                "Order.InvalidTransition" => BadRequest(new { error = result.Error.Code, message = result.Error.Message }),
                _ => BadRequest(new { error = result.Error.Code, message = result.Error.Message })
            };
        }

        return Ok(result.Value);
    }

    [Authorize]
    [HttpPost("{id}/accept")]
    public async Task<IActionResult> AcceptOrder(string id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var command = new AcceptOrderCommand(id, userId);
        var result = await _mediator.Send(command);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "Order.NotFound" => NotFound(new { error = result.Error.Code, message = result.Error.Message }),
                "Order.InvalidStatus" => BadRequest(new { error = result.Error.Code, message = result.Error.Message }),
                _ => BadRequest(new { error = result.Error.Code, message = result.Error.Message })
            };
        }

        return Ok(result.Value);
    }

    [HttpGet("{id}/history")]
    public async Task<ActionResult<List<OrderStatusHistoryDto>>> GetOrderHistory(string id)
    {
        var result = await _mediator.Send(new GetOrderHistoryQuery(id));
        return Ok(result);
    }
}
