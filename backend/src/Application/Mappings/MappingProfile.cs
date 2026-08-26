using AutoMapper;
using SmartTaskManagement.Application.DTOs.Projects;
using SmartTaskManagement.Application.DTOs.Tasks;
using SmartTaskManagement.Domain.Entities;

namespace SmartTaskManagement.Application.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Project, ProjectResponse>()
            .ConstructUsing(p => new ProjectResponse(
                p.Id, p.Name, p.Description, p.DueDate,
                p.OwnerId, p.Owner.FullName,
                p.Tasks.Count,
                p.Tasks.Count(t => t.Status == Domain.Enums.TaskItemStatus.Completed),
                p.CreatedAtUtc));

        CreateMap<TaskItem, TaskResponse>()
            .ConstructUsing(t => new TaskResponse(
                t.Id, t.Title, t.Description, t.Status, t.Priority, t.DueDate,
                t.ProjectId, t.Project.Name,
                t.AssignedToId, t.AssignedTo != null ? t.AssignedTo.FullName : null,
                t.CreatedAtUtc));
    }
}
