using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Mvc;

namespace daily_planner.Controllers;

public sealed class SprintsController(SprintRepository sprintRepository, TaskRepository taskRepository, UserClock clock) : Controller
{
    [HttpGet]
    public IActionResult Create() => View(new SprintFormViewModel
    {
        StartDate = clock.Today,
        EndDate = clock.Today.AddDays(14)
    });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SprintFormViewModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(form);
        var id = await sprintRepository.CreateAsync(new Sprint
        {
            Name = form.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
            StartDate = form.StartDate!.Value,
            EndDate = form.EndDate!.Value
        }, cancellationToken);
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var sprints = await sprintRepository.GetAllAsync(cancellationToken);
        var tasks = await taskRepository.GetAllAsync(cancellationToken);
        var cards = sprints.Select(sprint =>
        {
            var sprintTasks = tasks.Where(task => task.SprintId == sprint.Id).ToArray();
            return new SprintCardViewModel(sprint, sprintTasks.Length, sprintTasks.Count(task => task.Status == "done"));
        }).ToArray();

        return View(new SprintIndexViewModel { Sprints = cards });
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var sprint = await sprintRepository.GetByIdAsync(id, cancellationToken);
        if (sprint is null)
        {
            return NotFound();
        }

        var tasks = await taskRepository.GetAllAsync(cancellationToken);
        var sprintTasks = tasks.Where(task => task.SprintId == sprint.Id).ToArray();
        return View(new SprintDetailsViewModel
        {
            Sprint = sprint,
            Tasks = sprintTasks,
            CompletedTaskCount = sprintTasks.Count(task => task.Status == "done")
        });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var sprint = await sprintRepository.GetByIdAsync(id, cancellationToken);
        if (sprint is null) return NotFound();
        return View(new SprintFormViewModel
        {
            Id = sprint.Id, Name = sprint.Name, Description = sprint.Description,
            StartDate = sprint.StartDate, EndDate = sprint.EndDate
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SprintFormViewModel form, CancellationToken cancellationToken)
    {
        if (id != form.Id) return BadRequest();
        if (!ModelState.IsValid) return View(form);
        if (!await sprintRepository.UpdateAsync(new Sprint
        {
            Id = id, Name = form.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
            StartDate = form.StartDate!.Value, EndDate = form.EndDate!.Value
        }, cancellationToken)) return NotFound();
        TempData["SuccessMessage"] = "Спринт обновлён.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCompleted(int id, bool completed, CancellationToken cancellationToken)
    {
        if (!await sprintRepository.SetCompletedAsync(id, completed, cancellationToken)) return NotFound();
        TempData["SuccessMessage"] = completed ? "Спринт завершён." : "Спринт снова открыт.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!await sprintRepository.DeleteAsync(id, cancellationToken)) return NotFound();
        TempData["SuccessMessage"] = "Спринт удалён. Его задачи сохранены без привязки к спринту.";
        return RedirectToAction(nameof(Index));
    }
}
