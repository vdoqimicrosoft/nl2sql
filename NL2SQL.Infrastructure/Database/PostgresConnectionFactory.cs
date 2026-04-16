using System.Data;
using Npgsql;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// DB-002/DB-003/DB-004/DB-005: PostgreSQL connection factory that reads connection
/// parameters from environment variables and exposes connection-pool and health-check
/// capabilities.
/// </summary>
public class PostgresConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    /// <summary>
    /// Initialises a new <see cref="PostgresConnectionFactory"/>.
    /// </summary>
    /// <param name="settings">Validated database configuration.</param>
    public PostgresConnectionFactory(DatabaseSettings settings)
    {
        if (settings is null) throw new ArgumentNullException(nameof(settings));
        _connectionString = BuildConnectionString(settings);
    }

    /// <inheritdoc />
    public IDbConnection CreateConnection()
    {
        var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        return conn;
    }

    /// <inheritdoc />
    public async Task<IDbConnection> CreateConnectionAsync(CancellationToken cancellationToken = default)
    {
        var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        return conn;
    }

    /// <inheritdoc />
    public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync(cancellationToken);
            await using var cmd = new NpgsqlCommand("SELECT 1", conn);
            await cmd.ExecuteScalarAsync(cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Builds a PostgreSQL Npgsql connection string from <paramref name="settings"/>.
    /// Credentials are sourced from environment variables when the corresponding key is set;
    /// otherwise <paramref name="settings"/> values are used as fallbacks.
    /// </summary>
    private static string BuildConnectionString(DatabaseSettings settings)
    {
        var host     = Environment.GetEnvironmentVariable("POSTGRES_HOST")     ?? settings.Host;
        var db       = Environment.GetEnvironmentVariable("POSTGRES_DB")       ?? settings.Database;
        var user     = Environment.GetEnvironmentVariable("POSTGRES_USER")     ?? settings.Username;
        var password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? settings.Password;
        var port     = settings.Port;
        var maxPool  = settings.MaxPoolSize;

        return new NpgsqlConnectionStringBuilder
        {
            Host           = host,
            Database       = db,
            Username       = user,
            Password       = password,
            Port           = port,
            MaxPoolSize    = maxPool,
            Pooling        = true,
            Timeout        = settings.Timeout,
            CommandTimeout = settings.Timeout,
        }.ToString();
    }
}
