using Microsoft.AspNetCore.Mvc;
using Shared.Infrastructure.Exceptions;

namespace Shared.Infrastructure.Controllers;

/// <summary>
/// Base API controller with helper methods for exception handling
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Throws a NotFoundException for the specified entity
    /// </summary>
    protected static void ThrowNotFound<T>(object id) =>
        throw NotFoundException.ForEntity<T>(id);

    /// <summary>
    /// Throws a NotFoundException with a custom message
    /// </summary>
    protected static void ThrowNotFound(string message, string? resourceType = null, object? resourceId = null) =>
        throw new NotFoundException(message, resourceType, resourceId);

    /// <summary>
    /// Throws a BadRequestException with a message
    /// </summary>
    protected static void ThrowBadRequest(string message, string? errorCode = null) =>
        throw new BadRequestException(message, errorCode);

    /// <summary>
    /// Throws a ConflictException with a message
    /// </summary>
    protected static void ThrowConflict(string message, string? errorCode = null) =>
        throw new ConflictException(message, errorCode);

    /// <summary>
    /// Throws a ForbiddenException with a message
    /// </summary>
    protected static void ThrowForbidden(string message = "Access denied") =>
        throw new ForbiddenException(message);

    /// <summary>
    /// Throws an UnauthorizedException with a message
    /// </summary>
    protected static void ThrowUnauthorized(string message = "Authentication required") =>
        throw new UnauthorizedException(message);

    /// <summary>
    /// Throws a ValidationException for a single field error
    /// </summary>
    protected static void ThrowValidationError(string field, string error) =>
        throw new Exceptions.ValidationException(field, error);

    /// <summary>
    /// Throws a ValidationException for multiple field errors
    /// </summary>
    protected static void ThrowValidationErrors(IDictionary<string, string[]> errors) =>
        throw new Exceptions.ValidationException(errors);

    /// <summary>
    /// Gets the current user ID from claims
    /// </summary>
    protected string? GetCurrentUserId() =>
        User.FindFirst("sub")?.Value ?? User.FindFirst("userId")?.Value;

    /// <summary>
    /// Gets the current user ID or throws UnauthorizedException
    /// </summary>
    protected string GetRequiredCurrentUserId() =>
        GetCurrentUserId() ?? throw new UnauthorizedException("User ID not found in token");
}
