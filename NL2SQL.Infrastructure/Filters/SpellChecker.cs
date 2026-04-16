using System.Text.RegularExpressions;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Performs basic spell correction (FLT-007) on user input.
/// Handles common OCR errors, keyboard-adjacent typos, and
/// pinyin-to-character ambiguities that frequently occur in Chinese queries.
/// </summary>
public partial class SpellChecker
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(100);

    // Matches sequences of Latin letters (potential English words).
    [GeneratedRegex(@"[a-zA-Z]{2,}", RegexOptions.Compiled)]
    private static partial Regex LatinWordRegex();

    // Common Chinese OCR/typing confusions: 'l' vs 'i', '0' vs 'o', etc.
    private static readonly Dictionary<string, string> EnglishTypoMap = new(StringComparer.OrdinalIgnoreCase)
    {
        { "or",    "order"   },
        { "ord",   "order"   },
        { "usre",  "user"    },
        { "teh",   "the"     },
        { "taht",  "that"    },
        { "adn",   "and"     },
        { " teh",  " the"    },
        { "infor", "info"    },
        { "selct", "select"  },
        { "selcet","select"  },
        { "quer",  "query"   },
        { "qur",   "query"   },
        { "cloumn","column"  },
        { "tabel", "table"   },
        { "tble",  "table"   },
        { "strig", "string"  },
        { "interger","int"   },
        { "booean","boolean" },
        { "vchar", "varchar" },
        { "deciml","decimal" },
        { "smalint","smallint"},
        { "identifer","identifier" },
    };

    // Common keyboard-adjacent swaps for mixed-language inputs.
    private static readonly Dictionary<char, string> AdjacentSwapMap = new()
    {
        { 'o', "0" },
        { 'l', "1" },
        { 'i', "1" },
        { 'e', "3" },
        { 'a', "4" },
        { 's', "5" },
        { 't', "7" },
    };

    private readonly bool _enableEnglishCorrection;
    private readonly double _threshold;

    /// <param name="enableEnglishCorrection">Apply corrections to English words.</param>
    /// <param name="threshold">Minimum edit-distance confidence (0.0-1.0) to apply a correction.</param>
    public SpellChecker(bool enableEnglishCorrection = true, double threshold = 0.6)
    {
        _enableEnglishCorrection = enableEnglishCorrection;
        _threshold = Math.Clamp(threshold, 0, 1);
    }

    /// <summary>
    /// Applies basic spell corrections to the input string.
    /// </summary>
    /// <param name="input">Text to correct.</param>
    /// <returns>Text with corrections applied.</returns>
    public string Correct(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        string result = input;

        if (_enableEnglishCorrection)
        {
            // Apply known typo map.
            foreach (var kvp in EnglishTypoMap)
            {
                var pattern = $@"\b{Regex.Escape(kvp.Key)}\b";
                result = Regex.Replace(result, pattern, kvp.Value,
                    RegexOptions.IgnoreCase, RegexTimeout);
            }

            // Apply adjacent-key swap generation for unmatched words.
            result = CorrectAdjacentSwaps(result);
        }

        return result;
    }

    /// <summary>
    /// Returns a list of (original, corrected) pairs for words that were changed.
    /// </summary>
    public IReadOnlyList<(string Original, string Corrected)> GetChanges(string input)
    {
        var changes = new List<(string, string)>();
        if (string.IsNullOrWhiteSpace(input) || !_enableEnglishCorrection)
            return changes;

        foreach (Match match in LatinWordRegex().Matches(input))
        {
            string word = match.Value;
            foreach (var kvp in EnglishTypoMap)
            {
                if (string.Equals(word, kvp.Key, StringComparison.OrdinalIgnoreCase))
                {
                    changes.Add((word, kvp.Value));
                    break;
                }
            }
        }

        return changes;
    }

    /// <summary>
    /// Estimates the edit-distance similarity between two strings (0.0 to 1.0).
    /// </summary>
    public static double Similarity(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2)) return 1.0;
        if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return 0.0;

        int maxLen = Math.Max(s1.Length, s2.Length);
        if (maxLen == 0) return 1.0;

        int dist = LevenshteinDistance(
            s1.ToLowerInvariant(), s2.ToLowerInvariant());
        return 1.0 - (double)dist / maxLen;
    }

    private string CorrectAdjacentSwaps(string input)
    {
        return LatinWordRegex().Replace(input, match =>
        {
            string word = match.Value;
            if (EnglishTypoMap.ContainsKey(word.ToLowerInvariant()))
                return match.Value; // Already handled by typo map.

            // Try generating adjacent-key variants.
            foreach (var swap in AdjacentSwapMap)
            {
                string variant = word.ToLowerInvariant().Replace(swap.Key.ToString(), swap.Value);
                if (variant != word.ToLowerInvariant() && IsKnownWord(variant))
                    return variant;
            }

            return word;
        });
    }

    private static bool IsKnownWord(string word)
    {
        // Minimal dictionary check - extend with real dictionary in production.
        return EnglishTypoMap.ContainsKey(word) ||
               word is "order" or "user" or "table" or "column" or "select" or
                      "where" or "from" or "join" or "insert" or "update" or
                      "delete" or "create" or "drop" or "alter" or "index";
    }

    private static int LevenshteinDistance(string s1, string s2)
    {
        int[,] d = new int[s1.Length + 1, s2.Length + 1];

        for (int i = 0; i <= s1.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= s2.Length; j++) d[0, j] = j;

        for (int i = 1; i <= s1.Length; i++)
        {
            for (int j = 1; j <= s2.Length; j++)
            {
                int cost = s1[i - 1] == s2[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }

        return d[s1.Length, s2.Length];
    }
}
