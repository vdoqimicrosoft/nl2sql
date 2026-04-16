namespace NL2SQL.Infrastructure.Configuration;

/// <summary>
/// LLM service configuration settings.
/// </summary>
public sealed class LlmSettings
{
    /// <summary>
    /// Base URL for the Anthropic API. Defaults to the official endpoint.
    /// Can be overridden via the <c>ANTHROPIC_URL</c> environment variable.
    /// </summary>
    public string Url { get; set; } = "https://api.anthropic.com/v1/messages";

    /// <summary>
    /// Anthropic API key. Set via the <c>ANTHROPIC_API_KEY</c> environment variable.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Model identifier to use (e.g. <c>claude-sonnet-4-20250514</c>).
    /// Overridden by the <c>ANTHROPIC_MODEL</c> environment variable.
    /// </summary>
    public string Model { get; set; } = "claude-sonnet-4-20250514";

    /// <summary>
    /// HTTP request timeout in seconds. Defaults to 30.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Sampling temperature (0.0–1.0). Lower values make output more deterministic.
    /// </summary>
    public double Temperature { get; set; } = 0.3;

    /// <summary>
    /// Maximum number of tokens in the model response.
    /// </summary>
    public int MaxTokens { get; set; } = 4096;
}
