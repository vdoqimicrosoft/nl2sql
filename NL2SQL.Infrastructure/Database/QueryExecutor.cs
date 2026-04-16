using System.Data;

using Dapper;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// DB-007/DB-008/DB-009/DB-010/DB-011: SQL query executor backed by Dapper.
/// Enforces result-size limits, pagination, and per-command timeouts.
/// </summary>
public class QueryExecutor : ISqlExecutor
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly SecuritySettings _securitySettings;

    /// <summary>
    /// Initialises a new <see cref="QueryExecutor"/>.
    /// </summary>
    /// <param name="connectionFactory">Source of database connections.</param>
    /// <param name="securitySettings">Security and result-size policy.</param>
    public QueryExecutor(IDbConnectionFactory connectionFactory, SecuritySettings securitySettings)
    {
        if (connectionFactory is null) throw new ArgumentNullException(nameof(connectionFactory));
        if (securitySettings is null) throw new ArgumentNullException(nameof(securitySettings));
        _connectionFactory  = connectionFactory;
        _securitySettings  = securitySettings;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<dynamic>> ExecuteQueryAsync(string sql, CancellationToken cancellationToken = default)
    {
        return await ExecuteQueryAsync(sql, _securitySettings.MaxResultRows, 0, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<dynamic>> ExecuteQueryAsync(
        string sql,
        int limit,
        int offset,
        CancellationToken cancellationToken = default)
    {
        if (sql is null) throw new ArgumentNullException(nameof(sql));

        // Enforce the hard upper bound
        var effectiveLimit = Math.Min(limit, _securitySettings.MaxResultRows);

        // Append LIMIT / OFFSET if not already present
        var sanitisedSql = InjectLimitAndOffset(sql.Trim(), effectiveLimit, offset);

        // IDbConnection implements IDisposable, not IAsyncDisposable
        var conn = await _connectionFactory.CreateConnectionAsync(cancellationToken);
        using (conn)
        {
            var rows = await Dapper.SqlMapper.QueryAsync(conn, new CommandDefinition(
                sanitisedSql,
                commandType: CommandType.Text,
                commandTimeout: _securitySettings.Timeout,
                cancellationToken: cancellationToken));
            return rows;
        }
    }

    /// <inheritdoc />
    public async Task<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var conn = await _connectionFactory.CreateConnectionAsync(cancellationToken);
        return conn.BeginTransaction();
    }

    /// <summary>
    /// Injects a LIMIT/OFFSET clause into a SELECT statement that does not already
    /// contain one, preventing accidental result-set explosions.
    /// </summary>
    private static string InjectLimitAndOffset(string sql, int limit, int offset)
    {
        // Remove trailing semicolon if present to avoid syntax errors when appending
        if (sql.EndsWith(';'))
            sql = sql[..^1];

        // Detect whether the query already has a LIMIT clause
        var upper = sql.ToUpperInvariant();
        if (upper.Contains(" LIMIT "))
            return sql; // User-specified LIMIT wins

        var suffix = offset > 0
            ? $" LIMIT {limit} OFFSET {offset}"
            : $" LIMIT {limit}";

        // Simple heuristic: inject before an ORDER BY / GROUP BY / HAVING / FOR / LOCK
        var keywordPos = -1;
        foreach (var kw in new[] { " ORDER BY ", " GROUP BY ", " HAVING ", " FOR ", " LOCK " })
        {
            var idx = upper.IndexOf(kw, StringComparison.Ordinal);
            if (idx >= 0 && (keywordPos < 0 || idx < keywordPos))
                keywordPos = idx;
        }

        if (keywordPos >= 0)
            return sql.Insert(keywordPos, suffix);
        else
            return sql + suffix;
    }
}
