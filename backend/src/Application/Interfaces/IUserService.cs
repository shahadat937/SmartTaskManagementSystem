using SmartTaskManagement.Application.DTOs.Users;

namespace SmartTaskManagement.Application.Interfaces;

public interface IUserService
{
    Task<List<UserSummaryResponse>> GetAssignableUsersAsync(CancellationToken ct = default);
}
