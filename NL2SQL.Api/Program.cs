using Microsoft.AspNetCore.Mvc;
using NL2SQL.Api.Configuration;
using NL2SQL.Api.Controllers;
using NL2SQL.Api.DTOs;
using NL2SQL.Api.Middleware;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Services;
using NL2SQL.Infrastructure.Database;
using NL2SQL.Infrastructure.Filters;
using NL2SQL.Infrastructure.Llm;
using NL2SQL.Infrastructure.Rag;
using Serilog;

// Configure Serilog early (before DI container is built).
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Starting NL2SQL API");

    var builder = WebApplication.CreateBuilder(args);

    // 1. Use Serilog as the logging provider.
    builder.Host.UseSerilog();

    // 2. Bind InputFilters configuration from appsettings.json.
    builder.Services.Configure<InputFilterOptions>(
        builder.Configuration.GetSection(InputFilterOptions.SectionName));

    // 3. Register input-filter pipeline (FLT-001 through FLT-010).
    builder.Services.AddInputFilters();

    // 4. Register infrastructure services: LLM, RAG, SQL generation, DB executor, SQL security.
    builder.Services.AddAnthropicLlm();
    builder.Services.AddRagServices();
    builder.Services.AddSqlGenerator();

    // Load database and security settings from config (or environment variables)
    var dbSettings = new DatabaseSettings();
    builder.Configuration.GetSection("Database").Bind(dbSettings);
    var secSettings = new SecuritySettings();
    builder.Configuration.GetSection("Security").Bind(secSettings);
    builder.Services.AddNl2SqlInfrastructure(dbSettings, secSettings);

    // 5. Register the real NL2SQL orchestration service.
    builder.Services.AddScoped<INl2SqlService, Nl2SqlService>();

    // 6. Register real application-layer services.
    builder.Services.AddSingleton<ISchemaService, SchemaService>();
    builder.Services.AddSingleton<ITrainingDataService, TrainingDataService>();

    // 7. Register controllers (with [ApiController] attribute).
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy =
                System.Text.Json.JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.DefaultIgnoreCondition =
                System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        });

    // 8. Configure API versioning.
    builder.Services.AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
    });

    // 9. Configure CORS (allow all for development; restrict in production).
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .WithExposedHeaders("TraceIdentifier");
        });

        options.AddPolicy("Production", policy =>
        {
            policy.SetIsOriginAllowed(_ => false)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
    });

    // 10. Configure Swagger / OpenAPI (API-009, API-010).
    builder.Services.AddSwaggerDocumentation();

    // 11. Register health checks.
    builder.Services.AddHealthChecks();

    // 12. Register global exception handler.
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // 13. Build the app.
    var app = builder.Build();

    // 14. Configure the HTTP pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwaggerDocumentation();
    }

    // Apply strict CORS policy in production.
    if (app.Environment.IsProduction())
        app.UseCors("Production");
    else
        app.UseCors();

    // Request/response logging middleware.
    app.UseRequestResponseLogging();

    // Routing and endpoints.
    app.UseRouting();

    // Map controllers.
    app.MapControllers();

    // Map health check endpoint.
    app.MapHealthChecks("/health");

    // 15. Run the application.
    Log.Information("NL2SQL API ready on {Urls}", string.Join(", ", app.Urls));
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>
/// Global exception handler that catches unhandled exceptions and returns
/// a structured <see cref="ApiError"/> response.
/// </summary>
public sealed class GlobalExceptionHandler : Microsoft.AspNetCore.Diagnostics.IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Unhandled exception [TraceId={TraceId}]", httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/json";

        var error = new ApiError
        {
            Message = "An unexpected error occurred.",
            Detail = exception.Message,
            TraceId = httpContext.TraceIdentifier
        };

        await httpContext.Response.WriteAsJsonAsync(error, cancellationToken);
        return true;
    }
}
