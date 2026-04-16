namespace NL2SQL.Core.Models;

/// <summary>
/// Represents a single message in a conversation history.
/// </summary>
public class ConversationMessage
{
    /// <summary>
    /// The role of the message sender: "user" or "assistant".
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// The content of the message.
    /// </summary>
    public string Content { get; set; } = string.Empty;
}
