namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// PostgreSQL connection and pool configuration settings.
/// </summary>
public class DatabaseSettings
{
    /// <summary>
    /// Database server hostname or IP address.
    /// </summary>
    public string Host { get; set; } = "localhost";

    /// <summary>
    /// Target database name.
    /// </summary>
    public string Database { get; set; } = "nl2sql";

    /// <summary>
    /// Database username.
    /// </summary>
    public string Username { get; set; } = "postgres";

    /// <summary>
    /// Database password.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// PostgreSQL server port.
    /// </summary>
    public int Port { get; set; } = 5432;

    /// <summary>
    /// Maximum number of connections in the pool.
    /// </summary>
    public int MaxPoolSize { get; set; } = 20;

    /// <summary>
    /// Command execution timeout in seconds.
    /// </summary>
    public int Timeout { get; set; } = 30;
}
