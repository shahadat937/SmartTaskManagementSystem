using SmartTaskManagement.Domain.Enums;

namespace SmartTaskManagement.Application.DTOs.Tasks;

public record CreateTaskRequest(
    string Title,
    string Description,
    int ProjectId,
    TaskPriority Priority,
    DateTime? DueDate,
    int? AssignedToId);

public record UpdateTaskRequest(
    string Title,
    string Description,
    TaskPriority Priority,
    DateTime? DueDate);

public record UpdateTaskStatusRequest(TaskItemStatus Status);
public record AssignTaskRequest(int UserId);

public record TaskResponse(
    int Id,
    string Title,
    string Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateTime? DueDate,
    int ProjectId,
    string ProjectName,
    int? AssignedToId,
    string? AssignedToName,
    DateTime CreatedAtUtc);

public record ImproveTaskDescriptionRequest(string RawDescription);
public record ImproveTaskDescriptionResponse(string OriginalDescription, string ImprovedDescription);
