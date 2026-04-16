using System.Text;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Detects the primary language of user input (FLT-010) to enable
/// language-specific downstream processing (tokenization, synonym lookup,
/// SQL dialect selection).
/// </summary>
public class LanguageDetector
{
    // Unicode ranges for script detection.
    private static readonly (int Start, int End)[] CjkRanges =
    {
        (0x4E00, 0x9FFF),   // CJK Unified Ideographs
        (0x3400, 0x4DBF),  // CJK Unified Ideographs Extension A
        (0x20000, 0x2A6DF),// CJK Unified Ideographs Extension B
        (0x2A700, 0x2B73F),// CJK Unified Ideographs Extension C
        (0x2B740, 0x2B81F),// CJK Unified Ideographs Extension D
        (0x3000, 0x303F),  // CJK Symbols and Punctuation
        (0xFF00, 0xFFEF),  // Halfwidth and Fullwidth Forms
    };

    private static readonly (int Start, int End)[] LatinRanges =
    {
        (0x0041, 0x007A),  // Basic Latin uppercase + lowercase
        (0x00C0, 0x024F),  // Latin Extended-A and B
        (0x1E00, 0x1EFF),  // Latin Extended Additional
    };

    private static readonly (int Start, int End)[] NumberRanges =
    {
        (0x0030, 0x0039),  // ASCII digits
        (0xFF10, 0xFF19),  // Fullwidth digits
    };

    /// <summary>
    /// Detects the primary language/script of the input string.
    /// </summary>
    /// <param name="input">Text to analyze.</param>
    /// <returns>A <see cref="LanguageDetectionResult"/> with language, confidence, and script breakdown.</returns>
    public LanguageDetectionResult Detect(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return new LanguageDetectionResult(Language.Unknown, 0.0, 0, 0, 0);

        int chineseCount = 0;
        int latinCount = 0;
        int digitCount = 0;
        int total = 0;

        foreach (char c in input)
        {
            int codePoint = c;
            if (IsInRanges(codePoint, CjkRanges))
                chineseCount++;
            else if (IsInRanges(codePoint, LatinRanges))
                latinCount++;
            else if (IsInRanges(codePoint, NumberRanges))
                digitCount++;
            total++;
        }

        // Treat pure digit sequences as neither language for the purpose of detection.
        int scriptChars = chineseCount + latinCount;
        if (scriptChars == 0)
            return new LanguageDetectionResult(Language.Unknown, 1.0, 0, 0, digitCount);

        double chineseRatio = (double)chineseCount / scriptChars;
        double latinRatio = (double)latinCount / scriptChars;

        double confidence = Math.Max(chineseRatio, latinRatio);

        Language lang = confidence switch
        {
            // If one script dominates clearly.
            >= 0.85 when chineseRatio > latinRatio => Language.Chinese,
            >= 0.85 when latinRatio > chineseRatio => Language.English,
            // Mixed content.
            _ when chineseRatio > 0.15 && latinRatio > 0.15 => Language.Mixed,
            // Neither dominant enough.
            _ when chineseRatio > 0.5 => Language.Chinese,
            _ when latinRatio > 0.5 => Language.English,
            _ => Language.Mixed
        };

        return new LanguageDetectionResult(lang, Math.Round(confidence, 3), chineseCount, latinCount, digitCount)
        {
            ChineseRatio = Math.Round(chineseRatio, 3),
            LatinRatio = Math.Round(latinRatio, 3),
        };
    }

    /// <summary>
    /// Returns true if the detected language requires CJK tokenization.
    /// </summary>
    public bool RequiresCjkTokenization(string input)
    {
        var result = Detect(input);
        return result.Language is Language.Chinese or Language.Mixed;
    }

    /// <summary>
    /// Suggests an SQL dialect based on the detected language.
    /// </summary>
    public string SuggestSqlDialect(string input)
    {
        var result = Detect(input);

        return result.Language switch
        {
            Language.Chinese or Language.Mixed => "SQL Server / PostgreSQL",
            Language.English => "Standard SQL",
            _ => "Standard SQL"
        };
    }

    private static bool IsInRanges(int codePoint, (int Start, int End)[] ranges)
    {
        foreach (var (start, end) in ranges)
        {
            if (codePoint >= start && codePoint <= end)
                return true;
        }
        return false;
    }
}

/// <summary>
/// Represents the result of a language-detection analysis.
/// </summary>
public sealed class LanguageDetectionResult
{
    public Language Language { get; }
    public double Confidence { get; }
    public int ChineseCharCount { get; }
    public int LatinCharCount { get; }
    public int DigitCount { get; }
    public double ChineseRatio { get; set; }
    public double LatinRatio { get; set; }

    public LanguageDetectionResult(
        Language language,
        double confidence,
        int chineseCharCount,
        int latinCharCount,
        int digitCount)
    {
        Language = language;
        Confidence = confidence;
        ChineseCharCount = chineseCharCount;
        LatinCharCount = latinCharCount;
        DigitCount = digitCount;
    }
}

public enum Language
{
    Unknown,
    Chinese,
    English,
    Mixed
}
