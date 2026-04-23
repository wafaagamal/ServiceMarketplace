using System.Text.Json.Serialization;

namespace Shared.Infrastructure.Exceptions;

/// <summary>
/// Standardized API error response format
/// </summary>
public class ErrorResponse
{
    [JsonPropertyName("success")]
    public bool Success => false;

    [JsonPropertyName("error")]
    public string Error { get; set; } = null!;

    [JsonPropertyName("message")]
    public string Message { get; set; } = null!;

    [JsonPropertyName("errorCode")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ErrorCode { get; set; }

    [JsonPropertyName("statusCode")]
    public int StatusCode { get; set; }

    [JsonPropertyName("traceId")]
    public string? TraceId { get; set; }

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("errors")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IDictionary<string, string[]>? Errors { get; set; }

    [JsonPropertyName("details")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Details { get; set; }

    [JsonPropertyName("path")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Path { get; set; }

    public static ErrorResponse Create(int statusCode, string error, string message, string? traceId = null)
    {
        return new ErrorResponse
        {
            StatusCode = statusCode,
            Error = error,
            Message = message,
            TraceId = traceId
        };
    }

    public static ErrorResponse FromException(Exception ex, int statusCode, string? traceId = null, bool includeDetails = false)
    {
        var response = new ErrorResponse
        {
            StatusCode = statusCode,
            Error = GetErrorName(statusCode),
            Message = ex.Message,
            TraceId = traceId
        };

        if (includeDetails && ex.InnerException != null)
        {
            response.Details = new { InnerError = ex.InnerException.Message };
        }

        return response;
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
