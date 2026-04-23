using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.Events;
using Shared.Infrastructure.MessageBroker;
using Users.API.Data;

namespace Users.API.Application.Commands.Handlers;

public class UpdateUserLocationCommandHandler : IRequestHandler<UpdateUserLocationCommand, Result<bool>>
{
    private readonly UsersDbContext _context;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<UpdateUserLocationCommandHandler> _logger;

    public UpdateUserLocationCommandHandler(
        UsersDbContext context,
        IMessagePublisher messagePublisher,
        ILogger<UpdateUserLocationCommandHandler> logger)
    {
        _context = context;
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public async Task<Result<bool>> Handle(UpdateUserLocationCommand request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
        
        if (user == null)
        {
            return Result<bool>.Failure(Error.NotFound("User.NotFound", $"User with ID '{request.UserId}' was not found"));
        }

        user.Latitude = request.Latitude;
        user.Longitude = request.Longitude;
        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        // Publish location update event
        var locationEvent = new UserLocationUpdatedEvent(user.Id, request.Latitude, request.Longitude);
        await _messagePublisher.PublishAsync(
            locationEvent,
            RabbitMQExchanges.Users,
            RabbitMQRoutingKeys.UserLocationUpdated);

        _logger.LogInformation("User {UserId} location updated to ({Latitude}, {Longitude})", 
            user.Id, request.Latitude, request.Longitude);

        return Result<bool>.Success(true);
    }
}
