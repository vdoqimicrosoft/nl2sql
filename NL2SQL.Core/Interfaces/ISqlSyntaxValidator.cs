namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for PostgreSQL-specific syntax validation.
/// </summary>
public interface ISqlSyntaxValidator
{
    /// <summary>
    /// Validates PostgreSQL syntax for a given SQL query.
    /// </summary>
    /// <param name="sql">The SQL query to validate.</param>
    /// <returns>A validation result containing validity status and any error messages.</returns>
    SyntaxValidationResult ValidateSyntax(string sql);
}

/// <summary>
/// Represents the result of a syntax validation check.
/// </summary>
public class SyntaxValidationResult
{
    /// <summary>
    /// Whether the SQL syntax is valid.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Error message if validation failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Line number where the error occurred (if applicable).
    /// </summary>
    public int? LineNumber { get; set; }

    /// <summary>
    /// Column number where the error occurred (if applicable).
    /// </summary>
    public int? ColumnNumber { get; set; }
}
