using NL2SQL.Core.Models;

namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for handling generation failures and fallback scenarios.
/// </summary>
public interface IFallbackHandler
{
    /// <summary>
    /// Handles a failed generation attempt and returns a fallback response.
    /// </summary>
    /// <param name="request">The original generation request.</param>
    /// <param name="error">The error that occurred.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A fallback response indicating the failure and possible remediation.</returns>
    Task<SqlGenerationResponse> HandleFailureAsync(
        SqlGenerationRequest request,
        Exception error,
        CancellationToken ct = default);

    /// <summary>
    /// Checks if a retry should be attempted.
    /// </summary>
    /// <param name="attemptCount">The current attempt number.</param>
    /// <returns>True if a retry should be attempted; otherwise, false.</returns>
    bool ShouldRetry(int attemptCount);

    /// <summary>
    /// Gets the maximum number of retry attempts allowed.
    /// </summary>
    int MaxRetries { get; }
}
