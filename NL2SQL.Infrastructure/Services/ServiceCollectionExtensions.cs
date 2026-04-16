using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Services;
using NL2SQL.Infrastructure.Rag;

namespace NL2SQL.Core.Services;

/// <summary>
/// Extension methods for registering SQL generation services with the DI container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all SQL generation core services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddSqlGenerationCore(this IServiceCollection services)
    {
        // Register core infrastructure services
        services.AddSingleton<ISqlParser, SqlParser>();
        services.AddSingleton<ISqlFormatter, SqlFormatter>();
        services.AddSingleton<ISqlSyntaxValidator, PostgreSqlSyntaxValidator>();
        services.AddSingleton<IConfidenceEvaluator, ConfidenceEvaluator>();
        services.AddSingleton<IGenerationLogger, GenerationLogger>();
        services.AddSingleton<IAbTestPromptProvider, AbTestPromptProvider>();
        services.AddSingleton<IFallbackHandler, FallbackHandler>();

        // Register LLM-dependent services (rule-based, no LLM needed)
        services.AddScoped<IIntentClassifier, IntentClassifier>();

        return services;
    }

    /// <summary>
    /// Registers the SQL generator and its full dependency chain with LLM integration.
    /// </summary>
    /// <remarks>
    /// This overload resolves <see cref="NL2SQL.Infrastructure.Rag.RagContextBuilder"/> via DI
    /// and wraps it with <see cref="RagContextBuilderAdapter"/>.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddSqlGenerator(this IServiceCollection services)
    {
        services.AddSqlGenerationCore();

        // Register the RAG context builder adapter with factory
        services.AddSingleton<IRagContextBuilder>(sp =>
            new RagContextBuilderAdapter(
                () => new RagContextBuilder(sp.GetRequiredService<ITrainingDataRepository>()),
                sp.GetRequiredService<ILogger<RagContextBuilderAdapter>>()));

        // Register the SQL generator and variant generator
        services.AddScoped<ISqlGenerator, SqlGenerator>();
        services.AddScoped<ISqlVariantGenerator, SqlVariantGenerator>();

        return services;
    }

    /// <summary>
    /// Registers the SQL generator with a custom <see cref="RagContextBuilder"/> factory.
    /// Use this overload when you need to configure the builder with specific options.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="ragBuilderFactory">Factory that creates a <see cref="RagContextBuilder"/> instance.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddSqlGenerator(
        this IServiceCollection services,
        Func<RagContextBuilder> ragBuilderFactory)
    {
        services.AddSqlGenerationCore();

        // Register the RAG context builder adapter with custom factory
        services.AddSingleton<IRagContextBuilder>(sp =>
            new RagContextBuilderAdapter(
                ragBuilderFactory,
                sp.GetRequiredService<ILogger<RagContextBuilderAdapter>>()));

        // Register the SQL generator and variant generator
        services.AddScoped<ISqlGenerator, SqlGenerator>();
        services.AddScoped<ISqlVariantGenerator, SqlVariantGenerator>();

        return services;
    }
}
