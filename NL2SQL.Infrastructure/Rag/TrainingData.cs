namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Represents a single piece of training data used in the RAG knowledge base.
/// </summary>
public class TrainingData
{
    /// <summary>
    /// Unique identifier for this training data entry.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// The type of training data. Valid values are: "ddl", "sql", "doc".
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The main content (DDL statement, SQL query, or documentation text).
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// The natural language question associated with a SQL example (null for DDL and doc types).
    /// </summary>
    public string? Question { get; set; }

    /// <summary>
    /// Timestamp when this training data was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Represents a search result containing a matched training data entry and its similarity score.
/// </summary>
public class SearchResult
{
    /// <summary>
    /// The matched training data entry.
    /// </summary>
    public TrainingData Data { get; set; } = null!;

    /// <summary>
    /// Cosine similarity score between the query and this result (0.0 to 1.0).
    /// </summary>
    public double Similarity { get; set; }
}
