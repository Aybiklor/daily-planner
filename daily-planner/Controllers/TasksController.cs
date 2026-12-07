using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace daily_planner.Controllers;

public sealed class TasksController(TaskRepository taskRepository, SprintRepository sprintRepository) : Controller
{
    private static readonly string[] ValidStatuses = ["open", "done"];

    public async Task<IActionResult> Index(
        string? status, string? scope, string? q, int? sprintId,
        DateOnly? from, DateOnly? to, string? due, string? sort, string? direction,
        CancellationToken cancellationToken)
    {
        var allTasks = await taskRepository.GetAllAsync(cancellationToken);
        var sprints = await sprintRepository.GetAllAsync(cancellationToken);
        var statusFilter = ValidStatuses.Contains(status) ? status : null;
        var scopeFilter = scope is "completed" or "today" or "overdue" ? scope : null;
        var dueMode = due is "dated" or "undated" ? due : "any";
        var sortBy = sort is "title" or "description" or "due" or "priority" or "status" or "sprint" or "created"
            ? sort : "due";
        var descending = direction == "desc";
        var dueFrom = dueMode == "undated" ? null : from;
        var dueTo = dueMode == "undated" ? null : to;
        var filterError = dueFrom > dueTo ? "Дата «с» не может быть позже даты «по»." : null;
        var today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly? LocalDueDate(TaskItem task) => task.DueAt is null
            ? null
            : DateOnly.FromDateTime(task.DueAt.Value.ToLocalTime().DateTime);
        var searchQuery = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var filteredTasks = allTasks
            .Where(task => statusFilter is null || task.Status == statusFilter)
            .Where(task => scopeFilter switch
            {
                "completed" => task.Status == "done",
                "today" => task.Status != "done" && LocalDueDate(task) == today,
                "overdue" => task.Status != "done" && LocalDueDate(task) < today,
                _ => true
            })
            .Where(task => sprintId is null || task.SprintId == sprintId)
            .Where(task => dueMode switch
            {
                "dated" => task.DueAt.HasValue,
                "undated" => !task.DueAt.HasValue,
                _ => true
            })
            .Where(task => dueFrom is null || LocalDueDate(task) >= dueFrom)
            .Where(task => dueTo is null || LocalDueDate(task) <= dueTo)
            .Where(task => searchQuery is null || task.Title.Contains(searchQuery, StringComparison.OrdinalIgnoreCase)
                || (task.Description?.Contains(searchQuery, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToArray();

        if (filterError is not null) filteredTasks = [];

        IOrderedEnumerable<TaskItem> orderedTasks = sortBy switch
        {
            "title" => descending
                ? filteredTasks.OrderByDescending(task => task.Title, StringComparer.CurrentCultureIgnoreCase)
                : filteredTasks.OrderBy(task => task.Title, StringComparer.CurrentCultureIgnoreCase),
            "description" => descending
                ? filteredTasks.OrderBy(task => task.Description is null).ThenByDescending(task => task.Description, StringComparer.CurrentCultureIgnoreCase)
                : filteredTasks.OrderBy(task => task.Description is null).ThenBy(task => task.Description, StringComparer.CurrentCultureIgnoreCase),
            "priority" => descending
                ? filteredTasks.OrderByDescending(task => PriorityOrder(task.Priority))
                : filteredTasks.OrderBy(task => PriorityOrder(task.Priority)),
            "status" => descending
                ? filteredTasks.OrderByDescending(task => task.Status)
                : filteredTasks.OrderBy(task => task.Status),
            "sprint" => descending
                ? filteredTasks.OrderBy(task => task.SprintName is null).ThenByDescending(task => task.SprintName, StringComparer.CurrentCultureIgnoreCase)
                : filteredTasks.OrderBy(task => task.SprintName is null).ThenBy(task => task.SprintName, StringComparer.CurrentCultureIgnoreCase),
            "created" => descending
                ? filteredTasks.OrderByDescending(task => task.CreatedAt)
                : filteredTasks.OrderBy(task => task.CreatedAt),
            _ => descending
                ? filteredTasks.OrderBy(task => task.DueAt is null).ThenByDescending(task => task.DueAt)
                : filteredTasks.OrderBy(task => task.DueAt is null).ThenBy(task => task.DueAt)
        };

        return View(new TaskListViewModel
        {
            Tasks = orderedTasks.ThenBy(task => task.Id).ToArray(),
            StatusFilter = statusFilter,
            ScopeFilter = scopeFilter,
            SearchQuery = searchQuery,
            SprintFilter = sprintId,
            Sprints = sprints,
            DueFrom = dueFrom,
            DueTo = dueTo,
            DueMode = dueMode,
            SortBy = sortBy,
            Descending = descending,
            FilterError = filterError,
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
        form.Status = "open";
        ModelState.Remove(nameof(form.Status));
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
    public async Task<IActionResult> SetStatus(int id, string status, string? returnTo, string? returnUrl, CancellationToken cancellationToken)
    {
        if (!ValidStatuses.Contains(status))
        {
            return BadRequest();
        }

        var task = await taskRepository.GetByIdAsync(id, cancellationToken);
        if (task is null) return NotFound();
        var nextStatus = task.Status == "done" ? "open" : "done";
        if (status != nextStatus) return BadRequest();

        if (!await taskRepository.SetStatusAsync(id, status, task.Status, cancellationToken))
        {
            return Conflict("Статус задачи изменился. Обновите страницу.");
        }

        TempData["SuccessMessage"] = status == "done"
            ? "Задача отмечена выполненной."
            : "Задача возвращена в открытые.";
        if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return returnTo == "home" ? RedirectToAction("Index", "Home") : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl, CancellationToken cancellationToken)
    {
        if (!await taskRepository.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Задача удалена.";
        if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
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

    private static int PriorityOrder(string priority) => priority switch
    {
        "low" => 0,
        "medium" => 1,
        _ => 2
    };
}
