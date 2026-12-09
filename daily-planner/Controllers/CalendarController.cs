using System.Globalization;
using daily_planner.Data;
using daily_planner.Models;
using Microsoft.AspNetCore.Mvc;

namespace daily_planner.Controllers;

public sealed class CalendarController(TaskRepository taskRepository, SprintRepository sprintRepository, UserClock clock) : Controller
{
    private static readonly CultureInfo RussianCulture = CultureInfo.GetCultureInfo("ru-RU");

    public async Task<IActionResult> Index(int? year, int? month, int? day, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        if (year is < 1 or > 9998 || month is < 1 or > 12)
        {
            return BadRequest();
        }

        var monthStart = year.HasValue && month.HasValue
            ? new DateOnly(year.Value, month.Value, 1)
            : new DateOnly(today.Year, today.Month, 1);
        var daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
        var selectedDate = day is >= 1 && day <= daysInMonth
            ? new DateOnly(monthStart.Year, monthStart.Month, day.Value)
            : (monthStart.Year == today.Year && monthStart.Month == today.Month ? today : monthStart);

        var tasks = await taskRepository.GetAllAsync(cancellationToken);
        var sprints = await sprintRepository.GetAllAsync(cancellationToken);
        var nowUtc = DateTimeOffset.UtcNow;
        DateOnly? LocalDueDate(TaskItem task) => task.DueAt is null
            ? null
            : clock.LocalDate(task.DueAt.Value);

        var leadingDays = ((int)monthStart.DayOfWeek + 6) % 7;
        var totalCells = (int)Math.Ceiling((leadingDays + daysInMonth) / 7d) * 7;
        var calendarDays = Enumerable.Range(0, totalCells)
            .Select(index =>
            {
                var number = index - leadingDays + 1;
                if (number < 1 || number > daysInMonth)
                {
                    return new CalendarDayCellViewModel(null, 0, false, false, []);
                }

                var date = new DateOnly(monthStart.Year, monthStart.Month, number);
                return new CalendarDayCellViewModel(
                    date,
                    tasks.Count(task => LocalDueDate(task) == date),
                    date == today,
                    date == selectedDate,
                    sprints.Where(sprint => sprint.StartDate <= date && sprint.EndDate >= date)
                        .Select(sprint => sprint.Name).ToArray());
            })
            .ToList();

        var model = new CalendarPageViewModel
        {
            Today = today,
            SelectedDate = selectedDate,
            MonthStart = monthStart,
            MonthLabel = monthStart.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", RussianCulture),
            Days = calendarDays,
            ZoneName = clock.ZoneName,
            SelectedTasks = tasks.Where(task => LocalDueDate(task) == selectedDate).OrderBy(task => task.DueAt).ToArray(),
            UpcomingTasks = tasks
                .Where(task => task.Status != "done" && task.DueAt >= nowUtc)
                .OrderBy(task => task.DueAt)
                .Take(6)
                .ToArray(),
            PreviousMonth = monthStart.AddMonths(-1),
            NextMonth = monthStart.AddMonths(1)
        };

        return View(model);
    }
}
