using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Users.API.Data;
using Users.API.Models;

namespace Users.API.Application.Commands.Handlers;

public class AddReviewCommandHandler : IRequestHandler<AddReviewCommand, Result<UserDto>>
{
    private readonly UsersDbContext _context;
    private readonly ILogger<AddReviewCommandHandler> _logger;

    public AddReviewCommandHandler(
        UsersDbContext context,
        ILogger<AddReviewCommandHandler> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Result<UserDto>> Handle(AddReviewCommand request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
        
        if (user == null)
        {
            return Result<UserDto>.Failure(Error.NotFound("User.NotFound", $"User with ID '{request.UserId}' was not found"));
        }

        var review = new Review
        {
            ToUserId = request.UserId,
            FromUserId = request.ReviewerId,
            OrderId = request.OrderId,
            Score = request.Rating,
            Comment = request.Comment
        };

        _context.Reviews.Add(review);

        // Update user rating
        var totalRating = user.Rating * user.TotalReviews + request.Rating;
        user.TotalReviews++;
        user.Rating = totalRating / user.TotalReviews;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Review added for user {UserId} by {ReviewerId}, rating: {Rating}", 
            request.UserId, request.ReviewerId, request.Rating);

        return Result<UserDto>.Success(MapToDto(user));
    }

    private static UserDto MapToDto(User user) => new(
        user.Id,
        user.Email,
        user.FirstName,
        user.LastName,
        user.PhoneNumber,
        user.UserType,
        user.Rating,
        user.TotalReviews,
        user.IsActive,
        user.Latitude,
        user.Longitude,
        user.ServiceCategories
    );
}
