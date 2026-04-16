namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Configuration options for the input-filter pipeline.
/// Bound from appsettings.json under the "InputFilters" section.
/// </summary>
public sealed class InputFilterOptions
{
    public const string SectionName = "InputFilters";

    /// <summary>
    /// Maximum allowed character length for user queries.
    /// Inputs exceeding this limit are rejected.
    /// </summary>
    public int MaxInputLength { get; set; } = 2000;

    /// <summary>
    /// If true, silently truncate inputs that exceed the max length
    /// rather than rejecting them outright.
    /// </summary>
    public bool TruncateOversizedInput { get; set; } = false;

    /// <summary>
    /// If true, also remove Unicode bidirectional override characters (FLT-005).
    /// Recommended for security-sensitive deployments.
    /// </summary>
    public bool StripBidirectionalChars { get; set; } = true;

    /// <summary>
    /// If true, removes English filler words (FLT-006) in addition to Chinese ones.
    /// </summary>
    public bool RemoveEnglishFillers { get; set; } = true;

    /// <summary>
    /// If true, strips parenthetical remarks during intent denoising (FLT-009).
    /// </summary>
    public bool StripParentheticalRemarks { get; set; } = true;

    /// <summary>
    /// If true, applies spell correction (FLT-007) to the input.
    /// </summary>
    public bool EnableSpellCorrection { get; set; } = true;

    /// <summary>
    /// If true, applies synonym expansion (FLT-008) to the input.
    /// </summary>
    public bool EnableSynonymExpansion { get; set; } = true;

    /// <summary>
    /// If true, applies language detection (FLT-010) during filtering.
    /// </summary>
    public bool EnableLanguageDetection { get; set; } = true;

    /// <summary>
    /// If true, applies intent denoising (FLT-009) during filtering.
    /// </summary>
    public bool EnableIntentDenoising { get; set; } = true;

    /// <summary>
    /// Domain-specific stop words to remove in addition to the built-in list.
    /// </summary>
    public List<string> CustomStopWords { get; set; } = new();

    /// <summary>
    /// Custom intent lead words that signal a data-retrieval query.
    /// </summary>
    public List<string> CustomIntentWords { get; set; } = new();
}
