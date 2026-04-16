using Microsoft.Extensions.Logging;
using NL2SQL.Core.Interfaces;
using NL2SQL.Core.Models;
using NL2SQL.Infrastructure.Llm;

namespace NL2SQL.Core.Services;

/// <summary>
/// Generates SQL from natural language questions using LLM + RAG.
/// Coordinates intent classification, context building, prompt assembly, and response processing.
/// </summary>
public class SqlGenerator : ISqlGenerator
{
    private readonly NL2SQL.Infrastructure.Llm.ILLMService _llmService;
    private readonly IRagContextBuilder _ragContextBuilder;
    private readonly ISqlParser _sqlParser;
    private readonly ISqlFormatter _sqlFormatter;
    private readonly ISqlSyntaxValidator _syntaxValidator;
    private readonly IConfidenceEvaluator _confidenceEvaluator;
    private readonly IGenerationLogger _generationLogger;
    private readonly IAbTestPromptProvider _promptProvider;
    private readonly IFallbackHandler _fallbackHandler;
    private readonly ILogger<SqlGenerator> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="SqlGenerator"/>.
    /// </summary>
    public SqlGenerator(
        NL2SQL.Infrastructure.Llm.ILLMService llmService,
        IRagContextBuilder ragContextBuilder,
        ISqlParser sqlParser,
        ISqlFormatter sqlFormatter,
        ISqlSyntaxValidator syntaxValidator,
        IConfidenceEvaluator confidenceEvaluator,
        IGenerationLogger generationLogger,
        IAbTestPromptProvider promptProvider,
        IFallbackHandler fallbackHandler,
        ILogger<SqlGenerator> logger)
    {
        _llmService = llmService;
        _ragContextBuilder = ragContextBuilder;
        _sqlParser = sqlParser;
        _sqlFormatter = sqlFormatter;
        _syntaxValidator = syntaxValidator;
        _confidenceEvaluator = confidenceEvaluator;
        _generationLogger = generationLogger;
        _promptProvider = promptProvider;
        _fallbackHandler = fallbackHandler;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SqlGenerationResponse> GenerateSqlAsync(SqlGenerationRequest request, CancellationToken ct = default)
    {
        var requestId = Guid.NewGuid().ToString();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var promptVersion = _promptProvider.SelectVersion(requestId);
        var logEntry = new GenerationLogEntry
        {
            RequestId = requestId,
            Question = request.Question,
            PromptVersion = promptVersion
        };

        try
        {
            _logger.LogInformation("[{RequestId}] Starting SQL generation for question: {Question}", requestId, request.Question);

            // Step 1: Build RAG context
            var ragContextEntries = await _ragContextBuilder.BuildContextAsync(request.Question, 5, ct);
            var contextString = string.Join("\n\n", ragContextEntries);
            var usedContext = ragContextEntries.ToList();

            // Step 2: Classify intent
            var intent = IntentType.Unknown;

            // Step 3: Assemble the full prompt
            var prompt = BuildPrompt(request, contextString, promptVersion);
            logEntry.Prompt = prompt;

            _logger.LogDebug("[{RequestId}] Prompt assembled ({PromptLength} chars)", requestId, prompt.Length);

            // Step 4: Call LLM
            var rawResponse = await _llmService.GenerateAsync(prompt, ct);
            logEntry.RawResponse = rawResponse;

            _logger.LogDebug("[{RequestId}] LLM response received ({ResponseLength} chars)", requestId, rawResponse.Length);

            // Step 5: Extract SQL from response
            var extractedSql = ExtractSql(rawResponse);
            logEntry.GeneratedSql = extractedSql;

            if (string.IsNullOrWhiteSpace(extractedSql))
            {
                _logger.LogWarning("[{RequestId}] No SQL could be extracted from LLM response", requestId);
                throw new InvalidOperationException("No valid SQL was extracted from the LLM response.");
            }

            // Step 6: Validate syntax
            var syntaxResult = _syntaxValidator.ValidateSyntax(extractedSql);
            if (!syntaxResult.IsValid)
            {
                _logger.LogWarning("[{RequestId}] SQL syntax validation failed: {Error}", requestId, syntaxResult.ErrorMessage);
                throw new InvalidOperationException($"SQL syntax error: {syntaxResult.ErrorMessage}");
            }

            // Step 7: Validate safety (SELECT only)
            if (!_sqlParser.IsSelectOnly(extractedSql))
            {
                _logger.LogWarning("[{RequestId}] Non-SELECT SQL detected and rejected", requestId);
                throw new InvalidOperationException("Only SELECT queries are allowed. INSERT, UPDATE, DELETE, and DROP statements are prohibited.");
            }

            // Step 8: Format SQL
            var formattedSql = _sqlFormatter.Format(extractedSql);

            // Step 9: Evaluate confidence
            var contextRelevance = CalculateContextRelevance(formattedSql, usedContext);
            var confidence = _confidenceEvaluator.Evaluate(formattedSql, request, contextRelevance);

            // Step 10: Get validation warnings
            var warnings = GetValidationWarnings(formattedSql);

            stopwatch.Stop();
            logEntry.Success = true;
            logEntry.Confidence = confidence;
            logEntry.DurationMs = stopwatch.ElapsedMilliseconds;

            await _generationLogger.LogAsync(logEntry, ct);

            _logger.LogInformation(
                "[{RequestId}] SQL generation succeeded in {DurationMs}ms with confidence {Confidence:P}",
                requestId, stopwatch.ElapsedMilliseconds, confidence);

            return new SqlGenerationResponse
            {
                Sql = formattedSql,
                Confidence = confidence,
                UsedContext = usedContext,
                IsSuccess = true,
                Warnings = warnings
            };
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            stopwatch.Stop();
            logEntry.Success = false;
            logEntry.ErrorMessage = ex.Message;
            logEntry.DurationMs = stopwatch.ElapsedMilliseconds;

            await _generationLogger.LogAsync(logEntry, ct);

            _logger.LogError(ex, "[{RequestId}] SQL generation failed: {Error}", requestId, ex.Message);

            return await _fallbackHandler.HandleFailureAsync(request, ex, ct);
        }
    }

    /// <summary>
    /// Builds the full prompt from template, context, and history.
    /// </summary>
    internal virtual string BuildPrompt(SqlGenerationRequest request, string contextString, string promptVersion)
    {
        var template = _promptProvider.GetPromptTemplate(promptVersion);
        var historySection = BuildHistorySection(request.ConversationHistory);

        var prompt = template
            .Replace("{ddl_context}", string.IsNullOrEmpty(contextString) ? "(No DDL context available)" : contextString)
            .Replace("{sql_examples}", "")
            .Replace("{question}", request.Question)
            .Replace("{conversation_history}", historySection);

        return prompt;
    }

    /// <summary>
    /// Builds a formatted conversation history section.
    /// </summary>
    internal virtual string BuildHistorySection(List<ConversationMessage>? history)
    {
        if (history == null || history.Count == 0)
            return string.Empty;

        var lines = new List<string> { "## Conversation History" };
        foreach (var msg in history)
        {
            var role = msg.Role.ToLowerInvariant() == "user" ? "User" : "Assistant";
            lines.Add($"**{role}**: {msg.Content}");
        }
        return string.Join("\n", lines);
    }

    /// <summary>
    /// Extracts the SQL query from the LLM response text.
    /// </summary>
    internal virtual string ExtractSql(string rawResponse)
    {
        if (string.IsNullOrWhiteSpace(rawResponse))
            return string.Empty;

        var response = rawResponse.Trim();

        // Try to find content within ```sql ... ``` or ``` ... ```
        var codeBlockMatch = System.Text.RegularExpressions.Regex.Match(
            response,
            @"```(?:sql)?\s*\n?(.*?)\n?```",
            System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        if (codeBlockMatch.Success)
            return codeBlockMatch.Groups[1].Value.Trim();

        // Try to find content after "SELECT" keyword
        var selectIndex = response.LastIndexOf("SELECT", StringComparison.OrdinalIgnoreCase);
        if (selectIndex >= 0)
            return response.Substring(selectIndex).TrimEnd('`', ' ', '\n', '\r');

        // Try to find content after "生成的SQL" or "SQL:" markers
        var markers = new[] { "生成的SQL", "SQL:", "```sql", "sql" };
        foreach (var marker in markers)
        {
            var idx = response.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                var afterMarker = response.Substring(idx + marker.Length).TrimStart(':', ' ', '\n', '\r');
                // Remove trailing markdown or explanation
                var endIdx = afterMarker.IndexOf("\n\n", StringComparison.Ordinal);
                if (endIdx > 0)
                    afterMarker = afterMarker.Substring(0, endIdx);
                return afterMarker.TrimEnd('`', ' ', '\n', '\r');
            }
        }

        return response;
    }

    /// <summary>
    /// Calculates a rough context relevance score based on SQL content.
    /// </summary>
    internal virtual double CalculateContextRelevance(string sql, List<string> usedContext)
    {
        if (string.IsNullOrWhiteSpace(sql) || usedContext.Count == 0)
            return 0.5;

        var sqlUpper = sql.ToUpperInvariant();
        var matchCount = 0;

        foreach (var ctx in usedContext)
        {
            var ctxUpper = ctx.ToUpperInvariant();
            // Check if table or column names from context appear in the SQL
            var words = ctxUpper.Split(new[] { ' ', '\n', '\r', '\t', '(', ')', ',' },
                StringSplitOptions.RemoveEmptyEntries);

            foreach (var word in words.Where(w => w.Length > 3))
            {
                if (sqlUpper.Contains(word))
                    matchCount++;
            }
        }

        return Math.Min(1.0, matchCount / 20.0);
    }

    /// <summary>
    /// Collects validation warnings for a generated SQL query.
    /// </summary>
    internal virtual List<string> GetValidationWarnings(string sql)
    {
        var warnings = new List<string>();
        var sqlUpper = sql.ToUpperInvariant();

        if (!sqlUpper.Contains("LIMIT") && !sqlUpper.Contains("TOP"))
            warnings.Add("Query does not include a LIMIT/TOP clause; results may be unbounded.");

        if (sqlUpper.Contains("SELECT *"))
            warnings.Add("Query uses SELECT *; consider selecting specific columns for clarity and performance.");

        if (sqlUpper.Contains("CROSS JOIN") || sqlUpper.Contains("JOIN") && !sqlUpper.Contains("ON"))
            warnings.Add("Potential cartesian product detected; ensure JOIN conditions are correct.");

        if (sqlUpper.Contains("LIKE '%'") || sqlUpper.Contains("LIKE \"%\""))
            warnings.Add("Leading wildcard in LIKE pattern may result in slow table scan.");

        if (sqlUpper.Contains("ORDER BY") && !sqlUpper.Contains("LIMIT"))
            warnings.Add("ORDER BY without LIMIT may sort a large result set unnecessarily.");

        return warnings;
    }
}
