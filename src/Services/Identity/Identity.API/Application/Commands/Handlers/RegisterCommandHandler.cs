using Identity.API.Models;
using Identity.API.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Shared.Contracts.Events;
using Shared.Infrastructure.MessageBroker;

namespace Identity.API.Application.Commands.Handlers;

public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<TokenDto>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly IMessagePublisher _messagePublisher;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<RegisterCommandHandler> _logger;

    public RegisterCommandHandler(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        IMessagePublisher messagePublisher,
        IOptions<JwtSettings> jwtSettings,
        ILogger<RegisterCommandHandler> logger)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _messagePublisher = messagePublisher;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<Result<TokenDto>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        // Check if user already exists
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            _logger.LogWarning("Registration attempted for existing email: {Email}", request.Email);
            return Result.Failure<TokenDto>(Error.Conflict("User with this email already exists"));
        }

        // Create user
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            UserType = request.UserType,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToArray();
            _logger.LogWarning("User creation failed for {Email}: {Errors}", request.Email, string.Join(", ", errors));
            return Result.Failure<TokenDto>(Error.Validation("Password", string.Join(", ", errors)));
        }

        // Generate tokens
        var tokens = _tokenService.GenerateTokens(user);

        // Update refresh token in database
        user.RefreshToken = tokens.RefreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        await _userManager.UpdateAsync(user);

        // Publish user created event
        await PublishUserCreatedEvent(user);

        _logger.LogInformation("User {UserId} registered successfully with email {Email}", user.Id, user.Email);

        return Result.Success(tokens);
    }

    private async Task PublishUserCreatedEvent(ApplicationUser user)
    {
        try
        {
            var userCreatedEvent = new UserCreatedEvent(
                user.Id,
                user.Email!,
                user.FirstName,
                user.LastName,
                user.UserType
            );

            await _messagePublisher.PublishAsync(
                userCreatedEvent,
                RabbitMQExchanges.Users,
                RabbitMQRoutingKeys.UserCreated);
        }
        catch (Exception ex)
        {
            // Log but don't fail registration if event publishing fails
            _logger.LogError(ex, "Failed to publish UserCreatedEvent for user {UserId}", user.Id);
        }
    }
}
