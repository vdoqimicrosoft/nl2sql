using NL2SQL.Core.Models;

namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for parsing and analyzing SQL queries.
/// </summary>
public interface ISqlParser
{
    /// <summary>
    /// Parses a SQL query and extracts structural information.
    /// </summary>
    /// <param name="sql">The SQL query to parse.</param>
    /// <returns>A result containing extracted table names, column names, and keywords.</returns>
    SqlParseResult Parse(string sql);

    /// <summary>
    /// Validates that the SQL is a SELECT statement (no mutations).
    /// </summary>
    /// <param name="sql">The SQL query to validate.</param>
    /// <returns>True if the SQL is a safe SELECT statement.</returns>
    bool IsSelectOnly(string sql);
}
