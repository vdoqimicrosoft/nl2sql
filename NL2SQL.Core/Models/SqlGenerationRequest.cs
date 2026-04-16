namespace NL2SQL.Core.Models;

/// <summary>
/// Represents a request to generate SQL from natural language.
/// </summary>
public class SqlGenerationRequest
{
    /// <summary>
    /// The natural language question from the user.
    /// </summary>
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// Additional context such as DDL, table schema, or business context.
    /// </summary>
    public string? Context { get; set; }

    /// <summary>
    /// Optional conversation history for multi-turn dialogues.
    /// </summary>
    public List<ConversationMessage>? ConversationHistory { get; set; }
}
