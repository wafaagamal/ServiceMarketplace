using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Shared.Contracts.Enums;
using Users.API.Application.Commands;
using Users.API.Application.Queries;

namespace Users.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;

    public UsersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<UserDto>>> GetUsers(
        [FromQuery] UserType? userType,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var query = new GetUsersQuery(userType, isActive, page, pageSize);
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetUser(string id)
    {
        var result = await _mediator.Send(new GetUserQuery(id));

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "User.NotFound" => NotFound(new { error = result.Error.Code, message = result.Error.Message }),
                _ => BadRequest(new { error = result.Error.Code, message = result.Error.Message })
            };
        }

        return Ok(result.Value);
    }

    [HttpGet("providers/nearby")]
    public async Task<ActionResult<List<UserDto>>> GetNearbyProviders(
        [FromQuery] double latitude,
        [FromQuery] double longitude,
        [FromQuery] double radiusKm = 10,
        [FromQuery] string? serviceCategory = null)
    {
        var query = new GetNearbyProvidersQuery(latitude, longitude, radiusKm, serviceCategory);
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserDto request)
    {
        var command = new UpdateUserCommand(
            id,
            request.FirstName,
            request.LastName,
            request.PhoneNumber,
            request.Latitude,
            request.Longitude,
            request.ServiceCategories,
            request.IsActive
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
            return result.Error.Code switch
            {
                "User.NotFound" => NotFound(new { error = result.Error.Code, message = result.Error.Message }),
                _ => BadRequest(new { error = result.Error.Code, message = result.Error.Message })
            };
        }

        return Ok(result.Value);
    }

    [Authorize]
    [HttpPut("{id}/location")]
    public async Task<IActionResult> UpdateLocation(string id, [FromBody] UserLocationDto request)
    {
        var command = new UpdateUserLocationCommand(id, request.Latitude, request.Longitude);
        var result = await _mediator.Send(command);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "User.NotFound" => NotFound(new { error = result.Error.Code, message = result.Error.Message }),
                _ => BadRequest(new { error = result.Error.Code, message = result.Error.Message })
            };
        }

        return Ok(new { message = "Location updated successfully" });
    }

    [Authorize]
    [HttpPost("{id}/reviews")]
    public async Task<IActionResult> AddReview(string id, [FromBody] AddReviewDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var command = new AddReviewCommand(
            id,
            userId,
            request.OrderId,
            request.Rating,
            request.Comment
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
            return result.Error.Code switch
            {
                "User.NotFound" => NotFound(new { error = result.Error.Code, message = result.Error.Message }),
                _ => BadRequest(new { error = result.Error.Code, message = result.Error.Message })
            };
        }

        return Ok(result.Value);
    }
}

public record AddReviewDto(string OrderId, int Rating, string? Comment);
