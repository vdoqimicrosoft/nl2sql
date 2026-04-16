using System.Collections.Concurrent;

namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// In-memory implementation of <see cref="IVectorStore"/> for development and testing.
/// Uses TF-IDF vectors with cosine similarity for semantic matching.
/// </summary>
public sealed class InMemoryVectorStore : IVectorStore
{
    private readonly ConcurrentDictionary<Guid, (TrainingData Data, double[] Vector)> _index = new();
    private readonly ITextEmbeddingService _embedding;
    private readonly Func<string, double[]>? _vectorizerOverride;

    /// <summary>
    /// Creates a new instance of <see cref="InMemoryVectorStore"/>.
    /// </summary>
    /// <param name="embedding">The text embedding service used to vectorize content.</param>
    public InMemoryVectorStore(ITextEmbeddingService embedding)
    {
        _embedding = embedding ?? throw new ArgumentNullException(nameof(embedding));
    }

    /// <inheritdoc />
    public async Task AddAsync(TrainingData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        var text = data.Type == "sql" && !string.IsNullOrEmpty(data.Question)
            ? $"{data.Question} [SEP] {data.Content}"
            : data.Content;

        var vector = await _embedding.EmbedAsync(text, cancellationToken);

        var stored = data.Type == "sql" && !string.IsNullOrEmpty(data.Question)
            ? new TrainingData
            {
                Id = data.Id == Guid.Empty ? Guid.NewGuid() : data.Id,
                Type = data.Type,
                Content = data.Content,
                Question = data.Question,
                CreatedAt = data.CreatedAt == default ? DateTime.UtcNow : data.CreatedAt
            }
            : new TrainingData
            {
                Id = data.Id == Guid.Empty ? Guid.NewGuid() : data.Id,
                Type = data.Type,
                Content = data.Content,
                CreatedAt = data.CreatedAt == default ? DateTime.UtcNow : data.CreatedAt
            };

        _index[stored.Id] = (stored, vector);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, int topK = 5, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        var queryVector = await _embedding.EmbedAsync(query, cancellationToken);
        var results = new List<(Guid Id, double Similarity)>();

        foreach (var kvp in _index)
        {
            var similarity = CosineSimilarity(queryVector, kvp.Value.Vector);
            results.Add((kvp.Key, similarity));
        }

        return results
            .OrderByDescending(r => r.Similarity)
            .Take(topK)
            .Select(r => new SearchResult
            {
                Data = _index[r.Id].Data,
                Similarity = r.Similarity
            })
            .ToList();
    }

    /// <inheritdoc />
    public bool Delete(Guid id)
    {
        return _index.TryRemove(id, out _);
    }

    /// <inheritdoc />
    Task IVectorStore.DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        Delete(id);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Clears all entries from the in-memory store.
    /// </summary>
    public void Clear() => _index.Clear();

    /// <summary>
    /// Gets the current count of entries in the store.
    /// </summary>
    public int Count => _index.Count;

    private static double CosineSimilarity(double[] a, double[] b)
    {
        if (a.Length == 0 || b.Length == 0) return 0.0;

        double dotProduct = 0.0;
        double normA = 0.0;
        double normB = 0.0;
        int length = Math.Min(a.Length, b.Length);

        for (int i = 0; i < length; i++)
        {
            dotProduct += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        // Pad remaining dimensions if vectors have different lengths
        for (int i = length; i < a.Length; i++) normA += a[i] * a[i];
        for (int i = length; i < b.Length; i++) normB += b[i] * b[i];

        double denominator = Math.Sqrt(normA) * Math.Sqrt(normB);
        return denominator == 0.0 ? 0.0 : dotProduct / denominator;
    }
}
