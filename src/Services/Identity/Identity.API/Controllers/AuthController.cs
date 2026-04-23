using System.Security.Claims;
using Identity.API.Application.Commands;
using Identity.API.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Identity.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IMediator mediator, ILogger<AuthController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(TokenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterDto request, CancellationToken cancellationToken)
    {
        var command = new RegisterCommand(
            Email: request.Email,
            Password: request.Password,
            ConfirmPassword: request.ConfirmPassword,
            FirstName: request.FirstName,
            LastName: request.LastName,
            PhoneNumber: request.PhoneNumber,
            UserType: request.UserType
        );

        var result = await _mediator.Send(command, cancellationToken);

        return result.IsSuccess 
            ? Ok(result.Value) 
            : HandleFailure(result);
    }

    /// <summary>
    /// Login user
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(TokenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginDto request, CancellationToken cancellationToken)
    {
        var command = new LoginCommand(request.Email, request.Password);

        var result = await _mediator.Send(command, cancellationToken);

        return result.IsSuccess 
            ? Ok(result.Value) 
            : HandleFailure(result);
    }

    /// <summary>
    /// Refresh authentication tokens
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(TokenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenDto request, CancellationToken cancellationToken)
    {
        var command = new RefreshTokenCommand(request.RefreshToken);

        var result = await _mediator.Send(command, cancellationToken);

        return result.IsSuccess 
            ? Ok(result.Value) 
            : HandleFailure(result);
    }

    /// <summary>
    /// Get current authenticated user
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "User ID not found in token"
            });
        }

        var query = new GetCurrentUserQuery(userId);
        var result = await _mediator.Send(query, cancellationToken);

        return result.IsSuccess 
            ? Ok(result.Value) 
            : HandleFailure(result);
    }

    /// <summary>
    /// Logout user (client should discard tokens)
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        // JWT tokens are stateless, so we just return success
        // Client is responsible for discarding the token
        _logger.LogInformation("User {UserId} logged out", User.FindFirstValue(ClaimTypes.NameIdentifier));
        return NoContent();
    }

    private IActionResult HandleFailure(Result result)
    {
        var error = result.Error;

        return error.Code switch
        {
            _ when error.Code.StartsWith("Validation") => BadRequest(CreateProblemDetails(
                StatusCodes.Status400BadRequest,
                "Validation Error",
                error.Message,
                error is ValidationError validationError ? validationError.Errors : null)),
            
            _ when error.Code.Contains("Unauthorized") => Unauthorized(CreateProblemDetails(
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                error.Message)),
            
            _ when error.Code.Contains("NotFound") => NotFound(CreateProblemDetails(
                StatusCodes.Status404NotFound,
                "Not Found",
                error.Message)),
            
            _ when error.Code.Contains("Conflict") => Conflict(CreateProblemDetails(
                StatusCodes.Status409Conflict,
                "Conflict",
                error.Message)),
            
            _ when error.Code.Contains("Forbidden") => StatusCode(StatusCodes.Status403Forbidden, CreateProblemDetails(
                StatusCodes.Status403Forbidden,
                "Forbidden",
                error.Message)),
            
            _ => BadRequest(CreateProblemDetails(
                StatusCodes.Status400BadRequest,
                "Error",
                error.Message))
        };
    }

    private static ProblemDetails CreateProblemDetails(
        int statusCode,
        string title,
        string detail,
        Error[]? errors = null)
    {
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail
        };

        if (errors != null && errors.Length > 0)
        {
            problemDetails.Extensions["errors"] = errors.Select(e => new { e.Code, e.Message });
        }

        return problemDetails;
    }
}
