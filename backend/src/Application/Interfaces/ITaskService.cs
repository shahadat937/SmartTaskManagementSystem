using SmartTaskManagement.Application.Common;
using SmartTaskManagement.Application.DTOs.Tasks;

namespace SmartTaskManagement.Application.Interfaces;

public interface ITaskService
{
    Task<PagedResult<TaskResponse>> GetTasksAsync(int? projectId, PagedRequest request, CancellationToken ct = default);
    Task<TaskResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken ct = default);
    Task<TaskResponse> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken ct = default);
    Task<TaskResponse> UpdateStatusAsync(int id, UpdateTaskStatusRequest request, CancellationToken ct = default);
    Task<TaskResponse> AssignAsync(int id, AssignTaskRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
