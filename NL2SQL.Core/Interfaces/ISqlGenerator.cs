using NL2SQL.Core.Models;

namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for SQL generation from natural language.
/// </summary>
public interface ISqlGenerator
{
    /// <summary>
    /// Generates SQL from a natural language request.
    /// </summary>
    /// <param name="request">The SQL generation request containing the question and context.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A response containing the generated SQL and metadata.</returns>
    Task<SqlGenerationResponse> GenerateSqlAsync(SqlGenerationRequest request, CancellationToken ct = default);
}
