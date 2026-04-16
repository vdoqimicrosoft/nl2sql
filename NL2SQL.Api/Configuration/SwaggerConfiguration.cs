using System.Reflection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace NL2SQL.Api.Configuration;

/// <summary>
/// Configures Swagger/OpenAPI documentation (API-009).
/// Adds XML comments and standard response codes for all NL2SQL endpoints.
/// </summary>
public static class SwaggerConfiguration
{
    /// <summary>
    /// Adds Swagger services with XML documentation support and request/response examples (API-009, API-010).
    /// </summary>
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            // Use XML comments for richer documentation.
            string xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            string xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
            if (File.Exists(xmlPath))
                options.IncludeXmlComments(xmlPath);

            // Security definition for API key auth (future).
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme.",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });

            // Custom operation filter to add standard response codes.
            options.OperationFilter<StandardResponsesOperationFilter>();
        });

        return services;
    }

    /// <summary>
    /// Configures the Swagger UI middleware (API-009).
    /// </summary>
    public static IApplicationBuilder UseSwaggerDocumentation(this IApplicationBuilder app)
    {
        app.UseSwagger();

        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "NL2SQL API v1");
            options.ConfigObject.DisplayRequestDuration = true;
            options.ConfigObject.TryItOutEnabled = true;
            options.DocumentTitle = "NL2SQL API Documentation";
            options.RoutePrefix = "swagger";
        });

        return app;
    }
}

/// <summary>
/// Adds standard error responses (400, 401, 404, 500) to every operation in Swagger (API-010).
/// </summary>
public sealed class StandardResponsesOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(operation);

        operation.Responses.TryAdd("400", new OpenApiResponse
        {
            Description = "Bad Request — Invalid input or validation error."
        });

        operation.Responses.TryAdd("401", new OpenApiResponse
        {
            Description = "Unauthorized — Authentication required."
        });

        operation.Responses.TryAdd("404", new OpenApiResponse
        {
            Description = "Not Found — Resource does not exist."
        });

        operation.Responses.TryAdd("500", new OpenApiResponse
        {
            Description = "Internal Server Error — Unexpected error occurred."
        });
    }
}
