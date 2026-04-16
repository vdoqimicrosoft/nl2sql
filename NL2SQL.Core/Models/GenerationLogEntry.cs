namespace NL2SQL.Core.Models;

/// <summary>
/// Represents a log entry for SQL generation.
/// </summary>
public class GenerationLogEntry
{
    /// <summary>
    /// Unique identifier for this generation request.
    /// </summary>
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Timestamp of the generation request.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// The original user question.
    /// </summary>
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// The prompt sent to the LLM.
    /// </summary>
    public string Prompt { get; set; } = string.Empty;

    /// <summary>
    /// The raw response from the LLM.
    /// </summary>
    public string RawResponse { get; set; } = string.Empty;

    /// <summary>
    /// The extracted SQL from the response.
    /// </summary>
    public string? GeneratedSql { get; set; }

    /// <summary>
    /// Confidence score assigned to the generation.
    /// </summary>
    public double? Confidence { get; set; }

    /// <summary>
    /// Whether the generation succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message if generation failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Duration of the generation in milliseconds.
    /// </summary>
    public long DurationMs { get; set; }

    /// <summary>
    /// The prompt version used (for A/B testing).
    /// </summary>
    public string? PromptVersion { get; set; }

    /// <summary>
    /// Intent classification for the question.
    /// </summary>
    public IntentType? Intent { get; set; }
}
