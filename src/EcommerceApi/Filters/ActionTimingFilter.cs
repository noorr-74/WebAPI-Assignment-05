using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EcommerceApi.Filters;

/// <summary>Measures how long the action takes and returns it in the X-Elapsed-Ms header.</summary>
public class ActionTimingFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var stopwatch = Stopwatch.StartNew();

        context.HttpContext.Response.OnStarting(() =>
        {
            context.HttpContext.Response.Headers["X-Elapsed-Ms"] = stopwatch.ElapsedMilliseconds.ToString();
            return Task.CompletedTask;
        });

        await next();
    }
}
