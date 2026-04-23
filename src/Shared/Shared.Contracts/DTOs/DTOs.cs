using Shared.Contracts.Enums;

namespace Shared.Contracts.DTOs;

// User DTOs
public record UserDto(
    string Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    UserType UserType,
    double Rating,
    int TotalReviews,
    bool IsActive,
    double? Latitude,
    double? Longitude,
    List<string>? ServiceCategories
);

public record CreateUserDto(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    UserType UserType,
    double? Latitude,
    double? Longitude,
    List<string>? ServiceCategories
);

public record UpdateUserDto(
    string? FirstName,
    string? LastName,
    string? PhoneNumber,
    double? Latitude,
    double? Longitude,
    List<string>? ServiceCategories,
    bool? IsActive
);

public record UserLocationDto(
    string UserId,
    double Latitude,
    double Longitude
);

// Order DTOs
public record OrderDto(
    string Id,
    string ClientId,
    string? ProviderId,
    string ServiceCategory,
    string Title,
    string Description,
    decimal Price,
    OrderStatus Status,
    double Latitude,
    double Longitude,
    string Address,
    DateTime CreatedAt,
    DateTime? ScheduledAt,
    DateTime? AcceptedAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    DateTime? CancelledAt,
    string? CancellationReason
);

public record CreateOrderDto(
    string ServiceCategory,
    string Title,
    string? Description,
    decimal Price,
    double Latitude,
    double Longitude,
    string Address,
    DateTime? ScheduledAt,
    string? ProviderId
);

public record UpdateOrderStatusDto(
    OrderStatus NewStatus
);

public record OrderFilterDto(
    OrderStatus? Status,
    string? ServiceCategory,
    DateTime? FromDate,
    DateTime? ToDate,
    int Page = 1,
    int PageSize = 10
);

// Auth DTOs
public record LoginDto(
    string Email,
    string Password
);

public record RegisterDto(
    string Email,
    string Password,
    string ConfirmPassword,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    UserType UserType
);

public record TokenDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User
);

public record RefreshTokenDto(
    string RefreshToken
);

// Pagination
public record PagedResult<T>(
    List<T> Items,
    int TotalCount,
    int Page,
    int PageSize
)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

// Rating DTOs
public record CreateRatingDto(
    string OrderId,
    int Score,
    string? Comment
);

public record RatingDto(
    string Id,
    string OrderId,
    string FromUserId,
    string ToUserId,
    int Score,
    string? Comment,
    DateTime CreatedAt
);
