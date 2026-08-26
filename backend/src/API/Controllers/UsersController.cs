using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartTaskManagement.Application.Common;
using SmartTaskManagement.Application.DTOs.Users;
using SmartTaskManagement.Application.Interfaces;

namespace SmartTaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    // Used to populate the "assign task" dropdown on the frontend.
    // Any authenticated user can view the list (needed for a Team Member to
    // see who a task is assigned to); only Admin/ProjectManager can actually
    // call TasksController's /assign endpoint.
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<UserSummaryResponse>>>> GetAll(CancellationToken ct)
    {
        var result = await _userService.GetAssignableUsersAsync(ct);
        return Ok(ApiResponse<List<UserSummaryResponse>>.Ok(result));
    }
}
