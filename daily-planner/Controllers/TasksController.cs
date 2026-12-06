using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace daily_planner.Controllers;

public sealed class TasksController(TaskRepository taskRepository, SprintRepository sprintRepository) : Controller
{
    private static readonly string[] ValidStatuses = ["open", "in_progress", "done"];

    public async Task<IActionResult> Index(string? status, CancellationToken cancellationToken)
    {
        var allTasks = await taskRepository.GetAllAsync(cancellationToken);
        var statusFilter = ValidStatuses.Contains(status) ? status : null;
        var filteredTasks = statusFilter is null
            ? allTasks
            : allTasks.Where(task => task.Status == statusFilter).ToArray();

        return View(new TaskListViewModel
        {
            Tasks = filteredTasks,
            StatusFilter = statusFilter,
            TotalCount = allTasks.Count
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(DateOnly? date, int? sprintId, CancellationToken cancellationToken)
    {
        await PopulateSprintOptionsAsync(sprintId, cancellationToken);
        return View(new TaskFormViewModel
        {
            DueAtLocal = date?.ToDateTime(new TimeOnly(9, 0)),
            SprintId = sprintId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaskFormViewModel form, CancellationToken cancellationToken)
    {
        await ValidateSprintAsync(form, cancellationToken);
        if (!ModelState.IsValid)
        {
            await PopulateSprintOptionsAsync(form.SprintId, cancellationToken);
            return View(form);
        }

        await taskRepository.CreateAsync(ToTaskItem(form), cancellationToken);
        TempData["SuccessMessage"] = "Задача добавлена.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var task = await taskRepository.GetByIdAsync(id, cancellationToken);
        if (task is null)
        {
            return NotFound();
        }

        await PopulateSprintOptionsAsync(task.SprintId, cancellationToken);
        return View(new TaskFormViewModel
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            DueAtLocal = task.DueAt?.ToLocalTime().DateTime,
            Priority = task.Priority,
            Status = task.Status,
            SprintId = task.SprintId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TaskFormViewModel form, CancellationToken cancellationToken)
    {
        if (form.Id != id)
        {
            return BadRequest();
        }

        await ValidateSprintAsync(form, cancellationToken);
        if (!ModelState.IsValid)
        {
            await PopulateSprintOptionsAsync(form.SprintId, cancellationToken);
            return View(form);
        }

        var task = ToTaskItem(form);
        task.Id = id;
        if (!await taskRepository.UpdateAsync(task, cancellationToken))
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Изменения сохранены.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, string status, CancellationToken cancellationToken)
    {
        if (!ValidStatuses.Contains(status))
        {
            return BadRequest();
        }

        if (!await taskRepository.SetStatusAsync(id, status, cancellationToken))
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = status == "done" ? "Задача отмечена выполненной." : "Статус задачи изменён.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!await taskRepository.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Задача удалена.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateSprintOptionsAsync(int? selectedSprintId, CancellationToken cancellationToken)
    {
        var sprints = await sprintRepository.GetAllAsync(cancellationToken);
        ViewBag.SprintOptions = new SelectList(sprints, "Id", "Name", selectedSprintId);
    }

    private async Task ValidateSprintAsync(TaskFormViewModel form, CancellationToken cancellationToken)
    {
        if (form.SprintId is null)
        {
            return;
        }

        var sprints = await sprintRepository.GetAllAsync(cancellationToken);
        if (sprints.All(sprint => sprint.Id != form.SprintId))
        {
            ModelState.AddModelError(nameof(form.SprintId), "Выбранный спринт не найден.");
        }
    }

    private static TaskItem ToTaskItem(TaskFormViewModel form) => new()
    {
        Title = form.Title.Trim(),
        Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
        DueAt = form.DueAtLocal is null
            ? null
            : new DateTimeOffset(DateTime.SpecifyKind(form.DueAtLocal.Value, DateTimeKind.Local)).ToUniversalTime(),
        Priority = form.Priority,
        Status = form.Status,
        SprintId = form.SprintId
    };
}
