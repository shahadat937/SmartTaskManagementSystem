using SmartTaskManagement.Application.DTOs.Dashboard;

namespace SmartTaskManagement.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardStatsResponse> GetStatsAsync(CancellationToken ct = default);
}
