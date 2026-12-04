using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OS.Model;

namespace OS.WebApi.Infrastructure;

public sealed class RequireCurrentUserFilter(CurrentUserResolver resolver) : IAsyncActionFilter
{
    internal static readonly object CurrentUserKey = new();
    internal static readonly object UserContextKey = new();

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = await resolver.ResolveAsync(context.HttpContext.User, context.HttpContext.RequestAborted);
        if (user is null)
        {
            context.Result = new ForbidResult();
            return;
        }

        context.HttpContext.Items[CurrentUserKey] = user;
        context.HttpContext.Items[UserContextKey] = new UserContext(user.Id, user.Rola);

        await next();
    }
}
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireCurrentUserAttribute()
    : ServiceFilterAttribute(typeof(RequireCurrentUserFilter));

public static class CurrentUserHttpContextExtensions
{
    public static UserContext GetRequiredUserContext(this HttpContext context) =>
        context.Items.TryGetValue(RequireCurrentUserFilter.UserContextKey, out var value)
        && value is UserContext userContext
            ? userContext
            : throw new InvalidOperationException(
                $"UserContext was not resolved. Ensure [{nameof(RequireCurrentUserAttribute)}] is applied.");

    public static Grzybiarz GetRequiredCurrentUser(this HttpContext context) =>
        context.Items.TryGetValue(RequireCurrentUserFilter.CurrentUserKey, out var value)
        && value is Grzybiarz user
            ? user
            : throw new InvalidOperationException(
                $"Current user was not resolved. Ensure [{nameof(RequireCurrentUserAttribute)}] is applied.");
}
