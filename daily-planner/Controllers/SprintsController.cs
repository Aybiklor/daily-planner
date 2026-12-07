using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Mvc;

namespace daily_planner.Controllers;

public sealed class SprintsController(SprintRepository sprintRepository, TaskRepository taskRepository) : Controller
{
    [HttpGet]
    public IActionResult Create() => View(new SprintFormViewModel
    {
        StartDate = DateOnly.FromDateTime(DateTime.Today),
        EndDate = DateOnly.FromDateTime(DateTime.Today.AddDays(14))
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
        var sprints = await sprintRepository.GetAllAsync(cancellationToken);
        var sprint = sprints.FirstOrDefault(item => item.Id == id);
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
}
