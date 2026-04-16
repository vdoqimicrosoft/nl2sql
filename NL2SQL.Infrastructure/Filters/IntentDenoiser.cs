using System.Text.RegularExpressions;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Separates the core query intent from decorative and off-topic statements (FLT-009).
/// This enables the NL2SQL pipeline to focus on the actual data-retrieval request
/// and ignore politeness formulas, conversational filler, and meta-commentary.
/// </summary>
public partial class IntentDenoiser
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);

    // Matches Chinese politeness formulas, well-wishes, and off-topic conversational clauses.
    [GeneratedRegex(
        @"^[请问请麻烦能不能能否可否谢谢你感谢]+[\s，,。]*",
        RegexOptions.Compiled)]
    private static partial Regex LeadingPolitenessRegex();

    // Matches trailing well-wishes and conversational closing formulas.
    [GeneratedRegex(
        @"[，,。\s]*(谢谢|感谢|麻烦了|帮忙|有劳|麻烦您|辛苦了|打扰了|拜托了|啦|哈)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase)]
    private static partial Regex TrailingPolitenessRegex();

    // Matches off-topic meta-commentary and parenthetical remarks.
    [GeneratedRegex(
        @"\([^)]*\)|\[[^\]]*\]|（[^）]*）|【[^】]*】",
        RegexOptions.Compiled)]
    private static partial Regex ParentheticalRegex();

    // Matches common interrogative lead words that should be preserved (not stripped).
    private static readonly string[] IntentLeadWords =
    {
        "查", "查询", "看看", "显示", "展示", "获取", "统计", "汇总",
        "找出", "列出", "获取", "返回", "计算", "筛选", "过滤",
        "请", "帮我", "给我", "找出", "select", "show", "list", "get",
        "find", "count", "sum", "avg", "max", "min", "calculate",
        "统计", "计数", "求和", "平均"
    };

    private readonly HashSet<string> _intentLeadWords;
    private readonly bool _stripParenthetical;

    /// <param name="customIntentWords">Additional words that indicate query intent.</param>
    /// <param name="stripParenthetical">Remove parenthetical remarks from the input.</param>
    public IntentDenoiser(
        IEnumerable<string>? customIntentWords = null,
        bool stripParenthetical = true)
    {
        _intentLeadWords = new HashSet<string>(
            IntentLeadWords.Concat(customIntentWords ?? Enumerable.Empty<string>()),
            StringComparer.OrdinalIgnoreCase);
        _stripParenthetical = stripParenthetical;
    }

    /// <summary>
    /// Extracts the core data-retrieval intent from the input, removing decorative language.
    /// </summary>
    /// <param name="input">User query with potential filler content.</param>
    /// <returns>A result object containing the core intent text and metadata.</returns>
    public IntentDenoiseResult Denoise(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return new IntentDenoiseResult(input, new List<string>(), string.Empty);

        var removedSegments = new List<string>();
        string cleaned = input;

        // Step 1: Strip leading politeness formulas.
        string leading = string.Empty;
        cleaned = LeadingPolitenessRegex().Replace(cleaned, m =>
        {
            leading = m.Value.Trim();
            if (!string.IsNullOrEmpty(leading))
                removedSegments.Add(leading);
            return string.Empty;
        });

        // Step 2: Strip trailing politeness formulas.
        string trailing = string.Empty;
        cleaned = TrailingPolitenessRegex().Replace(cleaned, m =>
        {
            trailing = m.Value.Trim();
            if (!string.IsNullOrEmpty(trailing))
                removedSegments.Add(trailing);
            return string.Empty;
        });

        // Step 3: Remove parenthetical remarks.
        if (_stripParenthetical)
        {
            cleaned = ParentheticalRegex().Replace(cleaned, m =>
            {
                if (!string.IsNullOrWhiteSpace(m.Value))
                    removedSegments.Add(m.Value);
                return string.Empty;
            });
        }

        // Step 4: Normalize whitespace.
        cleaned = NormalizeWhitespace(cleaned);

        // Step 5: Determine intent strength.
        bool hasIntent = DetectIntent(cleaned);

        return new IntentDenoiseResult(cleaned, removedSegments, leading + trailing)
        {
            HasIntent = hasIntent,
            OriginalLength = input.Length,
            CleanedLength = cleaned.Length,
        };
    }

    /// <summary>
    /// Returns true if the text contains any known query-intent lead words.
    /// </summary>
    public bool DetectIntent(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        return _intentLeadWords.Any(word =>
            input.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Scores the "intent density" of the input as a value between 0.0 and 1.0.
    /// Higher scores indicate more of the text is dedicated to the actual query.
    /// </summary>
    public double IntentDensity(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return 0.0;

        var result = Denoise(input);
        if (result.OriginalLength == 0)
            return 0.0;

        return (double)result.CleanedLength / result.OriginalLength;
    }

    private static string NormalizeWhitespace(string input)
    {
        return Regex.Replace(input.Trim(), @"\s+", " ", RegexOptions.Compiled, RegexTimeout);
    }
}

/// <summary>
/// Result of intent denoising operation.
/// </summary>
public sealed class IntentDenoiseResult
{
    public string CoreIntent { get; }
    public IReadOnlyList<string> RemovedSegments { get; }
    public string PolitenessFormulas { get; }
    public bool HasIntent { get; set; }
    public int OriginalLength { get; set; }
    public int CleanedLength { get; set; }

    public IntentDenoiseResult(string coreIntent, IReadOnlyList<string> removedSegments, string politenessFormulas)
    {
        CoreIntent = coreIntent;
        RemovedSegments = removedSegments;
        PolitenessFormulas = politenessFormulas;
    }

    /// <summary>
    /// Percentage of the original text retained as core intent (0-100).
    /// </summary>
    public double RetentionPercent => OriginalLength == 0
        ? 0.0
        : Math.Round((double)CleanedLength / OriginalLength * 100, 2);
}
