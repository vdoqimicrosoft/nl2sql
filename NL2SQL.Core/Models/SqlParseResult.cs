namespace NL2SQL.Core.Models;

/// <summary>
/// Represents the result of parsing a SQL query.
/// </summary>
public class SqlParseResult
{
    /// <summary>
    /// Table names extracted from the SQL.
    /// </summary>
    public List<string> TableNames { get; set; } = new();

    /// <summary>
    /// Column names extracted from the SQL.
    /// </summary>
    public List<string> ColumnNames { get; set; } = new();

    /// <summary>
    /// SQL keywords found in the query.
    /// </summary>
    public List<string> Keywords { get; set; } = new();

    /// <summary>
    /// Whether the SQL was successfully parsed.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Error message if parsing failed.
    /// </summary>
    public string? ErrorMessage { get; set; }
}
