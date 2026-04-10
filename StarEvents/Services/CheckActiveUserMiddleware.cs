using Microsoft.AspNetCore.Identity;
using StarEvents.Models;

public class CheckActiveUserMiddleware
{
    private readonly RequestDelegate _next;

    public CheckActiveUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, UserManager<Users> userManager, SignInManager<Users> signInManager)
    {
        if (context.User.Identity?.IsAuthenticated ?? false)
        {
            var user = await userManager.GetUserAsync(context.User);

            if (user != null && !user.IsActive)
            {
                // Log the user out immediately
                await signInManager.SignOutAsync();

                // Redirect to login page with message
                context.Response.Redirect("/Account/Login?deactivated=true");
                return;
            }
        }

        await _next(context);
    }
}
