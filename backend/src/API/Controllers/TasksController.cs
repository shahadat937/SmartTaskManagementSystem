using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartTaskManagement.Application.Common;
using SmartTaskManagement.Application.DTOs.Tasks;
using SmartTaskManagement.Application.Interfaces;

namespace SmartTaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly ITaskDescriptionAiService _aiService;

    public TasksController(ITaskService taskService, ITaskDescriptionAiService aiService)
    {
        _taskService = taskService;
        _aiService = aiService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<TaskResponse>>>> GetAll(
        [FromQuery] int? projectId, [FromQuery] PagedRequest request, CancellationToken ct)
    {
        var result = await _taskService.GetTasksAsync(projectId, request, ct);
        return Ok(ApiResponse<PagedResult<TaskResponse>>.Ok(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<TaskResponse>>> GetById(int id, CancellationToken ct)
    {
        var result = await _taskService.GetByIdAsync(id, ct);
        return Ok(ApiResponse<TaskResponse>.Ok(result));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,ProjectManager")]
    public async Task<ActionResult<ApiResponse<TaskResponse>>> Create(CreateTaskRequest request, CancellationToken ct)
    {
        var result = await _taskService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<TaskResponse>.Ok(result, "Task created."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,ProjectManager")]
    public async Task<ActionResult<ApiResponse<TaskResponse>>> Update(int id, UpdateTaskRequest request, CancellationToken ct)
    {
        var result = await _taskService.UpdateAsync(id, request, ct);
        return Ok(ApiResponse<TaskResponse>.Ok(result, "Task updated."));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<ApiResponse<TaskResponse>>> UpdateStatus(int id, UpdateTaskStatusRequest request, CancellationToken ct)
    {
        // Intentionally open to any authenticated role — TaskService enforces
        // that a Team Member may only move tasks assigned to them.
        var result = await _taskService.UpdateStatusAsync(id, request, ct);
        return Ok(ApiResponse<TaskResponse>.Ok(result, "Task status updated."));
    }

    [HttpPatch("{id:int}/assign")]
    [Authorize(Roles = "Admin,ProjectManager")]
    public async Task<ActionResult<ApiResponse<TaskResponse>>> Assign(int id, AssignTaskRequest request, CancellationToken ct)
    {
        var result = await _taskService.AssignAsync(id, request, ct);
        return Ok(ApiResponse<TaskResponse>.Ok(result, "Task assigned."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,ProjectManager")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct)
    {
        await _taskService.DeleteAsync(id, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Task deleted."));
    }

    [HttpPost("improve-description")]
    public async Task<ActionResult<ApiResponse<ImproveTaskDescriptionResponse>>> ImproveDescription(
        ImproveTaskDescriptionRequest request, CancellationToken ct)
    {
        var improved = await _aiService.ImproveDescriptionAsync(request.RawDescription, ct);
        return Ok(ApiResponse<ImproveTaskDescriptionResponse>.Ok(
            new ImproveTaskDescriptionResponse(request.RawDescription, improved)));
    }
}
