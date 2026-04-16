namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Defines the contract for a text embedding service that converts text into numerical vectors.
/// </summary>
public interface ITextEmbeddingService
{
    /// <summary>
    /// Converts the given text into an embedding vector.
    /// </summary>
    /// <param name="text">The text to embed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A dense vector representation of the input text.</returns>
    Task<double[]> EmbedAsync(string text, CancellationToken cancellationToken = default);
}
