using NL2SQL.Core.Models;

namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for generating multiple SQL variants.
/// </summary>
public interface ISqlVariantGenerator
{
    /// <summary>
    /// Generates multiple SQL variants for a given request.
    /// </summary>
    /// <param name="request">The SQL generation request.</param>
    /// <param name="count">Number of variants to generate.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A list of SQL generation responses.</returns>
    Task<List<SqlGenerationResponse>> GenerateVariantsAsync(
        SqlGenerationRequest request,
        int count = 3,
        CancellationToken ct = default);
}
