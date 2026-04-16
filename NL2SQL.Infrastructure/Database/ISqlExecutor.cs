using System.Data;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// DB-006: Interface for executing validated SQL queries.
/// </summary>
public interface ISqlExecutor
{
    /// <summary>
    /// Executes a SELECT query and returns the result rows as a collection of dynamic objects.
    /// </summary>
    /// <param name="sql">The validated SELECT statement to execute.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task yielding an enumerable of result rows.</returns>
    Task<IEnumerable<dynamic>> ExecuteQueryAsync(string sql, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a SELECT query with pagination.
    /// </summary>
    /// <param name="sql">The validated SELECT statement to execute.</param>
    /// <param name="limit">Maximum rows to return.</param>
    /// <param name="offset">Number of rows to skip.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task yielding an enumerable of result rows.</returns>
    Task<IEnumerable<dynamic>> ExecuteQueryAsync(string sql, int limit, int offset, CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins a new database transaction.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task yielding an <see cref="IDbTransaction"/>.</returns>
    Task<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
