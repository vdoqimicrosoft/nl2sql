namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// SQL security policy and rate-limiting settings.
/// </summary>
public class SecuritySettings
{
    /// <summary>
    /// List of table names that are permitted in queries.
    /// An empty list means all tables are allowed.
    /// </summary>
    public List<string> AllowedTables { get; set; } = new();

    /// <summary>
    /// List of column names that are permitted in queries.
    /// An empty list means all columns are allowed.
    /// </summary>
    public List<string> AllowedColumns { get; set; } = new();

    /// <summary>
    /// Maximum number of rows a query may return.
    /// </summary>
    public int MaxResultRows { get; set; } = 1000;

    /// <summary>
    /// Maximum number of queries a single client may execute per minute.
    /// </summary>
    public int RateLimitPerMinute { get; set; } = 60;

    /// <summary>
    /// Default query execution timeout in seconds.
    /// </summary>
    public int Timeout { get; set; } = 30;
}
