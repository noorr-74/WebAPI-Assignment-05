using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Filters;

/// <summary>Turns unhandled exceptions into ProblemDetails responses instead of raw 500 pages.</summary>
public class ExceptionHandlingFilter(ILogger<ExceptionHandlingFilter> logger, IHostEnvironment env) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        logger.LogError(context.Exception, "Unhandled exception in {Action}", context.ActionDescriptor.DisplayName);

        var problem = context.Exception switch
        {
            DbUpdateException => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The change conflicts with existing data.",
            },
            KeyNotFoundException => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "The requested item was not found.",
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
            }
        };

        // Only expose details while developing.
        if (env.IsDevelopment())
            problem.Detail = context.Exception.Message;

        context.Result = new ObjectResult(problem) { StatusCode = problem.Status };
        context.ExceptionHandled = true;
    }
}
