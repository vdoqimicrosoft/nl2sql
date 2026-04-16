namespace NL2SQL.Infrastructure.Rag;

/// <summary>
/// Represents the fully assembled RAG (Retrieval-Augmented Generation) context
/// that is passed to the LLM prompt.
/// </summary>
public sealed class RagContext
{
    /// <summary>
    /// The original user query.
    /// </summary>
    public string Query { get; set; } = string.Empty;

    /// <summary>
    /// All relevant DDL statements retrieved from the knowledge base.
    /// </summary>
    public IReadOnlyList<TrainingData> Ddls { get; set; } = [];

    /// <summary>
    /// All relevant SQL examples retrieved from the knowledge base.
    /// </summary>
    public IReadOnlyList<TrainingData> SqlExamples { get; set; } = [];

    /// <summary>
    /// All relevant documentation entries retrieved from the knowledge base.
    /// </summary>
    public IReadOnlyList<TrainingData> Documents { get; set; } = [];

    /// <summary>
    /// General search results that do not fit the above categories.
    /// </summary>
    public IReadOnlyList<SearchResult> OtherResults { get; set; } = [];

    /// <summary>
    /// Builds a human-readable string representation of this context for use in an LLM prompt.
    /// </summary>
    public string ToPromptText()
    {
        var sb = new System.Text.StringBuilder();

        if (Ddls.Count > 0)
        {
            sb.AppendLine("=== Database Schema (DDL) ===");
            foreach (var ddl in Ddls)
                sb.AppendLine(ddl.Content);
            sb.AppendLine();
        }

        if (SqlExamples.Count > 0)
        {
            sb.AppendLine("=== SQL Examples ===");
            foreach (var ex in SqlExamples)
            {
                sb.AppendLine($"Q: {ex.Question}");
                sb.AppendLine($"SQL: {ex.Content}");
                sb.AppendLine();
            }
        }

        if (Documents.Count > 0)
        {
            sb.AppendLine("=== Relevant Documentation ===");
            foreach (var doc in Documents)
                sb.AppendLine(doc.Content);
            sb.AppendLine();
        }

        if (OtherResults.Count > 0)
        {
            sb.AppendLine("=== Additional Context ===");
            foreach (var r in OtherResults)
                sb.AppendLine($"[{r.Data.Type}] {r.Data.Content}");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}

/// <summary>
/// Builds a RAG context by assembling DDL statements, SQL examples, and retrieved search results
/// into a structured object suitable for inclusion in an LLM prompt.
/// </summary>
public sealed class RagContextBuilder
{
    private readonly ITrainingDataRepository _repository;
    private readonly int _defaultTopK;
    private string _query = string.Empty;
    private int _ddlTopK;
    private int _sqlTopK;
    private int _docTopK;
    private double _minSimilarity;
    private bool _includeAllDdls;

    /// <summary>
    /// Creates a new instance of <see cref="RagContextBuilder"/>.
    /// </summary>
    /// <param name="repository">The training data repository used for retrieval.</param>
    /// <param name="defaultTopK">The default number of results to retrieve per category. Defaults to 5.</param>
    public RagContextBuilder(ITrainingDataRepository repository, int defaultTopK = 5)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _defaultTopK = defaultTopK > 0 ? defaultTopK : 5;
        _ddlTopK = _defaultTopK;
        _sqlTopK = _defaultTopK;
        _docTopK = _defaultTopK;
    }

    /// <summary>
    /// Sets the user query being processed.
    /// </summary>
    /// <param name="query">The natural language query.</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public RagContextBuilder WithQuery(string query)
    {
        _query = query ?? string.Empty;
        return this;
    }

    /// <summary>
    /// Sets the number of DDL entries to retrieve.
    /// </summary>
    /// <param name="topK">Number of DDL entries. Defaults to the builder's defaultTopK.</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public RagContextBuilder WithDdlTopK(int topK)
    {
        _ddlTopK = topK > 0 ? topK : _defaultTopK;
        return this;
    }

    /// <summary>
    /// Sets the number of SQL examples to retrieve.
    /// </summary>
    /// <param name="topK">Number of SQL examples. Defaults to the builder's defaultTopK.</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public RagContextBuilder WithSqlTopK(int topK)
    {
        _sqlTopK = topK > 0 ? topK : _defaultTopK;
        return this;
    }

    /// <summary>
    /// Sets the number of documentation entries to retrieve.
    /// </summary>
    /// <param name="topK">Number of documentation entries. Defaults to the builder's defaultTopK.</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public RagContextBuilder WithDocTopK(int topK)
    {
        _docTopK = topK > 0 ? topK : _defaultTopK;
        return this;
    }

    /// <summary>
    /// Sets a minimum similarity threshold; results below this score will be excluded.
    /// </summary>
    /// <param name="threshold">Minimum similarity score between 0.0 and 1.0.</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public RagContextBuilder WithMinSimilarity(double threshold)
    {
        _minSimilarity = Math.Clamp(threshold, 0.0, 1.0);
        return this;
    }

    /// <summary>
    /// When enabled, all DDL entries are included in the context regardless of query relevance.
    /// Useful when the query is broad or schema-agnostic.
    /// </summary>
    /// <param name="include">If true, includes all DDLs; otherwise searches by relevance. Defaults to false.</param>
    /// <returns>The same builder for fluent chaining.</returns>
    public RagContextBuilder IncludeAllDdls(bool include = true)
    {
        _includeAllDdls = include;
        return this;
    }

    /// <summary>
    /// Builds the fully assembled <see cref="RagContext"/> by querying the repository
    /// for relevant DDL, SQL examples, and documentation.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A fully populated <see cref="RagContext"/> instance.</returns>
    public async Task<RagContext> BuildAsync(CancellationToken cancellationToken = default)
    {
        var context = new RagContext { Query = _query };

        // Retrieve DDL entries
        if (_includeAllDdls)
        {
            context.Ddls = await _repository.GetAllDdlsAsync(cancellationToken);
        }
        else
        {
            var ddlResults = await _repository.SearchContextAsync(
                _query, _ddlTopK, "ddl", cancellationToken);
            var filtered = TopKSearch.FilterByThreshold(ddlResults, _minSimilarity);
            context.Ddls = filtered.Select(r => r.Data).ToList();
        }

        // Retrieve SQL examples
        var sqlResults = await _repository.SearchContextAsync(
            _query, _sqlTopK, "sql", cancellationToken);
        context.SqlExamples = TopKSearch.FilterByThreshold(sqlResults, _minSimilarity)
            .Select(r => r.Data).ToList();

        // Retrieve documentation entries
        var docResults = await _repository.SearchContextAsync(
            _query, _docTopK, "doc", cancellationToken);
        context.Documents = TopKSearch.FilterByThreshold(docResults, _minSimilarity)
            .Select(r => r.Data).ToList();

        // Remaining uncategorized results
        var allResults = await _repository.SearchContextAsync(
            _query, _defaultTopK, null, cancellationToken);
        var other = allResults
            .Where(r => r.Data.Type != "ddl" && r.Data.Type != "sql" && r.Data.Type != "doc")
            .ToList();
        context.OtherResults = TopKSearch.FilterByThreshold(other, _minSimilarity);

        return context;
    }
}
