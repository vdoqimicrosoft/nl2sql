using Microsoft.Extensions.DependencyInjection;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// Extension methods for registering all database infrastructure services with
/// a <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all NL2SQL infrastructure services using the provided configuration
    /// sections.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="databaseSettings">Database connection settings.</param>
    /// <param name="securitySettings">SQL security settings.</param>
    /// <returns>The same <paramref name="services"/> instance (for chaining).</returns>
    public static IServiceCollection AddNl2SqlInfrastructure(
        this IServiceCollection services,
        DatabaseSettings databaseSettings,
        SecuritySettings securitySettings)
    {
        if (databaseSettings is null) throw new ArgumentNullException(nameof(databaseSettings));
        if (securitySettings is null) throw new ArgumentNullException(nameof(securitySettings));

        services.AddSingleton(databaseSettings);
        services.AddSingleton(securitySettings);

        // DB-001 / DB-002 / DB-003 / DB-004 / DB-005
        services.AddSingleton<IDbConnectionFactory, PostgresConnectionFactory>();

        // DB-006 / DB-007 / DB-008 / DB-009 / DB-010 / DB-011
        services.AddSingleton<ISqlExecutor, QueryExecutor>();

        // SEC-001 / SEC-002 / SEC-003 / SEC-004 / SEC-005
        services.AddSingleton<ISqlValidator, SqlValidator>();

        // SEC-008
        services.AddSingleton<ISqlAuditLogger, SqlAuditLogger>();

        // SEC-009
        services.AddSingleton<IRateLimiter, SlidingWindowRateLimiter>();

        // SEC-010
        services.AddSingleton<ISensitiveDataFilter, SensitiveDataFilter>();

        return services;
    }
}
