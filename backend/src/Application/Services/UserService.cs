using Microsoft.EntityFrameworkCore;
using SmartTaskManagement.Application.DTOs.Users;
using SmartTaskManagement.Application.Interfaces;
using SmartTaskManagement.Domain.Entities;
using SmartTaskManagement.Domain.Interfaces;

namespace SmartTaskManagement.Application.Services;

public class UserService : IUserService
{
    private readonly IRepository<User> _users;

    public UserService(IRepository<User> users)
    {
        _users = users;
    }

    public async Task<List<UserSummaryResponse>> GetAssignableUsersAsync(CancellationToken ct = default)
    {
        // Any active user can be assigned a task (Admin/PM/Team Member alike) —
        // it's the *caller's* role that's restricted to Admin/ProjectManager via
        // the controller's [Authorize], not who can be picked as an assignee.
        return await _users.Query()
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new UserSummaryResponse(u.Id, u.FullName, u.Email, u.Role.ToString()))
            .ToListAsync(ct);
    }
}
