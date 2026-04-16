using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Infrastructure.Llm;

namespace NL2SQL.Core.Services;

/// <summary>
/// Interprets and explains generated SQL queries using the LLM.
/// </summary>
public class SqlInterpreter : ISqlInterpreter
{
    private readonly NL2SQL.Infrastructure.Llm.ILLMService _llmService;
    private readonly ILogger<SqlInterpreter> _logger;

    private const string ExplainPromptTemplate = @"请用中文解释以下 SQL 查询的功能。

## SQL 查询
{sql}

## 用户原始问题
{question}

## 解释要求
1. 简要说明这个查询在做什么
2. 列出涉及的表和主要逻辑
3. 如有复杂子句（JOIN、聚合、嵌套查询），请特别说明

## 解释";

    public SqlInterpreter(NL2SQL.Infrastructure.Llm.ILLMService llmService, ILogger<SqlInterpreter> logger)
    {
        _llmService = llmService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string> ExplainAsync(string sql, string question, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return "SQL is empty.";

        try
        {
            var prompt = ExplainPromptTemplate
                .Replace("{sql}", sql)
                .Replace("{question}", question);

            var explanation = await _llmService.GenerateAsync(prompt, ct);

            _logger.LogDebug("Generated explanation for SQL: {Length} chars", explanation.Length);
            return explanation.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate SQL explanation");
            return $"[Explanation generation failed: {ex.Message}]";
        }
    }

    /// <inheritdoc />
    public string DescribeIntent(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return "Empty query.";

        var sqlUpper = sql.ToUpperInvariant();
        var parts = new List<string>();

        // Detect query type
        if (sqlUpper.Contains("COUNT(") || sqlUpper.Contains("SUM(") ||
            sqlUpper.Contains("AVG(") || sqlUpper.Contains("MAX(") || sqlUpper.Contains("MIN("))
        {
            parts.Add("Aggregation query");
        }
        else if (sqlUpper.Contains("GROUP BY"))
        {
            parts.Add("Grouping query");
        }
        else if (sqlUpper.Contains("JOIN"))
        {
            parts.Add("Join query");
        }
        else if (sqlUpper.Contains("ORDER BY"))
        {
            parts.Add("Sorted query");
        }
        else if (sqlUpper.Contains("WHERE"))
        {
            parts.Add("Filtered query");
        }
        else
        {
            parts.Add("Simple SELECT query");
        }

        // Detect special clauses
        if (sqlUpper.Contains("LIMIT"))
            parts.Add("with row limit");
        if (sqlUpper.Contains("DISTINCT"))
            parts.Add("distinct results");
        if (sqlUpper.Contains("CASE"))
            parts.Add("with conditional logic");
        if (sqlUpper.Contains("SUBQUERY") || sqlUpper.Contains("SELECT.*SELECT"))
            parts.Add("with subquery");

        // Detect potential issues
        if (sqlUpper.Contains("SELECT *"))
            parts.Add("(uses SELECT *)");

        return string.Join(" ", parts);
    }
}
