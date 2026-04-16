namespace NL2SQL.Infrastructure.Llm;

/// <summary>
/// Provides token counting utilities based on the Anthropic counting heuristic.
/// Uses the approximation: tokens ≈ characters / 4.0 for English-dominant text
/// and a slightly higher ratio for mixed or CJK content.
///
/// For production use, prefer the Anthropic <c>/v1/messages/count_tokens</c> endpoint
/// or a library such as Tiktoken.
/// </summary>
public sealed class TokenCounter
{
    /// <summary>
    /// Average characters per token for English text.
    /// </summary>
    private const double DefaultCharsPerToken = 4.0;

    /// <summary>
    /// Additional ratio applied to CJK (Chinese/Japanese/Korean) characters,
    /// which are typically encoded with more tokens per character.
    /// </summary>
    private const double CjkCharsPerToken = 2.0;

    /// <summary>
    /// Estimates the token count of a given text string.
    /// </summary>
    /// <param name="text">The input text.</param>
    /// <returns>An estimated token count.</returns>
    public int Estimate(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        var cjkCount = CountCjkCharacters(text);
        var nonCjkCount = text.Length - cjkCount;

        // CJK characters consume roughly 2 chars/token; Latin ~4 chars/token
        var cjkTokens = Math.Ceiling(cjkCount / CjkCharsPerToken);
        var nonCjkTokens = Math.Ceiling(nonCjkCount / DefaultCharsPerToken);

        return (int)(cjkTokens + nonCjkTokens);
    }

    /// <summary>
    /// Sums the token estimates for an entire request payload (system + messages).
    /// </summary>
    /// <param name="systemPrompt">The optional system prompt.</param>
    /// <param name="messages">The list of message texts to include.</param>
    /// <returns>Estimated total token count for the request.</returns>
    public int EstimateRequest(string? systemPrompt, IEnumerable<string> messages)
    {
        var total = 0;

        if (!string.IsNullOrWhiteSpace(systemPrompt))
            total += Estimate(systemPrompt);

        foreach (var msg in messages)
            total += Estimate(msg);

        return total;
    }

    private static int CountCjkCharacters(string text)
    {
        var count = 0;
        foreach (var c in text)
        {
            // Unicode ranges for CJK Unified Ideographs and extensions
            if (c is >= '\u4E00' and <= '\u9FFF'   // CJK Unified Ideographs
             || c is >= '\u3400' and <= '\u4DBF'  // CJK Unified Ideographs Extension A
             || c is >= '\uF900' and <= '\uFAFF'  // CJK Compatibility Ideographs
             || c is >= '\u3040' and <= '\u309F'  // Hiragana
             || c is >= '\u30A0' and <= '\u30FF'  // Katakana
             || c is >= '\uAC00' and <= '\uD7AF') // Hangul Syllables
            {
                count++;
            }
        }
        return count;
    }
}
