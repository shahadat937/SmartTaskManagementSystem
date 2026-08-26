namespace SmartTaskManagement.Application.DTOs.Projects;

public record CreateProjectRequest(string Name, string Description, DateTime? DueDate);
public record UpdateProjectRequest(string Name, string Description, DateTime? DueDate);

public record ProjectResponse(
    int Id,
    string Name,
    string Description,
    DateTime? DueDate,
    int OwnerId,
    string OwnerName,
    int TotalTasks,
    int CompletedTasks,
    DateTime CreatedAtUtc);
