using System.Data;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// DB-001: Factory abstraction for creating database connections.
/// </summary>
public interface IDbConnectionFactory
{
    /// <summary>
    /// Creates and returns a new open database connection.
    /// </summary>
    /// <returns>An open <see cref="IDbConnection"/> instance.</returns>
    IDbConnection CreateConnection();

    /// <summary>
    /// Creates and returns a new open database connection asynchronously.
    /// </summary>
    /// <returns>A task that yields an open <see cref="IDbConnection"/> instance.</returns>
    Task<IDbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Performs a health check by opening a connection and running a lightweight query.
    /// </summary>
    /// <returns>A task yielding <c>true</c> when the connection is healthy.</returns>
    Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default);
}
