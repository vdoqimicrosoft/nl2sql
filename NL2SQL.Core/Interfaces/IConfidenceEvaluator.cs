using NL2SQL.Core.Models;

namespace NL2SQL.Core.Interfaces;

/// <summary>
/// Defines the contract for evaluating the confidence of generated SQL.
/// </summary>
public interface IConfidenceEvaluator
{
    /// <summary>
    /// Evaluates the confidence score for a generated SQL query.
    /// </summary>
    /// <param name="sql">The generated SQL query.</param>
    /// <param name="request">The original generation request.</param>
    /// <param name="contextRelevance">A score from 0.0 to 1.0 indicating how relevant the used context was.</param>
    /// <returns>A confidence score between 0.0 and 1.0.</returns>
    double Evaluate(string sql, SqlGenerationRequest request, double contextRelevance);
}
