using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SmartTaskManagement.Application.Common;
using SmartTaskManagement.Application.DTOs.Tasks;
using SmartTaskManagement.Application.Exceptions;
using SmartTaskManagement.Application.Interfaces;
using SmartTaskManagement.Domain.Entities;
using SmartTaskManagement.Domain.Interfaces;

namespace SmartTaskManagement.Application.Services;

public class TaskService : ITaskService
{
    private readonly IRepository<TaskItem> _tasks;
    private readonly IRepository<Project> _projects;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;

    public TaskService(IRepository<TaskItem> tasks, IRepository<Project> projects, ICurrentUserService currentUser, IMapper mapper)
    {
        _tasks = tasks;
        _projects = projects;
        _currentUser = currentUser;
        _mapper = mapper;
    }

    public async Task<PagedResult<TaskResponse>> GetTasksAsync(int? projectId, PagedRequest request, CancellationToken ct = default)
    {
        var query = _tasks.Query()
            .Include(t => t.Project)
            .Include(t => t.AssignedTo)
            .Where(t => !t.IsDeleted);

        if (projectId.HasValue)
            query = query.Where(t => t.ProjectId == projectId.Value);

        if (_currentUser.Role == "TeamMember")
            query = query.Where(t => t.AssignedToId == _currentUser.UserId || t.Project.OwnerId == _currentUser.UserId);

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(t => t.Title.Contains(term) || t.Description.Contains(term));
        }

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "duedate" => request.SortDescending ? query.OrderByDescending(t => t.DueDate) : query.OrderBy(t => t.DueDate),
            "priority" => request.SortDescending ? query.OrderByDescending(t => t.Priority) : query.OrderBy(t => t.Priority),
            "status" => request.SortDescending ? query.OrderByDescending(t => t.Status) : query.OrderBy(t => t.Status),
            _ => request.SortDescending ? query.OrderByDescending(t => t.CreatedAtUtc) : query.OrderBy(t => t.CreatedAtUtc)
        };

        var totalCount = await query.CountAsync(ct);
        var items = await query.Skip((request.PageNumber - 1) * request.PageSize).Take(request.PageSize).ToListAsync(ct);

        return new PagedResult<TaskResponse>
        {
            Items = items.Select(t => _mapper.Map<TaskResponse>(t)).ToList(),
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<TaskResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var task = await GetTrackedAsync(id, ct);
        return _mapper.Map<TaskResponse>(task);
    }

    public async Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        if (_currentUser.Role == "TeamMember")
            throw new ForbiddenException("Team members cannot create tasks.");

        var project = await _projects.Query().FirstOrDefaultAsync(p => p.Id == request.ProjectId && !p.IsDeleted, ct)
            ?? throw new NotFoundException(nameof(Project), request.ProjectId);

        if (_currentUser.Role == "ProjectManager" && project.OwnerId != _currentUser.UserId)
            throw new ForbiddenException("You can only add tasks to projects you own.");

        var task = new TaskItem
        {
            Title = request.Title,
            Description = request.Description,
            ProjectId = request.ProjectId,
            Priority = request.Priority,
            DueDate = request.DueDate,
            AssignedToId = request.AssignedToId,
            Status = Domain.Enums.TaskItemStatus.ToDo
        };

        await _tasks.AddAsync(task, ct);
        await _tasks.SaveChangesAsync(ct);
        return await GetByIdAsync(task.Id, ct);
    }

    public async Task<TaskResponse> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        var task = await GetTrackedAsync(id, ct);
        EnsureCanModify(task);

        task.Title = request.Title;
        task.Description = request.Description;
        task.Priority = request.Priority;
        task.DueDate = request.DueDate;
        task.UpdatedAtUtc = DateTime.UtcNow;

        await _tasks.SaveChangesAsync(ct);
        return _mapper.Map<TaskResponse>(task);
    }

    public async Task<TaskResponse> UpdateStatusAsync(int id, UpdateTaskStatusRequest request, CancellationToken ct = default)
    {
        var task = await GetTrackedAsync(id, ct);
        // Any assignee, owner, PM, or Admin may update status (progressing your own work shouldn't need PM rights)
        if (_currentUser.Role == "TeamMember" && task.AssignedToId != _currentUser.UserId)
            throw new ForbiddenException("You can only update the status of tasks assigned to you.");

        task.Status = request.Status;
        task.UpdatedAtUtc = DateTime.UtcNow;
        await _tasks.SaveChangesAsync(ct);
        return _mapper.Map<TaskResponse>(task);
    }

    public async Task<TaskResponse> AssignAsync(int id, AssignTaskRequest request, CancellationToken ct = default)
    {
        var task = await GetTrackedAsync(id, ct);
        EnsureCanModify(task);

        task.AssignedToId = request.UserId;
        task.UpdatedAtUtc = DateTime.UtcNow;
        await _tasks.SaveChangesAsync(ct);
        return _mapper.Map<TaskResponse>(task);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var task = await GetTrackedAsync(id, ct);
        EnsureCanModify(task);

        task.IsDeleted = true;
        task.UpdatedAtUtc = DateTime.UtcNow;
        await _tasks.SaveChangesAsync(ct);
    }

    private async Task<TaskItem> GetTrackedAsync(int id, CancellationToken ct)
    {
        var task = await _tasks.Query()
            .Include(t => t.Project)
            .Include(t => t.AssignedTo)
            .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted, ct);

        if (task == null) throw new NotFoundException(nameof(TaskItem), id);

        if (_currentUser.Role == "TeamMember"
            && task.AssignedToId != _currentUser.UserId
            && task.Project.OwnerId != _currentUser.UserId)
            throw new ForbiddenException();

        return task;
    }

    private void EnsureCanModify(TaskItem task)
    {
        if (_currentUser.Role == "TeamMember")
            throw new ForbiddenException("Team members cannot edit, assign, or delete tasks.");
        if (_currentUser.Role == "ProjectManager" && task.Project.OwnerId != _currentUser.UserId)
            throw new ForbiddenException("You can only manage tasks in projects you own.");
    }
}
