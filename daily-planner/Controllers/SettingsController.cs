using Microsoft.AspNetCore.Mvc;

namespace daily_planner.Controllers;

public sealed class SettingsController : Controller
{
    public IActionResult Index() => View();
}
