using Microsoft.AspNetCore.Mvc.Filters;

namespace EcommerceApi.Filters;

/// <summary>Logs which action is about to run (with its arguments) and what it returned.</summary>
public class ActionLoggingFilter(ILogger<ActionLoggingFilter> logger) : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var args = string.Join(", ", context.ActionArguments.Select(a => $"{a.Key}={a.Value}"));
        logger.LogInformation("Executing {Action}({Args})", context.ActionDescriptor.DisplayName, args);
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
        var result = context.Result?.GetType().Name ?? "no result";
        logger.LogInformation("Executed {Action} -> {Result}", context.ActionDescriptor.DisplayName, result);
    }
}
