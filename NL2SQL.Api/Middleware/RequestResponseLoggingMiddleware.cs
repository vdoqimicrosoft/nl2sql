using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Extensions;

namespace NL2SQL.Api.Middleware;

/// <summary>
/// Logs all incoming HTTP requests and outgoing responses with timing and size information.
/// Logs are written to the configured Serilog sink (file, Seq, or console).
/// </summary>
public sealed class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    // Paths to exclude from detailed logging (health checks, swagger).
    private static readonly HashSet<string> ExcludedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/health",
        "/api/health/live",
        "/api/health/ready",
        "/swagger",
        "/favicon.ico"
    };

    // Paths to exclude body logging (large payloads or sensitive data).
    private static readonly HashSet<string> ExcludedBodyPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/swagger"
    };

    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip detailed logging for excluded paths.
        if (ExcludedPaths.Contains(context.Request.Path.Value ?? string.Empty))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var requestId = context.TraceIdentifier;
        string? requestBody = null;

        try
        {
            // Capture request body (buffered).
            context.Request.EnableBuffering();
            requestBody = await CaptureRequestBodyAsync(context.Request);

            // Log incoming request.
            _logger.LogInformation(
                "HTTP {Method} {Path}{QueryString} started [RequestId={RequestId}]",
                context.Request.Method,
                context.Request.Path,
                context.Request.QueryString,
                requestId);

            if (!string.IsNullOrEmpty(requestBody) && !IsExcludedBodyPath(context.Request.Path))
            {
                _logger.LogDebug("Request body [{RequestId}]: {Body}", requestId, requestBody);
            }

            // Invoke the next middleware.
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            var logLevel = context.Response.StatusCode >= 500
                ? LogLevel.Error
                : context.Response.StatusCode >= 400
                    ? LogLevel.Warning
                    : LogLevel.Information;

            _logger.Log(logLevel,
                "HTTP {Method} {Path} {StatusCode} completed in {ElapsedMs}ms [RequestId={RequestId}]",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                requestId);
        }
    }

    private static async Task<string?> CaptureRequestBodyAsync(HttpRequest request)
    {
        if (request.ContentLength == null || request.ContentLength == 0)
            return null;

        if (request.ContentLength > 1024 * 100) // Skip bodies > 100 KB.
            return "[Body too large to log]";

        request.Body.Position = 0;
        using var reader = new StreamReader(request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        string body = await reader.ReadToEndAsync();
        request.Body.Position = 0;

        return body;
    }

    private static bool IsExcludedBodyPath(PathString path)
    {
        foreach (var excluded in ExcludedBodyPaths)
        {
            if (path.StartsWithSegments(excluded, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}

/// <summary>
/// Extension methods for registering the request/response logging middleware.
/// </summary>
public static class RequestResponseLoggingMiddlewareExtensions
{
    /// <summary>
    /// Adds the request/response logging middleware to the pipeline.
    /// </summary>
    public static IApplicationBuilder UseRequestResponseLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RequestResponseLoggingMiddleware>();
    }
}
