using MediatR;
using Shared.Contracts.Common;
using Shared.Contracts.DTOs;
using Users.API.Data;
using Users.API.Models;

namespace Users.API.Application.Queries.Handlers;

public class GetUserQueryHandler : IRequestHandler<GetUserQuery, Result<UserDto>>
{
    private readonly UsersDbContext _context;

    public GetUserQueryHandler(UsersDbContext context)
    {
        _context = context;
    }

    public async Task<Result<UserDto>> Handle(GetUserQuery request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
        
        if (user == null)
        {
            return Result<UserDto>.Failure(Error.NotFound("User.NotFound", $"User with ID '{request.UserId}' was not found"));
        }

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
