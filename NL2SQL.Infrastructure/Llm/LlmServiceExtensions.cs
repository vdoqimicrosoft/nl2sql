using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NL2SQL.Infrastructure.Configuration;

namespace NL2SQL.Infrastructure.Llm;

/// <summary>
/// Extension methods for registering LLM services into a
/// <see cref="IServiceCollection"/> using dependency injection.
/// </summary>
public static class LlmServiceExtensions
{
    /// <summary>
    /// Registers all LLM infrastructure services with the service collection.
    /// Settings are loaded from the <c>LlmSettings</c> configuration section
    /// (or environment variables <c>ANTHROPIC_URL</c>, <c>ANTHROPIC_API_KEY</c>,
    /// <c>ANTHROPIC_MODEL</c>).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddAnthropicLlm(this IServiceCollection services)
    {
        // Register configuration as a singleton
        services.AddSingleton<LlmSettings>(sp =>
        {
            var section = sp.GetService<IConfiguration>()
                         ?.GetSection("Llm");
            var settings = new LlmSettings
            {
                ApiKey         = section?["ApiKey"]         ?? string.Empty,
                Url            = section?["Url"]             ?? "https://api.anthropic.com/v1/messages",
                Model          = section?["Model"]          ?? "claude-sonnet-4-20250514",
                TimeoutSeconds = int.TryParse(section?["TimeoutSeconds"], out var ts) ? ts : 30,
                Temperature    = double.TryParse(section?["Temperature"], out var t) ? t : 0.3,
                MaxTokens      = int.TryParse(section?["MaxTokens"], out var mt) ? mt : 4096,
            };

            // Environment-variable overrides (take highest precedence)
            if (string.IsNullOrWhiteSpace(settings.ApiKey))
                settings.ApiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? string.Empty;
            if (string.IsNullOrWhiteSpace(settings.Url) || settings.Url == "https://api.anthropic.com/v1/messages")
                settings.Url = Environment.GetEnvironmentVariable("ANTHROPIC_URL")
                               ?? "https://api.anthropic.com/v1/messages";
            if (string.IsNullOrWhiteSpace(settings.Model))
                settings.Model = Environment.GetEnvironmentVariable("ANTHROPIC_MODEL")
                                 ?? "claude-sonnet-4-20250514";

            return settings;
        });

        // Retry policy factory (scoped or singleton — stateless)
        services.AddSingleton<RetryPolicyFactory>();

        // Low-level HTTP client
        services.AddSingleton<AnthropicHttpClient>();

        // Token counter utility
        services.AddSingleton<TokenCounter>();

        // Main LLM service interface/implementation
        services.AddScoped<ILLMService, LlmService>();

        return services;
    }

    /// <summary>
    /// Convenience overload that accepts an <see cref="Action{LlmSettings}"/>
    /// delegate for programmatic configuration without requiring a config file.
    /// Environment variables still take precedence when set.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Action that configures <see cref="LlmSettings"/>.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddAnthropicLlm(
        this IServiceCollection services,
        Action<LlmSettings> configure)
    {
        services.AddSingleton<LlmSettings>(sp =>
        {
            var settings = new LlmSettings();
            configure(settings);

            // Environment variables always override programmatic values
            var envUrl = Environment.GetEnvironmentVariable("ANTHROPIC_URL");
            var envKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
            var envModel = Environment.GetEnvironmentVariable("ANTHROPIC_MODEL");

            if (!string.IsNullOrWhiteSpace(envUrl)) settings.Url = envUrl;
            if (!string.IsNullOrWhiteSpace(envKey)) settings.ApiKey = envKey;
            if (!string.IsNullOrWhiteSpace(envModel)) settings.Model = envModel;

            return settings;
        });

        services.AddSingleton<RetryPolicyFactory>();
        services.AddSingleton<AnthropicHttpClient>();
        services.AddSingleton<TokenCounter>();
        services.AddScoped<ILLMService, LlmService>();

        return services;
    }
}
