namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Defines the contract for a repository that manages training data entries.
/// </summary>
public interface ITrainingDataRepository
{
    /// <summary>
    /// Retrieves a single training data entry by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The training data entry, or null if not found.</returns>
    Task<TrainingData?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all training data entries of the specified type.
    /// </summary>
    /// <param name="type">The type filter ("ddl", "sql", or "doc").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Read-only list of matching training data entries.</returns>
    Task<IReadOnlyList<TrainingData>> GetByTypeAsync(string type, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all training data entries.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Read-only list of all training data entries.</returns>
    Task<IReadOnlyList<TrainingData>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new training data entry to the repository.
    /// </summary>
    /// <param name="data">The training data to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task AddAsync(TrainingData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a training data entry by its ID.
    /// </summary>
    /// <param name="id">The unique identifier of the entry to remove.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the entry was found and removed; otherwise, false.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches for relevant training data entries based on a natural language query.
    /// </summary>
    /// <param name="query">The natural language query.</param>
    /// <param name="topK">Maximum number of results to return.</param>
    /// <param name="typeFilter">Optional type filter to narrow the search scope.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of search results sorted by similarity in descending order.</returns>
    Task<IReadOnlyList<SearchResult>> SearchContextAsync(
        string query,
        int topK = 5,
        string? typeFilter = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all DDL (Data Definition Language) training data entries.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Read-only list of all DDL training data entries.</returns>
    Task<IReadOnlyList<TrainingData>> GetAllDdlsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a DDL statement as training data.
    /// </summary>
    Task<TrainingData> AddDdlAsync(string ddlContent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a SQL example with its associated natural-language question.
    /// </summary>
    Task<TrainingData> AddSqlExampleAsync(string question, string sqlContent, CancellationToken cancellationToken = default);
}
