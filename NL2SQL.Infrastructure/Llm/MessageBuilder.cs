using System.Text.Json.Serialization;

namespace NL2SQL.Infrastructure.Llm;

/// <summary>
/// Builds Anthropic-format message payloads for the /v1/messages API endpoint.
/// Supports both single-turn and multi-turn conversations.
/// </summary>
public sealed class MessageBuilder
{
    private readonly List<AnthropicMessage> _messages = new();

    /// <summary>
    /// Adds a user message to the conversation.
    /// </summary>
    /// <param name="content">The text content of the user message.</param>
    /// <returns>This builder instance for fluent chaining.</returns>
    public MessageBuilder AddUserMessage(string content)
    {
        _messages.Add(new AnthropicMessage
        {
            Role = "user",
            Content = new AnthropicContentBlock { Text = content }
        });
        return this;
    }

    /// <summary>
    /// Adds an assistant message to the conversation.
    /// </summary>
    /// <param name="content">The text content of the assistant message.</param>
    /// <returns>This builder instance for fluent chaining.</returns>
    public MessageBuilder AddAssistantMessage(string content)
    {
        _messages.Add(new AnthropicMessage
        {
            Role = "assistant",
            Content = new AnthropicContentBlock { Text = content }
        });
        return this;
    }

    /// <summary>
    /// Builds the final JSON payload compatible with the Anthropic /v1/messages API.
    /// </summary>
    /// <param name="systemPrompt">Optional system-level instructions.</param>
    /// <param name="model">The model identifier.</param>
    /// <param name="maxTokens">Maximum tokens to generate.</param>
    /// <param name="temperature">Sampling temperature.</param>
    /// <returns>A serialisable payload object.</returns>
    public AnthropicRequest Build(
        string? systemPrompt = null,
        string model = "claude-sonnet-4-20250514",
        int maxTokens = 4096,
        double temperature = 0.3)
    {
        var systemBlocks = new List<AnthropicContentBlock>();
        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            systemBlocks.Add(new AnthropicContentBlock { Text = systemPrompt });
        }

        return new AnthropicRequest
        {
            Model = model,
            MaxTokens = maxTokens,
            Temperature = temperature,
            System = systemBlocks.Count > 0 ? systemBlocks : null,
            Messages = _messages
        };
    }

    /// <summary>
    /// Clears all messages so the builder can be reused.
    /// </summary>
    public void Reset() => _messages.Clear();
}

/// <summary>
/// Represents a single message in an Anthropic conversation.
/// </summary>
public sealed class AnthropicMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public AnthropicContentBlock Content { get; set; } = new();
}

/// <summary>
/// A content block within a message.
/// </summary>
public sealed class AnthropicContentBlock
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "text";

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// The top-level request body sent to the Anthropic /v1/messages endpoint.
/// </summary>
public sealed class AnthropicRequest
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("max_tokens")]
    public int MaxTokens { get; set; }

    [JsonPropertyName("temperature")]
    public double Temperature { get; set; }

    [JsonPropertyName("system")]
    public List<AnthropicContentBlock>? System { get; set; }

    [JsonPropertyName("messages")]
    public List<AnthropicMessage> Messages { get; set; } = new();

    [JsonPropertyName("stream")]
    public bool Stream { get; set; }
}

/// <summary>
/// The top-level response returned by the Anthropic /v1/messages endpoint.
/// </summary>
public sealed class AnthropicResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("content")]
    public List<AnthropicResponseContent> Content { get; set; } = new();

    [JsonPropertyName("usage")]
    public AnthropicUsage Usage { get; set; } = new();
}

/// <summary>
/// A content block inside an Anthropic response.
/// </summary>
public sealed class AnthropicResponseContent
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Token usage statistics returned by the Anthropic API.
/// </summary>
public sealed class AnthropicUsage
{
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; set; }

    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; set; }
}
