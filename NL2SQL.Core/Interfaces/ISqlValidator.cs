namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for performing security-focused SQL validation
/// (DML whitelist, injection detection, table/column restrictions).
/// Note: This interface is implemented by NL2SQL.Infrastructure.Database.ISqlValidator.
/// </summary>
public interface ISqlSecurityValidator
{
    /// <summary>
    /// Validates a SQL query.
    /// </summary>
    /// <param name="sql">The SQL query to validate.</param>
    /// <returns>True if the SQL is valid; otherwise, false.</returns>
    bool Validate(string sql);

    /// <summary>
    /// Gets validation warnings for a SQL query.
    /// </summary>
    /// <param name="sql">The SQL query to check.</param>
    /// <returns>A list of warning messages.</returns>
    List<string> GetWarnings(string sql);
}
