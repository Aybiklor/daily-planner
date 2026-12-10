using daily_planner.Auth;
using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;

namespace daily_planner.Controllers;

[Authorize]
[TypeFilter(typeof(AdminAccessFilter))]
[AutoValidateAntiforgeryToken]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AdminController(AdminRepository admin, UserRepository users) : Controller
{
    [HttpGet("/admin/{section?}", Name = "Admin")]
    public async Task<IActionResult> Index(
        [FromRoute] string? section, CancellationToken cancellationToken, [FromQuery] int page = 1)
    {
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

    [HttpGet("/admin/users/{id:int}/edit")]
    public async Task<IActionResult> EditUser([FromRoute] int id, CancellationToken cancellationToken)
    {
        var user = await admin.GetUserAsync(id, cancellationToken);
        return user is null ? NotFound() : View(new AccountProfileViewModel { Name = user.Name, Email = user.Email });
    }

    [HttpPost("/admin/users/{id:int}/edit")]
    public async Task<IActionResult> EditUser(
        [FromRoute] int id, AccountProfileViewModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(form);

        try
        {
            return await users.UpdateProfileAsync(id, form.Name, form.Email, cancellationToken)
                ? Saved("users")
                : NotFound();
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation
            && exception.ConstraintName == "ux_users_email")
        {
            ModelState.AddModelError(nameof(form.Email), "Этот адрес уже зарегистрирован.");
            return View(form);
        }
    }

    [HttpGet("/admin/tasks/{id:int}/edit")]
    public async Task<IActionResult> EditTask([FromRoute] int id, CancellationToken cancellationToken)
    {
        var row = await admin.GetTaskAsync(id, cancellationToken);
        if (row is null) return NotFound();

        var task = row.Task;
        var sprints = await admin.GetSprintOptionsAsync(row.Owner.Id, cancellationToken);
        return TaskEditView(new TaskFormViewModel
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            DueAtLocal = task.DueAt?.UtcDateTime,
            Priority = task.Priority,
            Status = task.Status,
            SprintId = task.SprintId
        }, row.Owner, sprints);
    }

    [HttpPost("/admin/tasks/{id:int}/edit")]
    public async Task<IActionResult> EditTask(
        [FromRoute] int id, TaskFormViewModel form, CancellationToken cancellationToken)
    {
        var row = await admin.GetTaskAsync(id, cancellationToken);
        if (row is null) return NotFound();

        form.Id = id;
        var sprints = await admin.GetSprintOptionsAsync(row.Owner.Id, cancellationToken);
        if (form.SprintId is int sprintId && sprints.All(sprint => sprint.Id != sprintId))
        {
            ModelState.AddModelError(nameof(form.SprintId), "Выберите спринт владельца задачи.");
        }

        if (!ModelState.IsValid) return TaskEditView(form, row.Owner, sprints);

        var task = new TaskItem
        {
            Id = id,
            Title = form.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
            DueAt = form.DueAtLocal is DateTime due ? new DateTimeOffset(DateTime.SpecifyKind(due, DateTimeKind.Utc)) : null,
            Priority = form.Priority,
            Status = form.Status,
            SprintId = form.SprintId
        };
        try
        {
            return await admin.UpdateTaskAsync(row.Owner.Id, task, cancellationToken)
                ? Saved("tasks")
                : NotFound();
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation
            && exception.ConstraintName == "fk_tasks_owned_sprint")
        {
            ModelState.AddModelError(nameof(form.SprintId), "Выбранный спринт больше недоступен.");
            sprints = await admin.GetSprintOptionsAsync(row.Owner.Id, cancellationToken);
            return TaskEditView(form, row.Owner, sprints);
        }
    }

    [HttpGet("/admin/sprints/{id:int}/edit")]
    public async Task<IActionResult> EditSprint([FromRoute] int id, CancellationToken cancellationToken)
    {
        var row = await admin.GetSprintAsync(id, cancellationToken);
        if (row is null) return NotFound();

        var sprint = row.Sprint;
        return View(new AdminSprintFormViewModel
        {
            Name = sprint.Name,
            Description = sprint.Description,
            StartDate = sprint.StartDate,
            EndDate = sprint.EndDate,
            Status = sprint.Status
        });
    }

    [HttpPost("/admin/sprints/{id:int}/edit")]
    public async Task<IActionResult> EditSprint(
        [FromRoute] int id, AdminSprintFormViewModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(form);

        return await admin.UpdateSprintAsync(new Sprint
        {
            Id = id,
            Name = form.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
            StartDate = form.StartDate!.Value,
            EndDate = form.EndDate!.Value,
            Status = form.Status
        }, cancellationToken) ? Saved("sprints") : NotFound();
    }

    private IActionResult TaskEditView(TaskFormViewModel form, AdminOwner owner, IReadOnlyList<AdminSprintOption> sprints)
    {
        ViewData["Owner"] = owner;
        ViewBag.SprintOptions = new SelectList(sprints, nameof(AdminSprintOption.Id), nameof(AdminSprintOption.Name));
        return View("EditTask", form);
    }

    private IActionResult Saved(string section)
    {
        TempData["SuccessMessage"] = "Изменения сохранены.";
        int? page = int.TryParse(Request.Query["page"], out var number) && number > 1 ? number : null;
        return RedirectToRoute("Admin", new { section, page });
    }
}
