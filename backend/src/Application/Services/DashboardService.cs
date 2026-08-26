using Microsoft.EntityFrameworkCore;
using SmartTaskManagement.Application.DTOs.Dashboard;
using SmartTaskManagement.Application.Interfaces;
using SmartTaskManagement.Domain.Entities;
using SmartTaskManagement.Domain.Enums;
using SmartTaskManagement.Domain.Interfaces;

namespace SmartTaskManagement.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IRepository<Project> _projects;
    private readonly IRepository<TaskItem> _tasks;
    private readonly ICurrentUserService _currentUser;

    public DashboardService(IRepository<Project> projects, IRepository<TaskItem> tasks, ICurrentUserService currentUser)
    {
        _projects = projects;
        _tasks = tasks;
        _currentUser = currentUser;
    }

    public async Task<DashboardStatsResponse> GetStatsAsync(CancellationToken ct = default)
    {
        var projectsQuery = _projects.Query().Where(p => !p.IsDeleted);
        var tasksQuery = _tasks.Query().Include(t => t.Project).Where(t => !t.IsDeleted);

        if (_currentUser.Role == "TeamMember")
        {
            projectsQuery = projectsQuery.Where(p => p.OwnerId == _currentUser.UserId || p.Tasks.Any(t => t.AssignedToId == _currentUser.UserId));
            tasksQuery = tasksQuery.Where(t => t.AssignedToId == _currentUser.UserId);
        }
        else if (_currentUser.Role == "ProjectManager")
        {
            projectsQuery = projectsQuery.Where(p => p.OwnerId == _currentUser.UserId);
            tasksQuery = tasksQuery.Where(t => t.Project.OwnerId == _currentUser.UserId);
        }
        // Admin sees everything

        var totalProjects = await projectsQuery.CountAsync(ct);
        var allTasks = await tasksQuery.ToListAsync(ct);

        var tasksByStatus = Enum.GetValues<TaskItemStatus>()
            .ToDictionary(s => s.ToString(), s => allTasks.Count(t => t.Status == s));

        var tasksByPriority = Enum.GetValues<TaskPriority>()
            .ToDictionary(p => p.ToString(), p => allTasks.Count(t => t.Priority == p));

        var completed = allTasks.Count(t => t.Status == TaskItemStatus.Completed);
        var pending = allTasks.Count(t => t.Status != TaskItemStatus.Completed && t.Status != TaskItemStatus.Cancelled);

        var upcoming = allTasks
            .Where(t => t.DueDate.HasValue && t.DueDate.Value >= DateTime.UtcNow.Date
                        && t.Status != TaskItemStatus.Completed && t.Status != TaskItemStatus.Cancelled)
            .OrderBy(t => t.DueDate)
            .Take(10)
            .Select(t => new UpcomingTaskDto(t.Id, t.Title, t.DueDate!.Value, t.Project.Name, t.Priority.ToString()))
            .ToList();

        return new DashboardStatsResponse(
            totalProjects,
            allTasks.Count,
            completed,
            pending,
            tasksByStatus,
            tasksByPriority,
            upcoming);
    }
}
