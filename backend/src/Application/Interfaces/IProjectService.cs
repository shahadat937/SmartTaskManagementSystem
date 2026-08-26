using SmartTaskManagement.Application.Common;
using SmartTaskManagement.Application.DTOs.Projects;

namespace SmartTaskManagement.Application.Interfaces;

public interface IProjectService
{
    Task<PagedResult<ProjectResponse>> GetProjectsAsync(PagedRequest request, CancellationToken ct = default);
    Task<ProjectResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProjectResponse> CreateAsync(CreateProjectRequest request, CancellationToken ct = default);
    Task<ProjectResponse> UpdateAsync(int id, UpdateProjectRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
