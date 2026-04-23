using System.Net;

namespace Shared.Infrastructure.Exceptions;

/// <summary>
/// Base exception for API errors with HTTP status code
/// </summary>
public class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string? ErrorCode { get; }
    public object? Details { get; }

    public ApiException(string message, HttpStatusCode statusCode = HttpStatusCode.InternalServerError, string? errorCode = null, object? details = null)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        Details = details;
    }

    public ApiException(string message, Exception innerException, HttpStatusCode statusCode = HttpStatusCode.InternalServerError)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}

/// <summary>
/// 404 Not Found exception
/// </summary>
public class NotFoundException : ApiException
{
    public NotFoundException(string message = "Resource not found", string? resourceType = null, object? resourceId = null)
        : base(message, HttpStatusCode.NotFound, "NOT_FOUND", new { ResourceType = resourceType, ResourceId = resourceId })
    {
    }

    public static NotFoundException ForEntity<T>(object id) =>
        new($"{typeof(T).Name} with ID '{id}' was not found.", typeof(T).Name, id);
}

/// <summary>
/// 400 Bad Request exception
/// </summary>
public class BadRequestException : ApiException
{
    public BadRequestException(string message = "Invalid request", string? errorCode = null, object? details = null)
        : base(message, HttpStatusCode.BadRequest, errorCode ?? "BAD_REQUEST", details)
    {
    }
}

/// <summary>
/// 401 Unauthorized exception
/// </summary>
public class UnauthorizedException : ApiException
{
    public UnauthorizedException(string message = "Authentication required")
        : base(message, HttpStatusCode.Unauthorized, "UNAUTHORIZED")
    {
    }
}

/// <summary>
/// 403 Forbidden exception
/// </summary>
public class ForbiddenException : ApiException
{
    public ForbiddenException(string message = "Access denied")
        : base(message, HttpStatusCode.Forbidden, "FORBIDDEN")
    {
    }
}

/// <summary>
/// 409 Conflict exception
/// </summary>
public class ConflictException : ApiException
{
    public ConflictException(string message = "Resource conflict", string? errorCode = null)
        : base(message, HttpStatusCode.Conflict, errorCode ?? "CONFLICT")
    {
    }
}

/// <summary>
/// 422 Unprocessable Entity - Validation exception
/// </summary>
public class ValidationException : ApiException
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.", HttpStatusCode.UnprocessableEntity, "VALIDATION_ERROR", errors)
    {
        Errors = errors;
    }

    public ValidationException(string field, string error)
        : this(new Dictionary<string, string[]> { { field, new[] { error } } })
    {
    }
}

/// <summary>
/// 503 Service Unavailable exception
/// </summary>
public class ServiceUnavailableException : ApiException
{
    public ServiceUnavailableException(string message = "Service temporarily unavailable", string? serviceName = null)
        : base(message, HttpStatusCode.ServiceUnavailable, "SERVICE_UNAVAILABLE", new { ServiceName = serviceName })
    {
    }
}
