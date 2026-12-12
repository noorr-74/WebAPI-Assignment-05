using System.Diagnostics;

namespace EcommerceApi.Middleware;

/// <summary>One log line per request: method, path, status code and duration.</summary>
public class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();
            var id = context.Items[CorrelationIdMiddleware.HeaderName];
            logger.LogInformation("HTTP {Method} {Path} -> {Status} in {Elapsed} ms [{CorrelationId}]",
                context.Request.Method, context.Request.Path, context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds, id);
        }
    }
}
