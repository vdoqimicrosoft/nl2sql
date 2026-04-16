using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// A text embedding service based on the TF-IDF (Term Frequency-Inverse Document Frequency) algorithm.
/// Generates sparse numerical vectors representing the semantic content of input text.
/// </summary>
public sealed class TextEmbeddingService : ITextEmbeddingService
{
    private readonly int _vectorSize;
    private readonly ConcurrentDictionary<string, int> _globalVocabulary = new();
    private int _nextIndex;
    private readonly object _lock = new();

    /// <summary>
    /// Creates a new instance of <see cref="TextEmbeddingService"/>.
    /// </summary>
    /// <param name="vectorSize">The maximum size of the vocabulary / resulting vector. Defaults to 512.</param>
    public TextEmbeddingService(int vectorSize = 512)
    {
        _vectorSize = vectorSize > 0 ? vectorSize : 512;
    }

    /// <inheritdoc />
    public Task<double[]> EmbedAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Task.FromResult(Array.Empty<double>());

        var tokens = Tokenize(text);

        // Compute local TF for this document
        var tf = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var token in tokens)
        {
            tf[token] = tf.GetValueOrDefault(token) + 1.0;
        }

        // Normalize TF
        int tokenCount = tokens.Count;
        foreach (var key in tf.Keys.ToList())
        {
            tf[key] /= tokenCount > 0 ? tokenCount : 1;
        }

        // Build IDF from registered global vocabulary
        var idf = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        lock (_lock)
        {
            foreach (var term in tf.Keys)
            {
                if (_globalVocabulary.TryGetValue(term, out int idx))
                {
                    // For IDF, we approximate with a fixed document count to simulate idf = log(N / df)
                    // A simplified approach: terms seen frequently in corpus have lower IDF
                    double df = Math.Max(1.0, idx + 1);
                    idf[term] = Math.Log((_nextIndex + 1.0) / df);
                }
                else
                {
                    idf[term] = 1.0; // unseen terms get maximum weight
                }
            }
        }

        // Register new terms in global vocabulary
        lock (_lock)
        {
            foreach (var term in tf.Keys)
            {
                if (!_globalVocabulary.ContainsKey(term) && _nextIndex < _vectorSize)
                {
                    _globalVocabulary[term] = _nextIndex++;
                }
            }
        }

        // Build TF-IDF vector (sparse representation mapped to fixed-size array)
        var vector = new double[_vectorSize];
        foreach (var kvp in tf)
        {
            if (_globalVocabulary.TryGetValue(kvp.Key, out int index) && index < _vectorSize)
            {
                double idfValue = idf.GetValueOrDefault(kvp.Key, 1.0);
                vector[index] = kvp.Value * idfValue;
            }
        }

        // L2-normalize the vector
        double l2Norm = Math.Sqrt(vector.Sum(v => v * v));
        if (l2Norm > 0)
        {
            for (int i = 0; i < vector.Length; i++)
            {
                vector[i] /= l2Norm;
            }
        }

        return Task.FromResult(vector);
    }

    /// <summary>
    /// Tokenizes the input text into individual terms using word boundary splitting.
    /// </summary>
    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();

        // Extract words, numbers, and SQL keywords
        var matches = Regex.Matches(text, @"\b[\w]+\b");
        foreach (Match match in matches)
        {
            string token = match.Value.ToLowerInvariant();
            // Filter very short tokens and pure punctuation
            if (token.Length >= 2)
            {
                tokens.Add(token);
            }
        }

        return tokens;
    }
}
