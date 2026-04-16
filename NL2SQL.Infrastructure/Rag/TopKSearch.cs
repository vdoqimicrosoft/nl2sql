namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Provides top-K retrieval utilities for selecting the most relevant search results.
/// </summary>
public static class TopKSearch
{
    /// <summary>
    /// Selects the top-K items from a sequence based on a score function.
    /// </summary>
    /// <typeparam name="T">The type of items.</typeparam>
    /// <param name="items">The source items.</param>
    /// <param name="topK">Maximum number of items to return.</param>
    /// <param name="scoreSelector">Function to extract a comparable score from each item.</param>
    /// <param name="descending">If true, orders by descending score; otherwise ascending. Defaults to true.</param>
    /// <returns>A list containing at most topK items ordered by score.</returns>
    public static List<T> SelectTopK<T>(IEnumerable<T> items, int topK, Func<T, double> scoreSelector, bool descending = true)
    {
        if (items == null || topK <= 0)
            return [];

        var scored = items.Select(item => (Item: item, Score: scoreSelector(item))).ToList();

        var ordered = descending
            ? scored.OrderByDescending(s => s.Score)
            : scored.OrderBy(s => s.Score);

        return ordered.Take(topK).Select(s => s.Item).ToList();
    }

    /// <summary>
    /// Selects the top-K search results from a list of results, ordered by similarity descending.
    /// </summary>
    /// <param name="results">The full list of search results.</param>
    /// <param name="topK">Maximum number of results to return.</param>
    /// <returns>A read-only list of at most topK results with the highest similarity scores.</returns>
    public static IReadOnlyList<SearchResult> FilterTopK(IReadOnlyList<SearchResult> results, int topK)
    {
        if (results == null || topK <= 0)
            return [];

        return results
            .OrderByDescending(r => r.Similarity)
            .Take(topK)
            .ToList();
    }

    /// <summary>
    /// Filters results by a minimum similarity threshold.
    /// </summary>
    /// <param name="results">The search results to filter.</param>
    /// <param name="minSimilarity">Minimum similarity score (inclusive). Values outside [0, 1] are clamped.</param>
    /// <returns>Results where similarity is greater than or equal to the threshold.</returns>
    public static IReadOnlyList<SearchResult> FilterByThreshold(IReadOnlyList<SearchResult> results, double minSimilarity)
    {
        if (results == null)
            return [];

        double threshold = Math.Clamp(minSimilarity, 0.0, 1.0);
        return results.Where(r => r.Similarity >= threshold).ToList();
    }
}
