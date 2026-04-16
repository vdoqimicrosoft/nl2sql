namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Defines the contract for a vector store that indexes training data and supports similarity search.
/// </summary>
public interface IVectorStore
{
    /// <summary>
    /// Adds a single training data entry to the vector store and computes its embedding vector.
    /// </summary>
    /// <param name="data">The training data to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task AddAsync(TrainingData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches the vector store for the top-k most similar entries to the given query text.
    /// </summary>
    /// <param name="query">The natural language query text.</param>
    /// <param name="topK">Maximum number of results to return (default: 5).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of search results sorted by similarity score in descending order.</returns>
    Task<IReadOnlyList<SearchResult>> SearchAsync(string query, int topK = 5, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a training data entry from the vector store by its ID.
    /// </summary>
    /// <param name="id">The ID of the training data to remove.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
