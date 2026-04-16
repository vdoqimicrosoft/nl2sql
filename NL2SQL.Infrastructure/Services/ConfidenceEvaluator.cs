using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Models;

namespace NL2SQL.Core.Services;

/// <summary>
/// Evaluates the confidence score of a generated SQL query
/// based on structural analysis and context relevance.
/// </summary>
public class ConfidenceEvaluator : IConfidenceEvaluator
{
    private readonly ILogger<ConfidenceEvaluator> _logger;

    public ConfidenceEvaluator(ILogger<ConfidenceEvaluator> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public double Evaluate(string sql, SqlGenerationRequest request, double contextRelevance)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return 0.0;

        var score = contextRelevance;

        // Base structure checks
        if (!sql.TrimStart().ToUpperInvariant().StartsWith("SELECT"))
        {
            _logger.LogWarning("SQL does not start with SELECT, lowering confidence");
            score *= 0.3;
            return Math.Max(0.0, Math.Min(1.0, score));
        }

        // Positive signals
        if (Regex.IsMatch(sql, @"\b(WHERE|JOIN|GROUP BY|ORDER BY)\b", RegexOptions.IgnoreCase))
            score += 0.1;

        if (Regex.IsMatch(sql, @"\b(LIMIT|TOP)\b", RegexOptions.IgnoreCase))
            score += 0.05;

        if (!sql.Contains("SELECT *", StringComparison.OrdinalIgnoreCase))
            score += 0.1;

        if (Regex.IsMatch(sql, @"\b(COUNT|SUM|AVG|MAX|MIN)\b", RegexOptions.IgnoreCase))
            score += 0.05;

        // Negative signals
        if (sql.Length > 2000)
        {
            _logger.LogWarning("SQL is unusually long ({Length} chars), reducing confidence", sql.Length);
            score -= 0.15;
        }

        if (Regex.IsMatch(sql, @"\b(OR\b.{0,5}OR\b)", RegexOptions.IgnoreCase))
        {
            _logger.LogWarning("Multiple OR conditions detected, reducing confidence");
            score -= 0.1;
        }

        if (Regex.IsMatch(sql, @"\bLIKE\s+['""]%", RegexOptions.IgnoreCase))
        {
            _logger.LogWarning("Leading wildcard in LIKE, reducing confidence");
            score -= 0.1;
        }

        // Ensure question is meaningful
        if (string.IsNullOrWhiteSpace(request.Question))
        {
            _logger.LogWarning("Empty question provided, reducing confidence");
            score *= 0.5;
        }

        // Context presence bonus
        if (contextRelevance > 0.7)
            score += 0.05;

        var finalScore = Math.Max(0.0, Math.Min(1.0, score));

        _logger.LogDebug(
            "Confidence evaluated: contextRelevance={ContextRelevance:F2}, final={FinalScore:F2}",
            contextRelevance, finalScore);

        return finalScore;
    }
}
