using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace daily_planner.Controllers
{
    public class HomeController : Controller
    {
        private readonly TaskRepository _taskRepository;
        private readonly SprintRepository _sprintRepository;

        public HomeController(TaskRepository taskRepository, SprintRepository sprintRepository)
        {
            _taskRepository = taskRepository;
            _sprintRepository = sprintRepository;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var tasks = await _taskRepository.GetAllAsync(cancellationToken);
            var sprint = await _sprintRepository.GetActiveAsync(cancellationToken);
            var today = DateOnly.FromDateTime(DateTime.Today);

            DateOnly? LocalDueDate(TaskItem task) => task.DueAt is null
                ? null
                : DateOnly.FromDateTime(task.DueAt.Value.ToLocalTime().DateTime);

            var todayTasks = tasks
                .Where(task => LocalDueDate(task) == today)
                .OrderBy(task => task.DueAt)
                .ToList();

            var upcomingTasks = tasks
                .Where(task => task.Status != "done" && LocalDueDate(task) >= today)
                .OrderBy(task => task.DueAt)
                .Take(4)
                .ToList();

            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
            var calendarDays = Enumerable.Range(1, daysInMonth)
                .Select(day =>
                {
                    var date = new DateOnly(today.Year, today.Month, day);
                    var taskCount = tasks.Count(task => LocalDueDate(task) == date);
                    return new CalendarDayViewModel(day, taskCount, date == today);
                })
                .ToList();

            var sprintTasks = sprint is null
                ? Array.Empty<TaskItem>()
                : tasks.Where(task => task.SprintId == sprint.Id).ToArray();

            var model = new DashboardViewModel
            {
                Today = today,
                TodayLabel = DateTime.Today.ToString("dddd, d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("ru-RU")),
                TodayTasks = todayTasks,
                UpcomingTasks = upcomingTasks,
                CalendarDays = calendarDays,
                CalendarLeadingDays = ((int)monthStart.DayOfWeek + 6) % 7,
                ActiveSprint = sprint,
                CompletedTaskCount = tasks.Count(task => task.Status == "done"),
                DueTodayCount = todayTasks.Count(task => task.Status != "done"),
                OverdueTaskCount = tasks.Count(task => task.Status != "done" && LocalDueDate(task) < today),
                SprintTaskCount = sprintTasks.Length,
                SprintCompletedTaskCount = sprintTasks.Count(task => task.Status == "done")
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
