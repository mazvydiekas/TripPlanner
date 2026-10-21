using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripPlanner.Api.DTOs.Users;
using TripPlanner.Api.Services.Interfaces;

namespace TripPlanner.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetAll() =>
        Ok(await userService.GetAllAsync());

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserResponse>> GetById(Guid id) =>
        Ok(await userService.GetByIdAsync(id));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserResponse>> Update(Guid id, UpdateUserRequest request)
    {
        if (!IsCurrentUser(id)) return Forbid();
        return Ok(await userService.UpdateAsync(id, request));
    }

    [HttpPut("{id:guid}/password")]
    public async Task<IActionResult> ChangePassword(Guid id, ChangePasswordRequest request)
    {
        if (!IsCurrentUser(id)) return Forbid();
        await userService.ChangePasswordAsync(id, request);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!IsCurrentUser(id)) return Forbid();
        await userService.DeleteAsync(id);
        return NoContent();
    }

    private bool IsCurrentUser(Guid id) =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString();
}