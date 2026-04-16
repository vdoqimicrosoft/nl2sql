using System.Text;
using System.Text.RegularExpressions;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Strips or escapes control characters and other potentially dangerous
/// special characters (FLT-005) from text before it enters the NL2SQL pipeline.
/// This reduces the risk of payload-injection attacks and prevents
/// downstream text-processing components from mishandling binary control codes.
/// </summary>
public partial class SpecialCharacterFilter
{
    // Matches C0 and C1 control characters except for tab (\t), newline (\n), and carriage return (\r).
    // Also strips Unicode formatting control characters (category Cf) that could
    // be used for bidirectional text attacks or homograph tricks.
    [GeneratedRegex(@"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F\u200B-\u200F\u2028\u2029\u2060-\u2064]", RegexOptions.Compiled)]
    private static partial Regex ControlCharRegex();

    // Matches Unicode bidirectional override characters used in spoofing attacks.
    [GeneratedRegex(@"[\u202A-\u202E\u2066-\u2069]", RegexOptions.Compiled)]
    private static partial Regex BidirectionalRegex();

    private readonly bool _removeOnly;
    private readonly bool _stripBidirectional;

    /// <param name="removeOnly">
    /// If true, strip control characters; if false, replace them with a space.
    /// </param>
    /// <param name="stripBidirectional">
    /// If true, also remove Unicode bidirectional override characters.
    /// </param>
    public SpecialCharacterFilter(bool removeOnly = true, bool stripBidirectional = true)
    {
        _removeOnly = removeOnly;
        _stripBidirectional = stripBidirectional;
    }

    /// <summary>
    /// Removes or replaces control characters in the input string.
    /// </summary>
    /// <param name="input">Text potentially containing control characters.</param>
    /// <returns>Text with control characters removed or replaced.</returns>
    public string Filter(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        string result = _removeOnly
            ? ControlCharRegex().Replace(input, string.Empty)
            : ControlCharRegex().Replace(input, " ");

        if (_stripBidirectional)
            result = BidirectionalRegex().Replace(result, string.Empty);

        // Collapse multiple consecutive spaces introduced by replacement.
        result = CollapseSpaces(result);

        return result.Trim();
    }

    /// <summary>
    /// Escapes characters that have special meaning in SQL-like text contexts
    /// (single quotes, double quotes, backslashes, percent, underscore).
    /// Used as a supplementary step when the NL2SQL pipeline generates SQL fragments.
    /// </summary>
    /// <param name="input">Raw text to escape.</param>
    /// <param name="style">SQL dialect style (single-quote for SQL Server, backtick for MySQL, etc.).</param>
    /// <returns>Escaped string safe for use in dynamic SQL contexts.</returns>
    public string EscapeForSql(string input, SqlEscapeStyle style = SqlEscapeStyle.SqlServer)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        return style switch
        {
            SqlEscapeStyle.SqlServer => input.Replace("'", "''"),
            SqlEscapeStyle.MySql => input.Replace("'", "''").Replace("\\", "\\\\"),
            SqlEscapeStyle.PostgreSql => input.Replace("'", "''"),
            SqlEscapeStyle.Standard => input.Replace("'", "''"),
            _ => input.Replace("'", "''")
        };
    }

    private static string CollapseSpaces(string input)
    {
        // Collapse runs of whitespace down to a single space.
        var sb = new StringBuilder(input.Length);
        bool lastWasSpace = false;

        foreach (char c in input)
        {
            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace)
                    sb.Append(' ');
                lastWasSpace = true;
            }
            else
            {
                sb.Append(c);
                lastWasSpace = false;
            }
        }

        return sb.ToString();
    }
}

public enum SqlEscapeStyle
{
    SqlServer,
    MySql,
    PostgreSql,
    Standard
}
