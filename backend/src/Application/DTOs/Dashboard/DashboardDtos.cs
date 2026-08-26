namespace SmartTaskManagement.Application.DTOs.Dashboard;

public record DashboardStatsResponse(
    int TotalProjects,
    int TotalTasks,
    int CompletedTasks,
    int PendingTasks,
    Dictionary<string, int> TasksByStatus,
    Dictionary<string, int> TasksByPriority,
    List<UpcomingTaskDto> UpcomingDueTasks);

public record UpcomingTaskDto(int Id, string Title, DateTime DueDate, string ProjectName, string Priority);
