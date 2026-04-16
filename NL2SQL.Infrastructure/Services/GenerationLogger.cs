using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Models;

namespace NL2SQL.Core.Services;

/// <summary>
/// Logs SQL generation events to an in-memory store.
/// In production, this should be replaced with a persistent store
/// (e.g., database, Elasticsearch, or structured file logging).
/// </summary>
public class GenerationLogger : IGenerationLogger
{
    private readonly ILogger<GenerationLogger> _logger;
    private readonly ConcurrentDictionary<string, GenerationLogEntry> _logs = new();
    private readonly ConcurrentQueue<GenerationLogEntry> _logQueue = new();

    public GenerationLogger(ILogger<GenerationLogger> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task LogAsync(GenerationLogEntry entry, CancellationToken ct = default)
    {
        if (entry == null)
            throw new ArgumentNullException(nameof(entry));

        _logs[entry.RequestId] = entry;
        _logQueue.Enqueue(entry);

        // Keep only the last 10,000 entries in memory
        while (_logQueue.Count > 10_000 && _logQueue.TryDequeue(out _))
        {
            // Discard oldest entries
        }

        if (entry.Success)
        {
            _logger.LogInformation(
                "[{RequestId}] Logged generation: question='{Question}', confidence={Confidence:P}, duration={DurationMs}ms",
                entry.RequestId,
                Truncate(entry.Question, 100),
                entry.Confidence,
                entry.DurationMs);
        }
        else
        {
            _logger.LogWarning(
                "[{RequestId}] Logged failed generation: question='{Question}', error='{Error}', duration={DurationMs}ms",
                entry.RequestId,
                Truncate(entry.Question, 100),
                Truncate(entry.ErrorMessage ?? "Unknown", 200),
                entry.DurationMs);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<List<GenerationLogEntry>> GetLogsAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var results = _logs.Values
            .Where(e => e.Timestamp >= from && e.Timestamp <= to)
            .OrderByDescending(e => e.Timestamp)
            .ToList();

        _logger.LogDebug("Retrieved {Count} log entries between {From} and {To}", results.Count, from, to);
        return Task.FromResult(results);
    }

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "...";
    }
}
