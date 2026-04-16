using System.Collections.Concurrent;

namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// In-memory implementation of <see cref="ITrainingDataRepository"/> backed by a thread-safe dictionary.
/// Suitable for development and testing scenarios.
/// </summary>
public sealed class InMemoryTrainingDataRepository : ITrainingDataRepository
{
    private readonly ConcurrentDictionary<Guid, TrainingData> _store = new();
    private readonly IVectorStore _vectorStore;

    /// <summary>
    /// Creates a new instance of <see cref="InMemoryTrainingDataRepository"/>.
    /// </summary>
    /// <param name="vectorStore">The vector store used for similarity search.</param>
    public InMemoryTrainingDataRepository(IVectorStore vectorStore)
    {
        _vectorStore = vectorStore ?? throw new ArgumentNullException(nameof(vectorStore));
    }

    /// <inheritdoc />
    public Task<TrainingData?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(id, out var data);
        return Task.FromResult(data);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<TrainingData>> GetByTypeAsync(string type, CancellationToken cancellationToken = default)
    {
        var results = _store.Values
            .Where(d => d.Type.Equals(type, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult<IReadOnlyList<TrainingData>>(results);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<TrainingData>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<TrainingData>>(_store.Values.ToList());
    }

    /// <inheritdoc />
    public async Task AddAsync(TrainingData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Id == Guid.Empty)
            data.Id = Guid.NewGuid();

        if (data.CreatedAt == default)
            data.CreatedAt = DateTime.UtcNow;

        _store[data.Id] = data;
        await _vectorStore.AddAsync(data, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var removed = _store.TryRemove(id, out _);
        if (removed)
        {
            _vectorStore.DeleteAsync(id).Wait();
        }
        return Task.FromResult(removed);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SearchResult>> SearchContextAsync(
        string query,
        int topK = 5,
        string? typeFilter = null,
        CancellationToken cancellationToken = default)
    {
        var allResults = await _vectorStore.SearchAsync(query, topK * 2, cancellationToken);

        var filtered = string.IsNullOrWhiteSpace(typeFilter)
            ? allResults
            : allResults.Where(r => r.Data.Type.Equals(typeFilter, StringComparison.OrdinalIgnoreCase)).ToList();

        return filtered.Take(topK).ToList();
    }

    // --- Convenience methods ---

    /// <summary>
    /// Convenience method to add a DDL (Data Definition Language) statement as training data.
    /// </summary>
    /// <param name="ddlContent">The DDL statement (CREATE TABLE, ALTER TABLE, etc.).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created training data entry.</returns>
    public async Task<TrainingData> AddDdlAsync(string ddlContent, CancellationToken cancellationToken = default)
    {
        var data = new TrainingData
        {
            Id = Guid.NewGuid(),
            Type = "ddl",
            Content = ddlContent,
            CreatedAt = DateTime.UtcNow
        };
        await AddAsync(data, cancellationToken);
        return data;
    }

    /// <summary>
    /// Convenience method to add a SQL example with its associated natural language question.
    /// </summary>
    /// <param name="question">The natural language question that prompts this SQL query.</param>
    /// <param name="sqlContent">The SQL query text.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created training data entry.</returns>
    public async Task<TrainingData> AddSqlExampleAsync(string question, string sqlContent, CancellationToken cancellationToken = default)
    {
        var data = new TrainingData
        {
            Id = Guid.NewGuid(),
            Type = "sql",
            Content = sqlContent,
            Question = question,
            CreatedAt = DateTime.UtcNow
        };
        await AddAsync(data, cancellationToken);
        return data;
    }

    /// <summary>
    /// Convenience method to add a documentation/training document entry.
    /// </summary>
    /// <param name="content">The documentation text.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created training data entry.</returns>
    public async Task<TrainingData> AddDocAsync(string content, CancellationToken cancellationToken = default)
    {
        var data = new TrainingData
        {
            Id = Guid.NewGuid(),
            Type = "doc",
            Content = content,
            CreatedAt = DateTime.UtcNow
        };
        await AddAsync(data, cancellationToken);
        return data;
    }

    /// <summary>
    /// Gets all DDL entries.
    /// </summary>
    public Task<IReadOnlyList<TrainingData>> GetAllDdlsAsync(CancellationToken cancellationToken = default)
        => GetByTypeAsync("ddl", cancellationToken);

    /// <summary>
    /// Gets all SQL example entries.
    /// </summary>
    public Task<IReadOnlyList<TrainingData>> GetSqlExamplesAsync(CancellationToken cancellationToken = default)
        => GetByTypeAsync("sql", cancellationToken);

    /// <summary>
    /// Gets all documentation entries.
    /// </summary>
    public Task<IReadOnlyList<TrainingData>> GetDocsAsync(CancellationToken cancellationToken = default)
        => GetByTypeAsync("doc", cancellationToken);
}
