using System.Diagnostics;
using ShipNDip.Domain.Common;

namespace ShipNDip.Web.Middleware;

/// <summary>
/// Catches any unhandled exception in the pipeline, logs it with a trace id, and shows a
/// friendly error page (or a JSON problem response for API/AJAX calls) instead of a crash.
/// </summary>
public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The browser closed the connection; nothing to report.
            logger.LogDebug("Request {Path} was cancelled by the client", context.Request.Path);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        var statusCode = exception switch
        {
            DomainException => StatusCodes.Status400BadRequest,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            UnauthorizedAccessException => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };

        if (statusCode >= 500)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}. TraceId: {TraceId}",
                context.Request.Method, context.Request.Path, traceId);
        else
            logger.LogWarning(exception, "Request failed with {StatusCode} for {Path}. TraceId: {TraceId}",
                statusCode, context.Request.Path, traceId);

        if (context.Response.HasStarted)
        {
            logger.LogWarning("The response has already started; the error page cannot be shown");
            throw exception;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;

        if (WantsJson(context.Request))
        {
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Something went wrong.",
                status = statusCode,
                traceId,
                detail = environment.IsDevelopment() ? exception.Message : null
            });
            return;
        }

        // Re-run the pipeline for the error page so it gets the normal layout.
        context.Items["TraceId"] = traceId;
        context.SetEndpoint(null);
        context.Request.RouteValues.Clear();
        context.Request.Path = $"/error/{statusCode}";
        context.Request.Method = HttpMethods.Get;
        await next(context);
    }

    private static bool WantsJson(HttpRequest request) =>
        request.Headers.Accept.Any(a => a?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true)
        || request.Headers.XRequestedWith == "XMLHttpRequest";
}
