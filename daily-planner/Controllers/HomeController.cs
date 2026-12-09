using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Diagnostics;

namespace daily_planner.Controllers
{
    public class HomeController : Controller
    {
        private readonly TaskRepository _taskRepository;
        private readonly SprintRepository _sprintRepository;
        private readonly UserClock _clock;

        public HomeController(TaskRepository taskRepository, SprintRepository sprintRepository, UserClock clock)
        {
            _taskRepository = taskRepository;
            _sprintRepository = sprintRepository;
            _clock = clock;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var tasks = await _taskRepository.GetAllAsync(cancellationToken);
            var sprint = await _sprintRepository.GetActiveAsync(cancellationToken);
            var sprints = await _sprintRepository.GetAllAsync(cancellationToken);
            var today = _clock.Today;
            var nowUtc = DateTimeOffset.UtcNow;

            DateOnly? LocalDueDate(TaskItem task) => task.DueAt is null
                ? null
                : _clock.LocalDate(task.DueAt.Value);

            var todayTasks = tasks
                .Where(task => LocalDueDate(task) == today)
                .OrderBy(task => task.DueAt)
                .ToList();

            var upcomingTasks = tasks
                .Where(task => task.Status != "done" && task.DueAt >= nowUtc)
                .OrderBy(task => task.DueAt)
                .Take(4)
                .ToList();

            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
            var monthEnd = monthStart.AddDays(daysInMonth - 1);
            var calendarSprints = sprints
                .Where(item => item.StartDate <= monthEnd && item.EndDate >= monthStart)
                .OrderBy(item => item.StartDate)
                .ToArray();
            var calendarDays = Enumerable.Range(1, daysInMonth)
                .Select(day =>
                {
                    var date = new DateOnly(today.Year, today.Month, day);
                    var taskCount = tasks.Count(task => LocalDueDate(task) == date);
                    var sprintNames = calendarSprints
                        .Where(item => item.StartDate <= date && item.EndDate >= date)
                        .Select(item => item.Name)
                        .ToArray();
                    return new CalendarDayViewModel(day, taskCount, date == today, sprintNames);
                })
                .ToList();

            var sprintTasks = sprint is null
                ? Array.Empty<TaskItem>()
                : tasks.Where(task => task.SprintId == sprint.Id).ToArray();
            var weekStart = today.AddDays(-((int)today.DayOfWeek + 6) % 7);
            var weekCompletedCounts = Enumerable.Range(0, 7)
                .Select(offset => tasks.Count(task => task.Status == "done" && LocalDueDate(task) == weekStart.AddDays(offset)))
                .ToArray();

            var model = new DashboardViewModel
            {
                Today = today,
                TodayLabel = today.ToDateTime(TimeOnly.MinValue).ToString("dddd, d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("ru-RU")),
                ZoneName = _clock.ZoneName,
                TodayTasks = todayTasks,
                UpcomingTasks = upcomingTasks,
                CalendarDays = calendarDays,
                CalendarSprints = calendarSprints,
                CalendarLeadingDays = ((int)monthStart.DayOfWeek + 6) % 7,
                ActiveSprint = sprint,
                CompletedTaskCount = tasks.Count(task => task.Status == "done"),
                DueTodayCount = todayTasks.Count(task => task.Status != "done" && task.DueAt >= nowUtc),
                OverdueTaskCount = tasks.Count(task => task.Status != "done" && task.DueAt < nowUtc),
                SprintTaskCount = sprintTasks.Length,
                SprintCompletedTaskCount = sprintTasks.Count(task => task.Status == "done"),
                WeekCompletedCounts = weekCompletedCounts
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [AllowAnonymous]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
