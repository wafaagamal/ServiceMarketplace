using MediatR;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts.DTOs;
using Users.API.Data;

namespace Users.API.Application.Queries.Handlers;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, PagedResult<UserDto>>
{
    private readonly UsersDbContext _context;

    public GetUsersQueryHandler(UsersDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Users.AsQueryable();

        if (request.UserType.HasValue)
            query = query.Where(u => u.UserType == request.UserType.Value);

        if (request.IsActive.HasValue)
            query = query.Where(u => u.IsActive == request.IsActive.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(u => new UserDto(
                u.Id,
                u.Email,
                u.FirstName,
                u.LastName,
                u.PhoneNumber,
                u.UserType,
                u.Rating,
                u.TotalReviews,
                u.IsActive,
                u.Latitude,
                u.Longitude,
                u.ServiceCategories
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserDto>(users, totalCount, request.Page, request.PageSize);
    }
}
