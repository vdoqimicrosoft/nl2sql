using NL2SQL.Core.Models;

namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for logging SQL generation events.
/// </summary>
public interface IGenerationLogger
{
    /// <summary>
    /// Logs a generation event.
    /// </summary>
    /// <param name="entry">The log entry to record.</param>
    /// <param name="ct">Cancellation token.</param>
    Task LogAsync(GenerationLogEntry entry, CancellationToken ct = default);

    /// <summary>
    /// Retrieves log entries within a time range.
    /// </summary>
    /// <param name="from">Start of the time range.</param>
    /// <param name="to">End of the time range.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of matching log entries.</returns>
    Task<List<GenerationLogEntry>> GetLogsAsync(DateTime from, DateTime to, CancellationToken ct = default);
}
