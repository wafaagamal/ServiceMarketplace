using Identity.API.Models;
using Identity.API.Services;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;

namespace Identity.API.Application.Commands.Handlers;

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, Result<TokenDto>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<LoginCommandHandler> _logger;

    public LoginCommandHandler(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ITokenService tokenService,
        IOptions<JwtSettings> jwtSettings,
        ILogger<LoginCommandHandler> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<Result<TokenDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        
        if (user == null)
        {
            _logger.LogWarning("Login attempt with non-existent email: {Email}", request.Email);
            return Result.Failure<TokenDto>(Error.Unauthorized("Invalid email or password"));
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Login attempt for deactivated account: {UserId}", user.Id);
            return Result.Failure<TokenDto>(Error.Unauthorized("Account is deactivated"));
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            _logger.LogWarning("Account locked out: {UserId}", user.Id);
            return Result.Failure<TokenDto>(Error.Unauthorized("Account is temporarily locked. Please try again later."));
        }

        if (!result.Succeeded)
        {
            _logger.LogWarning("Failed login attempt for user: {UserId}", user.Id);
            return Result.Failure<TokenDto>(Error.Unauthorized("Invalid email or password"));
        }

        var tokens = _tokenService.GenerateTokens(user);

        // Update refresh token in database
        user.RefreshToken = tokens.RefreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        await _userManager.UpdateAsync(user);

        _logger.LogInformation("User {UserId} logged in successfully", user.Id);

        return Result.Success(tokens);
    }
}
