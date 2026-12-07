using System.Security.Claims;
using daily_planner.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace daily_planner.Auth;

public sealed class AccountCookieEvents(UserRepository users) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var stampText = context.Principal?.FindFirstValue("security_stamp");
        if (!int.TryParse(idText, out var id) || !Guid.TryParse(stampText, out var stamp))
        {
            await RejectAsync(context);
            return;
        }

        var user = await users.GetByIdAsync(id, context.HttpContext.RequestAborted);
        if (user is null || user.SecurityStamp != stamp)
        {
            await RejectAsync(context);
        }
    }

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
