namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Enforces a configurable maximum length on input text (FLT-004).
/// Rejects inputs that exceed the limit rather than silently truncating
/// them, allowing callers to decide whether to truncate or reject a query.
/// </summary>
public class InputLengthFilter
{
    private readonly int _maxLength;
    private readonly bool _truncate;

    /// <param name="maxLength">Maximum allowed character count. Must be positive.</param>
    /// <param name="truncate">
    /// If true, silently truncate input to maxLength; if false, return null
    /// when the limit is exceeded so the caller can handle the violation.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when maxLength is not positive.</exception>
    public InputLengthFilter(int maxLength = 2000, bool truncate = false)
    {
        if (maxLength <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxLength), "Max length must be positive.");

        _maxLength = maxLength;
        _truncate = truncate;
    }

    /// <summary>
    /// Maximum allowed character count.
    /// </summary>
    public int MaxLength => _maxLength;

    /// <summary>
    /// Processes the input by either truncating or rejecting it based on configuration.
    /// </summary>
    /// <param name="input">Text to check.</param>
    /// <param name="actualLength">When the method returns, contains the actual length of the processed input.</param>
    /// <returns>The processed string, or null if the input exceeded the limit and truncation is disabled.</returns>
    public string? Filter(string input, out int actualLength)
    {
        if (string.IsNullOrEmpty(input))
        {
            actualLength = 0;
            return input;
        }

        actualLength = input.Length;

        if (input.Length <= _maxLength)
            return input;

        return _truncate ? Truncate(input, out actualLength) : null;
    }

    private string Truncate(string input, out int actualLength)
    {
        actualLength = _maxLength;
        return input[.._maxLength];
    }

    /// <summary>
    /// Validates that the input is within the allowed length without modifying it.
    /// </summary>
    /// <returns>True if the input is within limits; false otherwise.</returns>
    public bool IsValid(string? input)
    {
        return !string.IsNullOrEmpty(input) && input.Length <= _maxLength;
    }
}
