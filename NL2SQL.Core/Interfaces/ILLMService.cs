namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for interacting with a Language Model service.
/// </summary>
public interface ILLMService
{
    /// <summary>
    /// Generates a response from the language model.
    /// </summary>
    /// <param name="prompt">The full prompt to send to the model.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The raw text response from the model.</returns>
    Task<string> GenerateAsync(string prompt, CancellationToken ct = default);

    /// <summary>
    /// Generates a response with structured output support.
    /// </summary>
    /// <param name="prompt">The prompt to send to the model.</param>
    /// <param name="schema">Optional JSON schema for structured output.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A structured response parsed from the model's output.</returns>
    Task<string> GenerateWithSchemaAsync(string prompt, string? schema = null, CancellationToken ct = default);
}
