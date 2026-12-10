using daily_planner.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace daily_planner.Controllers;

[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdminController(AdminRepository admin, UserRepository users, CurrentUser currentUser) : Controller
{
    [HttpGet("/admin/{section?}", Name = "Admin")]
    public async Task<IActionResult> Index(
        [FromRoute] string? section, CancellationToken cancellationToken, [FromQuery] int page = 1)
    {
        if (!await users.IsAdminAsync(currentUser.Id, cancellationToken))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (!ModelState.IsValid || page < 1)
        {
            return BadRequest();
        }

        return section?.ToLowerInvariant() switch
        {
            null or "users" => View("Users", await admin.GetUsersAsync(page, cancellationToken)),
            "tasks" => View("Tasks", await admin.GetTasksAsync(page, cancellationToken)),
            "sprints" => View("Sprints", await admin.GetSprintsAsync(page, cancellationToken)),
            _ => NotFound()
        };
    }
}
