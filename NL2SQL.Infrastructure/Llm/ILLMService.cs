namespace NL2SQL.Infrastructure.Llm;

/// <summary>
/// Defines the contract for a Language Model service that converts natural language
/// into structured outputs such as SQL statements.
/// </summary>
public interface ILLMService
{
    /// <summary>
    /// Generates a response from the LLM given a text prompt.
    /// </summary>
    /// <param name="prompt">The prompt string to send to the model.</param>
    /// <param name="ct">A cancellation token that can cancel the operation.</param>
    /// <returns>The raw text response from the model.</returns>
    Task<string> GenerateAsync(string prompt, CancellationToken ct = default);

    /// <summary>
    /// Generates a response from the LLM with streaming output.
    /// </summary>
    /// <param name="prompt">The prompt string to send to the model.</param>
    /// <param name="onChunk">Callback invoked for each streamed text chunk as it arrives.</param>
    /// <param name="ct">A cancellation token that can cancel the operation.</param>
    /// <returns>A task that completes when the stream finishes.</returns>
    Task StreamGenerateAsync(string prompt, Action<string> onChunk, CancellationToken ct = default);

    /// <summary>
    /// Returns the model name currently configured for this service.
    /// </summary>
    string ModelName { get; }

    /// <summary>
    /// Performs a lightweight health check by sending a minimal request to the API.
    /// </summary>
    /// <param name="ct">A cancellation token.</param>
    /// <returns><c>true</c> if the service is reachable; otherwise <c>false</c>.</returns>
    Task<bool> IsHealthyAsync(CancellationToken ct = default);
}
