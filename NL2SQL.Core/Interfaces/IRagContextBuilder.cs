namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for building RAG context from a question.
/// </summary>
public interface IRagContextBuilder
{
    /// <summary>
    /// Builds context strings for SQL generation from a user question.
    /// </summary>
    /// <param name="question">The user's natural language question.</param>
    /// <param name="topK">Maximum number of context entries to return.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A collection of context strings relevant to the question.</returns>
    Task<IReadOnlyList<string>> BuildContextAsync(string question, int topK = 5, CancellationToken ct = default);
}
