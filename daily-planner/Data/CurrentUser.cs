using System.Security.Claims;

namespace daily_planner.Data;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor)
{
    public int Id => int.TryParse(httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id
        : throw new UnauthorizedAccessException("Для доступа к данным необходимо войти в аккаунт.");
}
