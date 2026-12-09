using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace daily_planner.Controllers;

public sealed class TasksController(TaskRepository taskRepository, SprintRepository sprintRepository, UserClock clock) : Controller
{
    private static readonly string[] ValidStatuses = ["open", "done"];

    public async Task<IActionResult> Index(
        string? status, string? scope, string? q, int? sprintId,
        DateOnly? from, DateOnly? to, string? due, string? sort, string? direction, int page,
        CancellationToken cancellationToken)
    {
        var sprints = await sprintRepository.GetAllAsync(cancellationToken);
        var statusFilter = ValidStatuses.Contains(status) ? status : null;
        var scopeFilter = scope is "completed" or "today" or "overdue" ? scope : null;
        if (scopeFilter == "completed" && statusFilter == "open") scopeFilter = null;
        if (scopeFilter is "today" or "overdue" && statusFilter == "done") scopeFilter = null;
        var dueMode = due is "dated" or "undated" ? due : "any";
        var sortBy = sort is "title" or "description" or "due" or "priority" or "status" or "sprint" or "created"
            ? sort : "due";
        var descending = direction == "desc";
        var dueFrom = dueMode == "undated" ? null : from;
        var dueTo = dueMode == "undated" ? null : to;
        var filterError = dueFrom > dueTo ? "Дата «с» не может быть позже даты «по»." : null;
        var searchQuery = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var today = clock.Today;
        var result = await taskRepository.SearchAsync(new TaskQuery
        {
            Status = statusFilter, Scope = scopeFilter, Search = searchQuery,
            SprintId = sprintId, DueMode = dueMode,
            FromUtc = dueFrom.HasValue ? clock.StartOfDay(dueFrom.Value) : null,
            ToExclusiveUtc = dueTo.HasValue && dueTo.Value < DateOnly.MaxValue ? clock.StartOfDay(dueTo.Value.AddDays(1)) : null,
            TodayStartUtc = clock.StartOfDay(today),
            TomorrowStartUtc = clock.StartOfDay(today.AddDays(1)),
            NowUtc = DateTimeOffset.UtcNow, SortBy = sortBy,
            Descending = descending, Page = Math.Max(1, page)
        }, cancellationToken);

        return View(new TaskListViewModel
        {
            Tasks = filterError is null ? result.Tasks : [],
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
            TotalCount = result.TotalCount,
            MatchingCount = filterError is null ? result.MatchingCount : 0,
            Page = result.Page,
            PageSize = 25,
            ZoneName = clock.ZoneName
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(DateOnly? date, int? sprintId, string? returnUrl, CancellationToken cancellationToken)
    {
        await PopulateSprintOptionsAsync(sprintId, cancellationToken);
        return View(new TaskFormViewModel
        {
            DueAtLocal = date?.ToDateTime(new TimeOnly(9, 0)),
            SprintId = sprintId,
            ReturnUrl = SafeReturnUrl(returnUrl)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaskFormViewModel form, CancellationToken cancellationToken)
    {
        form.ReturnUrl = SafeReturnUrl(form.ReturnUrl);
        form.Status = "open";
        ModelState.Remove(nameof(form.Status));
        await ValidateSprintAsync(form, cancellationToken);
        if (!ModelState.IsValid)
        {
            await PopulateSprintOptionsAsync(form.SprintId, cancellationToken);
            return View(form);
        }

        TaskItem item;
        try { item = ToTaskItem(form); }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(nameof(form.DueAtLocal), exception.Message);
            await PopulateSprintOptionsAsync(form.SprintId, cancellationToken);
            return View(form);
        }
        await taskRepository.CreateAsync(item, cancellationToken);
        TempData["SuccessMessage"] = "Задача добавлена.";
        return ReturnTo(form.ReturnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, string? returnUrl, CancellationToken cancellationToken)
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
            DueAtLocal = task.DueAt.HasValue ? clock.Local(task.DueAt.Value).DateTime : null,
            Priority = task.Priority,
            Status = task.Status,
            SprintId = task.SprintId,
            ReturnUrl = SafeReturnUrl(returnUrl)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TaskFormViewModel form, CancellationToken cancellationToken)
    {
        form.ReturnUrl = SafeReturnUrl(form.ReturnUrl);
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

        TaskItem task;
        try { task = ToTaskItem(form); }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(nameof(form.DueAtLocal), exception.Message);
            await PopulateSprintOptionsAsync(form.SprintId, cancellationToken);
            return View(form);
        }
        task.Id = id;
        if (!await taskRepository.UpdateAsync(task, cancellationToken))
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Изменения сохранены.";
        return ReturnTo(form.ReturnUrl);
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
        if (status == task.Status)
        {
            TempData["SuccessMessage"] = "Статус уже обновлён в другой вкладке.";
            return ReturnTo(returnUrl, returnTo);
        }

        if (!await taskRepository.SetStatusAsync(id, status, task.Status, cancellationToken))
        {
            TempData["SuccessMessage"] = "Статус изменился в другой вкладке. Страница обновлена.";
            return ReturnTo(returnUrl, returnTo);
        }

        TempData["SuccessMessage"] = status == "done"
            ? "Задача отмечена выполненной."
            : "Задача возвращена в открытые.";
        return ReturnTo(returnUrl, returnTo);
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
        return ReturnTo(returnUrl);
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

    private TaskItem ToTaskItem(TaskFormViewModel form) => new()
    {
        Title = form.Title.Trim(),
        Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
        DueAt = form.DueAtLocal is null
            ? null
            : clock.Utc(form.DueAtLocal.Value),
        Priority = form.Priority,
        Status = form.Status,
        SprintId = form.SprintId
    };

    private string? SafeReturnUrl(string? url) => Url.IsLocalUrl(url) ? url : null;

    private IActionResult ReturnTo(string? url, string? returnTo = null)
    {
        var local = SafeReturnUrl(url);
        if (local is not null) return LocalRedirect(local);
        return returnTo == "home" ? RedirectToAction("Index", "Home") : RedirectToAction(nameof(Index));
    }
}
