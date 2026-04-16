namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for formatting SQL queries.
/// </summary>
public interface ISqlFormatter
{
    /// <summary>
    /// Formats a SQL query string for readability.
    /// </summary>
    /// <param name="sql">The raw SQL query.</param>
    /// <param name="uppercaseKeywords">Whether to uppercase SQL keywords (default: true).</param>
    /// <returns>The formatted SQL string.</returns>
    string Format(string sql, bool uppercaseKeywords = true);
}
