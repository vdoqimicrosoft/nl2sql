namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// SEC-001: Result returned by <see cref="ISqlValidator.Validate(string)"/>.
/// </summary>
public class SqlValidationResult
{
    /// <summary>
    /// Indicates whether the SQL passed all validation checks.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Validation errors that caused the query to be rejected.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Non-fatal warnings about the query (e.g. missing LIMIT, very large offset).
    /// </summary>
    public List<string> Warnings { get; set; } = new();
}
