namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// SEC-001: Interface for validating SQL statements before execution.
/// </summary>
public interface ISqlValidator
{
    /// <summary>
    /// Validates a SQL statement against the configured security policy.
    /// </summary>
    /// <param name="sql">The raw SQL string to validate.</param>
    /// <returns>A <see cref="SqlValidationResult"/> describing the outcome.</returns>
    SqlValidationResult Validate(string sql);
}
