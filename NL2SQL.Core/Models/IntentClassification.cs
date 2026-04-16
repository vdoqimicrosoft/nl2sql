namespace NL2SQL.Core.Models;

/// <summary>
/// Represents the classified intent of a user question.
/// </summary>
public class IntentClassification
{
    /// <summary>
    /// The primary intent type.
    /// </summary>
    public IntentType Intent { get; set; }

    /// <summary>
    /// Secondary/sub-intent if applicable.
    /// </summary>
    public IntentType? SubIntent { get; set; }

    /// <summary>
    /// Confidence score for the classification.
    /// </summary>
    public double Confidence { get; set; }

    /// <summary>
    /// Key entities extracted from the question.
    /// </summary>
    public List<string> Entities { get; set; } = new();
}

/// <summary>
/// Enumeration of supported SQL intent types.
/// </summary>
public enum IntentType
{
    Query,
    Aggregation,
    Filtering,
    Sorting,
    Grouping,
    Joining,
    Subquery,
    Complex,
    Unknown
}
