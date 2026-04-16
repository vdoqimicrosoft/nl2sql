using System.Text.RegularExpressions;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Removes colloquial, filler, and discourse marker words (FLT-006)
/// that add noise to NL2SQL queries without contributing semantic content.
/// This improves downstream embedding quality and reduces false-positive
/// intent matches.
/// </summary>
public partial class StopWordFilter
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);

    // Matches the filler/discourse markers as whole words, case-insensitive.
    [GeneratedRegex(
        @"\b(啊|呀|哦|呢|嘛|吧|啊呀|哎呀|哈|呀|嘛|呢|噢|呃|呃呐|呜|哦豁|哈哈|嘿嘿|呵呵|嗨|嗯|嗯嗯|对吧|是吧|行不行|好吗|好不好|好不好呀|麻烦|请问|请问一下|请教)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex ColloquialRegex();

    // Matches English filler words/phrases commonly seen in mixed-language queries.
    [GeneratedRegex(
        @"\b(please|kindly|basically|actually|literally|simply|just|so|well|uh|um|er|hmm|anyway|anyways|whatever)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EnglishFillerRegex();

    // Matches interrogative particles common at the end of Chinese question sentences.
    [GeneratedRegex(
        @"\b(好不好|行不行|可以吗|可以吗呀|麻烦问一下|请问一下|帮我查一下|帮我查查|帮我看看)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex PoliteParticleRegex();

    private readonly HashSet<string> _customStopWords;
    private readonly bool _removeEnglishFillers;

    /// <param name="customStopWords">Additional domain-specific stop words to remove.</param>
    /// <param name="removeEnglishFillers">Whether to also remove English filler words.</param>
    public StopWordFilter(
        IEnumerable<string>? customStopWords = null,
        bool removeEnglishFillers = true)
    {
        _customStopWords = new HashSet<string>(
            customStopWords ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
        _removeEnglishFillers = removeEnglishFillers;
    }

    /// <summary>
    /// Removes colloquial and filler words from the input text.
    /// </summary>
    /// <param name="input">Text potentially containing stop/filler words.</param>
    /// <returns>Text with filler words removed.</returns>
    public string Filter(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        string result = ColloquialRegex().Replace(input, string.Empty);
        result = PoliteParticleRegex().Replace(result, string.Empty);

        if (_removeEnglishFillers)
            result = EnglishFillerRegex().Replace(result, string.Empty);

        // Remove custom stop words.
        foreach (string stopWord in _customStopWords)
        {
            var pattern = $@"\b{Regex.Escape(stopWord)}\b";
            result = Regex.Replace(result, pattern, string.Empty,
                RegexOptions.IgnoreCase, RegexTimeout);
        }

        return CollapseSpaces(result);
    }

    /// <summary>
    /// Returns all filler/stop words detected in the input without removing them.
    /// Useful for analytics and tuning the stop-word dictionary.
    /// </summary>
    public IReadOnlyList<string> Detect(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return Array.Empty<string>();

        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddMatches(Regex regex)
        {
            foreach (Match match in regex.Matches(input))
                found.Add(match.Value);
        }

        AddMatches(ColloquialRegex());
        AddMatches(PoliteParticleRegex());
        if (_removeEnglishFillers)
            AddMatches(EnglishFillerRegex());

        foreach (string sw in _customStopWords)
        {
            var pattern = $@"\b{Regex.Escape(sw)}\b";
            foreach (Match match in Regex.Matches(input, pattern, RegexOptions.IgnoreCase, RegexTimeout))
                found.Add(match.Value);
        }

        return found.ToList();
    }

    private static string CollapseSpaces(string input)
    {
        return Regex.Replace(input.Trim(), @"\s+", " ", RegexOptions.Compiled, RegexTimeout);
    }
}
