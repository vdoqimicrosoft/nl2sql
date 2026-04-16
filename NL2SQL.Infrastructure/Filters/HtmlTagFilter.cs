using System.Text.RegularExpressions;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Removes potentially dangerous HTML tags (FLT-002).
/// Strips script, iframe, object, embed, form, and link tags to prevent XSS injection
/// before the input is passed to any rendering or parsing layer.
/// </summary>
public partial class HtmlTagFilter
{
    // Pattern matches any opening or closing HTML tag, including self-closing forms.
    [GeneratedRegex(@"<[^>]+?>", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex HtmlTagRegex();

    // JavaScript URI schemes and event-handler attribute names used in XSS payloads.
    [GeneratedRegex(
        @"\bjavascript\s*:",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex JsSchemeRegex();

    [GeneratedRegex(
        @"\bon\w+\s*=",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex EventHandlerRegex();

    /// <summary>
    /// Removes all HTML tags and strips dangerous URI/event-Handler attributes from the input.
    /// </summary>
    /// <param name="input">Raw text that may contain HTML markup.</param>
    /// <returns>Text with HTML markup and script-injection patterns removed.</returns>
    public string RemoveHtml(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        // Step 1: Remove all HTML tags.
        var result = HtmlTagRegex().Replace(input, string.Empty);

        // Step 2: Remove javascript: URIs that might survive as plain text.
        result = JsSchemeRegex().Replace(result, string.Empty);

        // Step 3: Remove on* event handler patterns (e.g. onclick=, onerror=).
        result = EventHandlerRegex().Replace(result, string.Empty);

        return result;
    }
}
