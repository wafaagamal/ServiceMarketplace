using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Shared.Infrastructure.Exceptions;

/// <summary>
/// Global exception handling middleware for ASP.NET Core
/// </summary>
public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IHostEnvironment _environment;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        var (statusCode, response) = CreateErrorResponse(exception, traceId, context.Request.Path);

        // Log the exception
        LogException(exception, statusCode, traceId, context.Request.Path);

        // Set response
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }

    private (int StatusCode, ErrorResponse Response) CreateErrorResponse(Exception exception, string traceId, string path)
    {
        var isDev = _environment.IsDevelopment();

        return exception switch
        {
            // Custom API exceptions
            ApiException apiEx => (
                (int)apiEx.StatusCode,
                new ErrorResponse
                {
                    StatusCode = (int)apiEx.StatusCode,
                    Error = GetErrorName((int)apiEx.StatusCode),
                    Message = apiEx.Message,
                    ErrorCode = apiEx.ErrorCode,
                    Details = isDev ? apiEx.Details : null,
                    TraceId = traceId,
                    Path = path,
                    Errors = apiEx is Exceptions.ValidationException validationEx ? validationEx.Errors : null
                }
            ),

            // FluentValidation exceptions
            FluentValidation.ValidationException fluentEx => (
                (int)HttpStatusCode.UnprocessableEntity,
                new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.UnprocessableEntity,
                    Error = "Validation Error",
                    Message = "One or more validation errors occurred.",
                    ErrorCode = "VALIDATION_ERROR",
                    Errors = fluentEx.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()),
                    TraceId = traceId,
                    Path = path
                }
            ),

            // Argument exceptions
            ArgumentException argEx => (
                (int)HttpStatusCode.BadRequest,
                new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.BadRequest,
                    Error = "Bad Request",
                    Message = argEx.Message,
                    ErrorCode = "INVALID_ARGUMENT",
                    TraceId = traceId,
                    Path = path
                }
            ),

            // Invalid operation
            InvalidOperationException invalidEx => (
                (int)HttpStatusCode.BadRequest,
                new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.BadRequest,
                    Error = "Bad Request",
                    Message = invalidEx.Message,
                    ErrorCode = "INVALID_OPERATION",
                    TraceId = traceId,
                    Path = path
                }
            ),

            // Unauthorized access
            UnauthorizedAccessException => (
                (int)HttpStatusCode.Unauthorized,
                new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.Unauthorized,
                    Error = "Unauthorized",
                    Message = "Authentication is required to access this resource.",
                    ErrorCode = "UNAUTHORIZED",
                    TraceId = traceId,
                    Path = path
                }
            ),

            // Task cancelled (request aborted)
            OperationCanceledException when exception is TaskCanceledException => (
                499, // Client Closed Request
                new ErrorResponse
                {
                    StatusCode = 499,
                    Error = "Client Closed Request",
                    Message = "The request was cancelled by the client.",
                    ErrorCode = "REQUEST_CANCELLED",
                    TraceId = traceId,
                    Path = path
                }
            ),

            // Timeout
            TimeoutException => (
                (int)HttpStatusCode.GatewayTimeout,
                new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.GatewayTimeout,
                    Error = "Gateway Timeout",
                    Message = "The operation timed out.",
                    ErrorCode = "TIMEOUT",
                    TraceId = traceId,
                    Path = path
                }
            ),

            // HTTP request exception (external service failure)
            HttpRequestException httpEx => (
                (int)HttpStatusCode.BadGateway,
                new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.BadGateway,
                    Error = "Bad Gateway",
                    Message = isDev ? httpEx.Message : "Failed to communicate with an external service.",
                    ErrorCode = "EXTERNAL_SERVICE_ERROR",
                    TraceId = traceId,
                    Path = path
                }
            ),

            // Default - Internal Server Error
            _ => (
                (int)HttpStatusCode.InternalServerError,
                new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Error = "Internal Server Error",
                    Message = isDev ? exception.Message : "An unexpected error occurred. Please try again later.",
                    ErrorCode = "INTERNAL_ERROR",
                    Details = isDev ? new { 
                        ExceptionType = exception.GetType().Name,
                        StackTrace = exception.StackTrace?.Split('\n').Take(5).ToArray()
                    } : null,
                    TraceId = traceId,
                    Path = path
                }
            )
        };
    }

    private void LogException(Exception exception, int statusCode, string traceId, string path)
    {
        var logLevel = statusCode switch
        {
            >= 500 => LogLevel.Error,
            >= 400 => LogLevel.Warning,
            _ => LogLevel.Information
        };

        _logger.Log(
            logLevel,
            exception,
            "Exception caught by global handler. TraceId: {TraceId}, Path: {Path}, StatusCode: {StatusCode}, Message: {Message}",
            traceId,
            path,
            statusCode,
            exception.Message
        );
    }

    private static string GetErrorName(int statusCode) => statusCode switch
    {
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        409 => "Conflict",
        422 => "Validation Error",
        500 => "Internal Server Error",
        502 => "Bad Gateway",
        503 => "Service Unavailable",
        504 => "Gateway Timeout",
        _ => "Error"
    };
}
