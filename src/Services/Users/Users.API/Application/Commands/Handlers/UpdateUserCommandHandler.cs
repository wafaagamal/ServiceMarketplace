using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Shared.Contracts.Events;
using Shared.Infrastructure.MessageBroker;
using Users.API.Data;
using Users.API.Models;

namespace Users.API.Application.Commands.Handlers;

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, Result<UserDto>>
{
    private readonly UsersDbContext _context;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<UpdateUserCommandHandler> _logger;

    public UpdateUserCommandHandler(
        UsersDbContext context,
        IMessagePublisher messagePublisher,
        ILogger<UpdateUserCommandHandler> logger)
    {
        _context = context;
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public async Task<Result<UserDto>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
        
        if (user == null)
        {
            return Result<UserDto>.Failure(Error.NotFound("User.NotFound", $"User with ID '{request.UserId}' was not found"));
        }

        if (request.FirstName != null) user.FirstName = request.FirstName;
        if (request.LastName != null) user.LastName = request.LastName;
        if (request.PhoneNumber != null) user.PhoneNumber = request.PhoneNumber;
        if (request.Latitude.HasValue) user.Latitude = request.Latitude;
        if (request.Longitude.HasValue) user.Longitude = request.Longitude;
        if (request.ServiceCategories != null) user.ServiceCategories = request.ServiceCategories;
        if (request.IsActive.HasValue) user.IsActive = request.IsActive.Value;
        
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        // Publish user updated event
        var userUpdatedEvent = new UserUpdatedEvent(
            user.Id,
            user.FirstName,
            user.LastName,
            user.IsActive
        );

        await _messagePublisher.PublishAsync(
            userUpdatedEvent,
            RabbitMQExchanges.Users,
            RabbitMQRoutingKeys.UserUpdated);

        _logger.LogInformation("User {UserId} updated", user.Id);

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
