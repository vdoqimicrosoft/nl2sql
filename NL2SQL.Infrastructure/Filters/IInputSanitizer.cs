namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Input sanitization contract - normalizes and cleans user-provided text
/// before it reaches downstream NL2SQL processing components.
/// </summary>
public interface IInputSanitizer
{
    /// <summary>
    /// Performs full sanitization pipeline: HTML removal, Unicode normalization,
    /// length enforcement, and control character stripping.
    /// </summary>
    /// <param name="input">Raw user input.</param>
    /// <returns>Sanitized string safe for downstream processing.</returns>
    string Sanitize(string input);
}
