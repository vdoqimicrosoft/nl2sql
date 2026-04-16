using System.Text;
using Microsoft.Extensions.Logging;
using NL2SQL.Infrastructure.Configuration;

namespace NL2SQL.Infrastructure.Llm;

/// <summary>
/// Default implementation of <see cref="ILLMService"/> that wraps an
/// <see cref="AnthropicHttpClient"/> with a <see cref="MessageBuilder"/>
/// and applies model configuration from <see cref="LlmSettings"/>.
/// </summary>
public sealed class LlmService : ILLMService
{
    private readonly AnthropicHttpClient _httpClient;
    private readonly LlmSettings _settings;
    private readonly ILogger<LlmService> _logger;

    /// <summary>
    /// Creates a new <see cref="LlmService"/>.
    /// </summary>
    /// <param name="httpClient">The underlying HTTP client.</param>
    /// <param name="settings">Model and sampling configuration.</param>
    /// <param name="logger">Logger instance.</param>
    public LlmService(
        AnthropicHttpClient httpClient,
        LlmSettings settings,
        ILogger<LlmService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public string ModelName => Environment.GetEnvironmentVariable("ANTHROPIC_MODEL")
                              ?? _settings.Model;

    /// <inheritdoc />
    public async Task<string> GenerateAsync(string prompt, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Prompt cannot be null or empty.", nameof(prompt));

        var builder = new MessageBuilder();
        builder.AddUserMessage(prompt);

        var request = builder.Build(
            systemPrompt: null,
            model: ModelName,
            maxTokens: _settings.MaxTokens,
            temperature: _settings.Temperature);

        _logger.LogDebug(
            "GenerateAsync request: model={Model}, maxTokens={MaxTokens}, temperature={Temperature}",
            request.Model, request.MaxTokens, request.Temperature);

        var response = await _httpClient.SendAsync(request, ct);
        var text = ExtractText(response);

        _logger.LogDebug("GenerateAsync response: {Text}", text);
        return text;
    }

    /// <inheritdoc />
    public async Task StreamGenerateAsync(
        string prompt,
        Action<string> onChunk,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Prompt cannot be null or empty.", nameof(prompt));

        var builder = new MessageBuilder();
        builder.AddUserMessage(prompt);

        var request = builder.Build(
            systemPrompt: null,
            model: ModelName,
            maxTokens: _settings.MaxTokens,
            temperature: _settings.Temperature);

        var fullText = new StringBuilder();

        await _httpClient.StreamAsync(request, chunk =>
        {
            fullText.Append(chunk);
            onChunk(chunk);
        }, ct);

        _logger.LogDebug("StreamGenerateAsync full response: {Text}", fullText);
    }

    /// <inheritdoc />
    public async Task<bool> IsHealthyAsync(CancellationToken ct = default)
    {
        return await _httpClient.PingAsync(ct);
    }

    private static string ExtractText(AnthropicResponse response)
    {
        return string.Join(
            Environment.NewLine,
            response.Content
                .Where(c => c.Type == "text")
                .Select(c => c.Text));
    }
}
