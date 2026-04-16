using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace NL2SQL.Infrastructure.Llm;

/// <summary>
/// Factory for creating Polly resilience pipeline instances with
/// exponential back-off and 429 (rate-limit) handling for the Anthropic API.
/// </summary>
public sealed class RetryPolicyFactory
{
    private readonly ILogger<RetryPolicyFactory> _logger;

    /// <summary>
    /// Maximum number of retry attempts before giving up.
    /// </summary>
    public int MaxRetryAttempts { get; init; } = 3;

    /// <summary>
    /// Base delay in seconds for the exponential back-off calculation.
    /// </summary>
    public double BaseDelaySeconds { get; init; } = 1.0;

    public RetryPolicyFactory(ILogger<RetryPolicyFactory> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Creates a <see cref="ResiliencePipeline&lt;HttpResponseMessage&gt;"/> that handles
    /// transient HTTP errors and rate-limit (429) responses with exponential back-off.
    /// </summary>
    /// <returns>A configured Polly resilience pipeline.</returns>
    public ResiliencePipeline<HttpResponseMessage> CreateHttp()
    {
        return new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .Handle<HttpRequestException>()
                    .HandleResult(r =>
                        r.StatusCode == System.Net.HttpStatusCode.TooManyRequests ||
                        r.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable ||
                        r.StatusCode == System.Net.HttpStatusCode.InternalServerError ||
                        r.StatusCode == System.Net.HttpStatusCode.BadGateway ||
                        r.StatusCode == System.Net.HttpStatusCode.GatewayTimeout),
                MaxRetryAttempts = MaxRetryAttempts,
                DelayGenerator = args => ValueTask.FromResult<TimeSpan?>(CalculateDelay(args.AttemptNumber)),
                OnRetry = args =>
                {
                    var attempt = args.AttemptNumber + 1;
                    _logger.LogWarning(
                        "Retry attempt {Attempt} of {MaxAttempts} after {DelayMs}ms delay. Outcome: {Outcome}",
                        attempt,
                        MaxRetryAttempts,
                        args.RetryDelay.TotalMilliseconds,
                        args.Outcome.Exception?.Message ?? $"HTTP {(int)args.Outcome.Result?.StatusCode}");
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }

    /// <summary>
    /// Creates a <see cref="ResiliencePipeline"/> for void-returning operations (fire-and-forget).
    /// </summary>
    /// <returns>A configured Polly resilience pipeline.</returns>
    public ResiliencePipeline CreateVoid()
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = new PredicateBuilder()
                    .Handle<HttpRequestException>(),
                MaxRetryAttempts = MaxRetryAttempts,
                DelayGenerator = args => ValueTask.FromResult<TimeSpan?>(CalculateDelay(args.AttemptNumber)),
                OnRetry = args =>
                {
                    var attempt = args.AttemptNumber + 1;
                    _logger.LogWarning(
                        "Retry attempt {Attempt} of {MaxAttempts} after {DelayMs}ms delay",
                        attempt, MaxRetryAttempts, args.RetryDelay.TotalMilliseconds);
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }

    private TimeSpan CalculateDelay(int retryAttempt)
    {
        // Exponential back-off: 1s, 2s, 4s, ...
        var seconds = BaseDelaySeconds * Math.Pow(2, Math.Max(0, retryAttempt - 1));
        return TimeSpan.FromSeconds(seconds);
    }
}
