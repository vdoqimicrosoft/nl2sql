using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Infrastructure.Rag;

namespace NL2SQL.Core.Services;

/// <summary>
/// Adapter that bridges the Core <see cref="IRagContextBuilder"/> interface
/// to the existing Infrastructure <see cref="RagContextBuilder"/> implementation.
/// </summary>
public sealed class RagContextBuilderAdapter : IRagContextBuilder
{
    private readonly Func<RagContextBuilder> _factory;
    private readonly ILogger<RagContextBuilderAdapter> _logger;

    /// <summary>
    /// Creates a new <see cref="RagContextBuilderAdapter"/>.
    /// </summary>
    /// <param name="factory">Factory function that creates a fresh <see cref="RagContextBuilder"/> instance.</param>
    /// <param name="logger">Logger instance.</param>
    public RagContextBuilderAdapter(
        Func<RagContextBuilder> factory,
        ILogger<RagContextBuilderAdapter> logger)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> BuildContextAsync(
        string question,
        int topK = 5,
        CancellationToken ct = default)
    {
        _logger.LogDebug("Building RAG context for question: {Question}", question);

        var builder = _factory();
        var ragContext = await builder
            .WithQuery(question)
            .WithDdlTopK(topK)
            .WithSqlTopK(topK)
            .WithDocTopK(Math.Max(1, topK / 2))
            .BuildAsync(ct);

        var contextStrings = new List<string>();

        // Add DDL entries
        foreach (var ddl in ragContext.Ddls)
        {
            contextStrings.Add($"[DDL] {ddl.Content}");
        }

        // Add SQL examples
        foreach (var ex in ragContext.SqlExamples)
        {
            var content = !string.IsNullOrEmpty(ex.Question)
                ? $"[EXAMPLE] Q: {ex.Question}\nSQL: {ex.Content}"
                : $"[EXAMPLE] {ex.Content}";
            contextStrings.Add(content);
        }

        // Add documentation
        foreach (var doc in ragContext.Documents)
        {
            contextStrings.Add($"[DOC] {doc.Content}");
        }

        _logger.LogDebug(
            "RAG context built: {DdlCount} DDLs, {SqlCount} examples, {DocCount} docs",
            ragContext.Ddls.Count, ragContext.SqlExamples.Count, ragContext.Documents.Count);

        return contextStrings;
    }
}
