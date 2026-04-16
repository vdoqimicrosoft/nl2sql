using System.Text;
using System.Text.Json.Serialization;

namespace NL2SQL.Infrastructure.Llm;

/// <summary>
/// Assembles the full prompt sent to the LLM, incorporating:
/// <list type="bullet">
///   <item>System prompt (DDL context + instructions, see <see cref="SystemPromptTemplate"/>)</item>
///   <item>Few-shot SQL examples</item>
///   <item>The user's natural language question</item>
/// </list>
/// Thread-safe: all public members are immutable after construction.
/// </summary>
public sealed class PromptBuilder
{
    private readonly string _ddlContext;
    private readonly string? _additionalInstructions;
    private readonly List<SqlExample> _examples = new();
    private readonly TokenCounter _tokenCounter = new();

    /// <summary>
    /// Maximum estimated input tokens allowed before a
    /// <see cref="PromptTooLargeException"/> is thrown.
    /// Defaults to 160 000 (well below the 200 k-context window).
    /// </summary>
    public int MaxInputTokens { get; init; } = 160_000;

    /// <summary>
    /// Creates a new <see cref="PromptBuilder"/>.
    /// </summary>
    /// <param name="ddlContext">DDL statements describing available tables.</param>
    /// <param name="additionalInstructions">Optional extra directives for the system prompt.</param>
    public PromptBuilder(string ddlContext, string? additionalInstructions = null)
    {
        _ddlContext = ddlContext ?? throw new ArgumentNullException(nameof(ddlContext));
        _additionalInstructions = additionalInstructions;
    }

    /// <summary>
    /// Adds one or more (question, SQL) example pairs for few-shot prompting.
    /// </summary>
    /// <param name="examples">The examples to inject.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public PromptBuilder AddExamples(params SqlExample[] examples)
    {
        foreach (var ex in examples)
            _examples.Add(ex);
        return this;
    }

    /// <summary>
    /// Adds a single (question, SQL) example pair.
    /// </summary>
    /// <param name="question">The natural language question.</param>
    /// <param name="sql">The corresponding SQL query.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public PromptBuilder AddExample(string question, string sql)
        => AddExamples(new SqlExample(question, sql));

    /// <summary>
    /// Builds the complete user-facing prompt string.
    /// The system prompt is NOT included here; it is passed separately to
    /// <see cref="MessageBuilder.Build"/> so that it can be sent in the
    /// dedicated <c>system</c> field of the Anthropic API.
    /// </summary>
    /// <param name="question">The user's natural language question.</param>
    /// <returns>The assembled prompt string.</returns>
    /// <exception cref="PromptTooLargeException">
    /// Thrown when the estimated token count exceeds <see cref="MaxInputTokens"/>.
    /// </exception>
    public string BuildUserPrompt(string question)
    {
        var sb = new StringBuilder();

        // Few-shot examples
        if (_examples.Count > 0)
        {
            sb.AppendLine("## Few-Shot Examples");
            foreach (var ex in _examples)
            {
                sb.AppendLine($"Q: {ex.Question}");
                sb.AppendLine($"A: {ex.Sql}");
                sb.AppendLine();
            }
        }

        // The actual question
        sb.AppendLine("## Question");
        sb.Append(question);

        var userPrompt = sb.ToString();

        // Token guard
        var systemPrompt = SystemPromptTemplate.Build(_ddlContext, _additionalInstructions);
        var estimated = _tokenCounter.EstimateRequest(systemPrompt, new[] { userPrompt });
        if (estimated > MaxInputTokens)
        {
            throw new PromptTooLargeException(
                $"Estimated input tokens ({estimated}) exceed the limit of {MaxInputTokens}.");
        }

        return userPrompt;
    }

    /// <summary>
    /// Returns the fully resolved system prompt (DDL context + instructions).
    /// </summary>
    public string BuildSystemPrompt()
        => SystemPromptTemplate.Build(_ddlContext, _additionalInstructions);

    /// <summary>
    /// Returns the estimated total input token count for the current configuration.
    /// </summary>
    public int EstimatedInputTokens(string question)
    {
        var userPrompt = BuildUserPrompt(question); // includes guard internally
        return _tokenCounter.EstimateRequest(BuildSystemPrompt(), new[] { userPrompt });
    }
}

/// <summary>
/// Represents a single question–SQL example pair used in few-shot prompting.
/// </summary>
public sealed class SqlExample
{
    [JsonPropertyName("question")]
    public string Question { get; }

    [JsonPropertyName("sql")]
    public string Sql { get; }

    public SqlExample(string question, string sql)
    {
        Question = question ?? throw new ArgumentNullException(nameof(question));
        Sql = sql ?? throw new ArgumentNullException(nameof(sql));
    }
}

/// <summary>
/// Thrown when the assembled prompt exceeds the maximum allowed token budget.
/// </summary>
public sealed class PromptTooLargeException : Exception
{
    public PromptTooLargeException(string message) : base(message) { }
}
