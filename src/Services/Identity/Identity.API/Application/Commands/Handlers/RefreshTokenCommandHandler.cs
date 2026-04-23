using Identity.API.Models;
using Identity.API.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Identity.API.Application.Commands.Handlers;

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<TokenDto>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<RefreshTokenCommandHandler> _logger;

    public RefreshTokenCommandHandler(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        IOptions<JwtSettings> jwtSettings,
        ILogger<RefreshTokenCommandHandler> logger)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<Result<TokenDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(u => u.RefreshToken == request.RefreshToken, cancellationToken);

        if (user == null)
        {
            _logger.LogWarning("Refresh token not found");
            return Result.Failure<TokenDto>(Error.Unauthorized("Invalid refresh token"));
        }

        if (user.RefreshTokenExpiry < DateTime.UtcNow)
        {
            _logger.LogWarning("Expired refresh token for user: {UserId}", user.Id);
            return Result.Failure<TokenDto>(Error.Unauthorized("Refresh token has expired"));
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Token refresh attempt for deactivated account: {UserId}", user.Id);
            return Result.Failure<TokenDto>(Error.Unauthorized("Account is deactivated"));
        }

        var tokens = _tokenService.GenerateTokens(user);

        // Update refresh token in database
        user.RefreshToken = tokens.RefreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        await _userManager.UpdateAsync(user);

        _logger.LogInformation("Tokens refreshed for user: {UserId}", user.Id);

        return Result.Success(tokens);
    }
}
