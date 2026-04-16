using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Models;
using NL2SQL.Infrastructure.Llm;

namespace NL2SQL.Core.Services;

/// <summary>
/// Classifies user intent from natural language questions to help guide SQL generation.
/// Uses rule-based pattern matching as a fast-path, with potential for LLM-based fallback.
/// </summary>
public partial class IntentClassifier : IIntentClassifier
{
    private readonly NL2SQL.Infrastructure.Llm.ILLMService? _llmService;
    private readonly ILogger<IntentClassifier> _logger;

    public IntentClassifier(NL2SQL.Infrastructure.Llm.ILLMService? llmService, ILogger<IntentClassifier> logger)
    {
        _llmService = llmService;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<IntentClassification> ClassifyAsync(string question, CancellationToken ct = default)
    {
        var normalized = question.ToUpperInvariant().Trim();

        // Rule-based fast classification
        var result = new IntentClassification();

        // Aggregation intent
        if (Regex.IsMatch(normalized, @"\b(COUNT|SUM|AVG|MAX|MIN|TOTAL|AVERAGE|AGGREGATE)\b"))
        {
            result.Intent = IntentType.Aggregation;
            result.Confidence = 0.9;
            ExtractEntities(result, normalized);
            return Task.FromResult(result);
        }

        // Grouping intent
        if (Regex.IsMatch(normalized, @"\b(EACH|BY GROUP|PER |分组|每|各个)\b"))
        {
            result.Intent = IntentType.Grouping;
            result.Confidence = 0.85;
            ExtractEntities(result, normalized);
            return Task.FromResult(result);
        }

        // Sorting intent
        if (Regex.IsMatch(normalized, @"\b(ORDER|SORT|TOP|BOTTOM|BEST|WORST|FIRST|LAST|LARGEST|SMALLEST|最高|最低|最大|最小|排序)\b"))
        {
            result.Intent = IntentType.Sorting;
            result.Confidence = 0.85;
            ExtractEntities(result, normalized);
            return Task.FromResult(result);
        }

        // Filtering intent
        if (Regex.IsMatch(normalized, @"\b(FILTER|WHERE|ONLY|BEFORE|AFTER|>=?|<=?|!=|<>|等于|大于|小于|不超过|超过|符合条件的)\b"))
        {
            result.Intent = IntentType.Filtering;
            result.Confidence = 0.8;
            ExtractEntities(result, normalized);
            return Task.FromResult(result);
        }

        // Join intent
        if (Regex.IsMatch(normalized, @"\b(JOIN|COMBINE|MERGE|BOTH|AND.*TABLE|关联|合并|连接)\b"))
        {
            result.Intent = IntentType.Joining;
            result.Confidence = 0.85;
            ExtractEntities(result, normalized);
            return Task.FromResult(result);
        }

        // Subquery intent
        if (Regex.IsMatch(normalized, @"\b(SUBQUERY|SUB.*SELECT|NESTED|嵌套|子查询)\b"))
        {
            result.Intent = IntentType.Subquery;
            result.Confidence = 0.9;
            ExtractEntities(result, normalized);
            return Task.FromResult(result);
        }

        // Complex intent (multiple patterns)
        var patternCount = 0;
        if (Regex.IsMatch(normalized, @"\b(COUNT|SUM|AVG|MAX|MIN)\b")) patternCount++;
        if (Regex.IsMatch(normalized, @"\bGROUP\b")) patternCount++;
        if (Regex.IsMatch(normalized, @"\bWHERE\b")) patternCount++;
        if (Regex.IsMatch(normalized, @"\bJOIN\b")) patternCount++;
        if (Regex.IsMatch(normalized, @"\bORDER\b")) patternCount++;

        if (patternCount >= 3)
        {
            result.Intent = IntentType.Complex;
            result.Confidence = 0.8;
            ExtractEntities(result, normalized);
            return Task.FromResult(result);
        }

        // Default to simple query
        result.Intent = IntentType.Query;
        result.Confidence = 0.7;
        ExtractEntities(result, normalized);

        _logger.LogDebug("Classified intent as {Intent} with confidence {Confidence}", result.Intent, result.Confidence);
        return Task.FromResult(result);
    }

    private static void ExtractEntities(IntentClassification result, string normalized)
    {
        // Extract quoted strings as potential filter values
        var quotedMatches = Regex.Matches(normalized, @"'([^']+)'");
        foreach (Match match in quotedMatches)
        {
            result.Entities.Add($"'{match.Groups[1].Value}'");
        }

        // Extract numeric values as potential thresholds
        var numberMatches = Regex.Matches(normalized, @"\b(\d+(?:\.\d+)?)\b");
        foreach (Match match in numberMatches)
        {
            result.Entities.Add(match.Groups[1].Value);
        }
    }
}
