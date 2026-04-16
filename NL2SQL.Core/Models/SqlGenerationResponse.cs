namespace NL2SQL.Core.Models;

/// <summary>
/// Represents the response from SQL generation.
/// </summary>
public class SqlGenerationResponse
{
    /// <summary>
    /// The generated SQL query string.
    /// </summary>
    public string Sql { get; set; } = string.Empty;

    /// <summary>
    /// Confidence score between 0.0 and 1.0 indicating the quality of the generated SQL.
    /// </summary>
    public double Confidence { get; set; }

    /// <summary>
    /// List of context entries used during SQL generation.
    /// </summary>
    public List<string> UsedContext { get; set; } = new();

    /// <summary>
    /// Optional explanation of the generated SQL in natural language.
    /// </summary>
    public string? Explanation { get; set; }

    /// <summary>
    /// Warnings about the generated SQL (e.g., performance concerns, missing context).
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Indicates whether the generation was successful.
    /// </summary>
    public bool IsSuccess { get; set; } = true;

    /// <summary>
    /// Error message if generation failed.
    /// </summary>
    public string? ErrorMessage { get; set; }
}
