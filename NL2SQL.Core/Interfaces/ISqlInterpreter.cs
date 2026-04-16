namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for interpreting and explaining generated SQL.
/// </summary>
public interface ISqlInterpreter
{
    /// <summary>
    /// Generates a natural language explanation for a SQL query.
    /// </summary>
    /// <param name="sql">The SQL query to explain.</param>
    /// <param name="question">The original user question for context.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A natural language explanation of what the SQL does.</returns>
    Task<string> ExplainAsync(string sql, string question, CancellationToken ct = default);

    /// <summary>
    /// Describes the intent/purpose of the SQL query in plain language.
    /// </summary>
    /// <param name="sql">The SQL query to describe.</param>
    /// <returns>A short description of the query's purpose.</returns>
    string DescribeIntent(string sql);
}
