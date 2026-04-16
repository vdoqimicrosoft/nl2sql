using Microsoft.Extensions.Logging;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// SEC-008: Audit-logger that records every SQL statement that is submitted for
/// execution, along with the validation result and a client identifier.
/// </summary>
public interface ISqlAuditLogger
{
    /// <summary>
    /// Logs a SQL execution event.
    /// </summary>
    /// <param name="sql">The SQL statement.</param>
    /// <param name="clientId">Identifier of the caller (e.g. IP address or user ID).</param>
    /// <param name="isValid">Whether the statement passed validation.</param>
    /// <param name="errors">Validation errors (if any).</param>
    /// <param name="durationMs">Execution duration in milliseconds.</param>
    void Log(string sql, string clientId, bool isValid, IReadOnlyList<string> errors, long durationMs);
}

/// <summary>
/// SEC-008: Default <see cref="ISqlAuditLogger"/> implementation backed by
/// <see cref="Microsoft.Extensions.Logging.ILogger"/>.
/// </summary>
public class SqlAuditLogger : ISqlAuditLogger
{
    private readonly ILogger<SqlAuditLogger> _logger;

    public SqlAuditLogger(ILogger<SqlAuditLogger> logger)
    {
        if (logger is null) throw new ArgumentNullException(nameof(logger));
        _logger = logger;
    }

    /// <inheritdoc />
    public void Log(string sql, string clientId, bool isValid, IReadOnlyList<string> errors, long durationMs)
    {
        if (isValid)
        {
            _logger.LogInformation(
                "[AUDIT] Client={ClientId} Duration={DurationMs}ms SQL={Sql}",
                clientId, durationMs, sql);
        }
        else
        {
            _logger.LogWarning(
                "[AUDIT] Client={ClientId} REJECTED SQL Errors={Errors} SQL={Sql}",
                clientId, string.Join("; ", errors), sql);
        }
    }
}
