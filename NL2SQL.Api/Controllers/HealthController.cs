using Microsoft.AspNetCore.Mvc;

namespace NL2SQL.Api.Controllers;

/// <summary>
/// Health check endpoint for load balancers and monitoring systems (API-006).
/// </summary>
[ApiController]
[Route("api/health")]
[Produces("application/json")]
public sealed class HealthController : ControllerBase
{
    private readonly ILogger<HealthController> _logger;

    public HealthController(ILogger<HealthController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Returns the current health status of the API (API-006).
    /// </summary>
    /// <returns>Health status with component details.</returns>
    /// <response code="200">API is healthy.</response>
    /// <response code="503">API is unhealthy.</response>
    [HttpGet]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status503ServiceUnavailable)]
    public IActionResult GetHealth()
    {
        var response = new HealthResponse
        {
            Status = "Healthy",
            Timestamp = DateTime.UtcNow,
            Version = GetType().Assembly.GetName().Version?.ToString() ?? "1.0.0",
            Components = new Dictionary<string, ComponentHealth>
            {
                ["api"] = new ComponentHealth { Status = "Healthy", LatencyMs = 0 },
                ["input_filter"] = new ComponentHealth { Status = "Healthy", LatencyMs = 0 },
                ["nl2sql_service"] = new ComponentHealth { Status = "Healthy", LatencyMs = 0 },
                ["schema_service"] = new ComponentHealth { Status = "Healthy", LatencyMs = 0 },
                ["training_service"] = new ComponentHealth { Status = "Healthy", LatencyMs = 0 }
            }
        };

        // Check if any component is unhealthy (extend with real checks).
        bool isHealthy = response.Components.Values.All(c => c.Status == "Healthy");

        if (!isHealthy)
            response.Status = "Unhealthy";

        return isHealthy ? Ok(response) : StatusCode(503, response);
    }

    /// <summary>
    /// Returns a simple liveness check (suitable for Kubernetes liveness probes).
    /// </summary>
    /// <response code="200">Always returns 200 OK when the process is running.</response>
    [HttpGet("live")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetLiveness()
    {
        return Ok(new { status = "alive", timestamp = DateTime.UtcNow });
    }

    /// <summary>
    /// Returns a readiness check (suitable for Kubernetes readiness probes).
    /// Extends with actual dependency checks (database, LLM service, etc.).
    /// </summary>
    /// <response code="200">Service is ready to accept traffic.</response>
    [HttpGet("ready")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status503ServiceUnavailable)]
    public IActionResult GetReadiness()
    {
        // TODO: Add real dependency checks before returning 200.
        return Ok(new { status = "ready", timestamp = DateTime.UtcNow });
    }
}

/// <summary>
/// Health check response payload.
/// </summary>
public sealed class HealthResponse
{
    public string Status { get; set; } = "Unknown";
    public DateTime Timestamp { get; set; }
    public string Version { get; set; } = "1.0.0";
    public Dictionary<string, ComponentHealth> Components { get; set; } = new();
}

/// <summary>
/// Health status for a single component or dependency.
/// </summary>
public sealed class ComponentHealth
{
    public string Status { get; set; } = "Unknown";
    public long LatencyMs { get; set; }
    public string? Detail { get; set; }
}
