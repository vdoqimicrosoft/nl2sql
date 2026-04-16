using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using NL2SQL.Infrastructure.Configuration;
using Polly;
using Polly.Retry;

namespace NL2SQL.Infrastructure.Llm;

public sealed class AnthropicHttpClient : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly RetryPolicyFactory _retryFactory;
    private readonly LlmSettings _settings;
    private readonly ILogger<AnthropicHttpClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private bool _disposed;

    public AnthropicHttpClient(
        LlmSettings settings,
        RetryPolicyFactory retryFactory,
        ILogger<AnthropicHttpClient> logger)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _retryFactory = retryFactory ?? throw new ArgumentNullException(nameof(retryFactory));
        _logger = logger;

        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds) };
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("x-api-key", ResolveApiKey());
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        _httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = false
        };
    }

    public async Task<AnthropicResponse> SendAsync(AnthropicRequest request, CancellationToken ct = default)
    {
        var policy = _retryFactory.CreateHttp();
        var url = ResolveUrl();
        _logger.LogDebug("Sending request to {Url} with model {Model}", url, request.Model);

        HttpResponseMessage response = await policy.ExecuteAsync(
            async _ =>
            {
                var json = JsonSerializer.Serialize(request, _jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                return await _httpClient.PostAsync(url, content, ct);
            }, ct);

        if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            await Handle429Async(response, url, request, ct);

        var body = await response.Content.ReadAsStringAsync(ct);
        _logger.LogDebug("Response body: {Body}", body);
        response.EnsureSuccessStatusCode();
        return JsonSerializer.Deserialize<AnthropicResponse>(body, _jsonOptions)
               ?? throw new InvalidOperationException("Failed to deserialise Anthropic response.");
    }

    public async Task StreamAsync(AnthropicRequest request, Action<string> onChunk, CancellationToken ct = default)
    {
        request.Stream = true;
        var url = ResolveUrl();
        var policy = _retryFactory.CreateHttp();
        _logger.LogDebug("Sending streaming request to {Url}", url);

        HttpResponseMessage response = await policy.ExecuteAsync(
            async _ =>
            {
                var json = JsonSerializer.Serialize(request, _jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                return await _httpClient.PostAsync(url, content, ct);
            }, ct);

        if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            await Handle429Async(response, url, request, ct);

        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        while (!reader.EndOfStream && !ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (string.IsNullOrEmpty(line) || !line.StartsWith("data: ", StringComparison.Ordinal)) continue;
            var data = line["data: ".Length..].Trim();
            if (data == "[DONE]") break;
            try
            {
                var evt = JsonSerializer.Deserialize<StreamEvent>(data, _jsonOptions);
                if (evt?.Type == "content_block_delta" && evt.Delta?.Type == "text_delta")
                    onChunk(evt.Delta.Text ?? string.Empty);
            }
            catch (JsonException ex) { _logger.LogWarning(ex, "Failed to parse SSE event: {Data}", data); }
        }
    }

    public async Task<bool> PingAsync(CancellationToken ct = default)
    {
        try
        {
            var request = new AnthropicRequest
            {
                Model = ResolveModel(), MaxTokens = 1, Temperature = 0.0,
                Messages = new List<AnthropicMessage>
                {
                    new() { Role = "user", Content = new AnthropicContentBlock { Text = "ping" } }
                }
            };
            var json = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(ResolveUrl(), content, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) { _logger.LogWarning(ex, "LLM health check failed."); return false; }
    }

    private async Task Handle429Async(HttpResponseMessage response, string url, AnthropicRequest request, CancellationToken ct)
    {
        if (response.Headers.TryGetValues("retry-after", out var values)
            && int.TryParse(values.FirstOrDefault(), out var seconds))
            await Task.Delay(TimeSpan.FromSeconds(seconds), ct);
        else
            await Task.Delay(TimeSpan.FromSeconds(5), ct);

        var json = JsonSerializer.Serialize(request, _jsonOptions);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var policy = _retryFactory.CreateHttp();
        var newResponse = await policy.ExecuteAsync(
            async _ => await _httpClient.PostAsync(url, content, ct), ct);
        newResponse.EnsureSuccessStatusCode();
    }

    private string ResolveApiKey()
    {
        var key = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY") ?? _settings.ApiKey;
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException(
                "Anthropic API key is not configured. Set the ANTHROPIC_API_KEY environment variable or the ApiKey property in LlmSettings.");
        return key;
    }

    private string ResolveUrl()
        => Environment.GetEnvironmentVariable("ANTHROPIC_URL") ?? _settings.Url;

    private string ResolveModel()
        => Environment.GetEnvironmentVariable("ANTHROPIC_MODEL") ?? _settings.Model;

    public void Dispose() { if (!_disposed) { _httpClient.Dispose(); _disposed = true; } }

    private sealed class StreamEvent
    {
        [System.Text.Json.Serialization.JsonPropertyName("type")] public string Type { get; set; } = string.Empty;
        [System.Text.Json.Serialization.JsonPropertyName("delta")] public StreamDelta? Delta { get; set; }
    }

    private sealed class StreamDelta
    {
        [System.Text.Json.Serialization.JsonPropertyName("type")] public string Type { get; set; } = string.Empty;
        [System.Text.Json.Serialization.JsonPropertyName("text")] public string? Text { get; set; }
    }
}
