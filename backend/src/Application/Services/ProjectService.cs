using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SmartTaskManagement.Application.Common;
using SmartTaskManagement.Application.DTOs.Projects;
using SmartTaskManagement.Application.Exceptions;
using SmartTaskManagement.Application.Interfaces;
using SmartTaskManagement.Domain.Entities;
using SmartTaskManagement.Domain.Interfaces;

namespace SmartTaskManagement.Application.Services;

public class ProjectService : IProjectService
{
    private readonly IRepository<Project> _projects;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;

    public ProjectService(IRepository<Project> projects, ICurrentUserService currentUser, IMapper mapper)
    {
        _projects = projects;
        _currentUser = currentUser;
        _mapper = mapper;
    }

    public async Task<PagedResult<ProjectResponse>> GetProjectsAsync(PagedRequest request, CancellationToken ct = default)
    {
        var query = _projects.Query()
            .Include(p => p.Owner)
            .Include(p => p.Tasks)
            .Where(p => !p.IsDeleted);

        // Team Members only see projects they own or have tasks assigned in;
        // Admin & Project Manager see all
        if (_currentUser.Role == "TeamMember")
        {
            query = query.Where(p => p.OwnerId == _currentUser.UserId
                || p.Tasks.Any(t => t.AssignedToId == _currentUser.UserId));
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(p => p.Name.Contains(term) || p.Description.Contains(term));
        }

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "name" => request.SortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "duedate" => request.SortDescending ? query.OrderByDescending(p => p.DueDate) : query.OrderBy(p => p.DueDate),
            _ => request.SortDescending ? query.OrderByDescending(p => p.CreatedAtUtc) : query.OrderBy(p => p.CreatedAtUtc)
        };

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        return new PagedResult<ProjectResponse>
        {
            Items = items.Select(p => _mapper.Map<ProjectResponse>(p)).ToList(),
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ProjectResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var project = await _projects.Query()
            .Include(p => p.Owner)
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct);

        if (project == null) throw new NotFoundException(nameof(Project), id);
        EnsureCanAccess(project);
        return _mapper.Map<ProjectResponse>(project);
    }

    public async Task<ProjectResponse> CreateAsync(CreateProjectRequest request, CancellationToken ct = default)
    {
        if (_currentUser.Role == "TeamMember")
            throw new ForbiddenException("Team members cannot create projects.");

        var project = new Project
        {
            Name = request.Name,
            Description = request.Description,
            DueDate = request.DueDate,
            OwnerId = _currentUser.UserId!.Value
        };

        await _projects.AddAsync(project, ct);
        await _projects.SaveChangesAsync(ct);

        return await GetByIdAsync(project.Id, ct);
    }

    public async Task<ProjectResponse> UpdateAsync(int id, UpdateProjectRequest request, CancellationToken ct = default)
    {
        var project = await _projects.Query().Include(p => p.Owner).Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct);
        if (project == null) throw new NotFoundException(nameof(Project), id);
        EnsureCanModify(project);

        project.Name = request.Name;
        project.Description = request.Description;
        project.DueDate = request.DueDate;
        project.UpdatedAtUtc = DateTime.UtcNow;

        await _projects.SaveChangesAsync(ct);
        return _mapper.Map<ProjectResponse>(project);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var project = await _projects.Query().FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct);
        if (project == null) throw new NotFoundException(nameof(Project), id);
        EnsureCanModify(project);

        // Soft delete
        project.IsDeleted = true;
        project.UpdatedAtUtc = DateTime.UtcNow;
        await _projects.SaveChangesAsync(ct);
    }

    private void EnsureCanAccess(Project project)
    {
        if (_currentUser.Role == "TeamMember"
            && project.OwnerId != _currentUser.UserId
            && !project.Tasks.Any(t => t.AssignedToId == _currentUser.UserId))
        {
            throw new ForbiddenException();
        }
    }

    private void EnsureCanModify(Project project)
    {
        // Admin can modify anything; Project Manager only their own projects
        if (_currentUser.Role == "TeamMember")
            throw new ForbiddenException("Team members cannot modify projects.");
        if (_currentUser.Role == "ProjectManager" && project.OwnerId != _currentUser.UserId)
            throw new ForbiddenException("You can only modify projects you own.");
    }
}
