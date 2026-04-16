using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Orchestrates the complete input-filtering pipeline for NL2SQL queries.
/// Applies filters in the following order:
/// 1. Length check (reject early for oversized inputs)
/// 2. HTML tag removal
/// 3. Control-character stripping
/// 4. Unicode normalization
/// 5. Language detection (for downstream routing)
/// 6. Intent denoising (extract core query)
/// 7. Stop-word removal
/// 8. Spell correction
/// 9. Synonym expansion
/// </summary>
public class InputFilterPipeline
{
    private readonly InputLengthFilter _lengthFilter;
    private readonly HtmlTagFilter _htmlTagFilter;
    private readonly SpecialCharacterFilter _specialCharFilter;
    private readonly UnicodeNormalizer _unicodeNormalizer;
    private readonly LanguageDetector _languageDetector;
    private readonly IntentDenoiser _intentDenoiser;
    private readonly StopWordFilter _stopWordFilter;
    private readonly SpellChecker _spellChecker;
    private readonly SynonymExpander _synonymExpander;
    private readonly ILogger<InputFilterPipeline>? _logger;

    /// <summary>
    /// Creates a pipeline with default filters.
    /// </summary>
    public InputFilterPipeline() : this(
        new InputLengthFilter(),
        new HtmlTagFilter(),
        new SpecialCharacterFilter(),
        new UnicodeNormalizer(),
        new LanguageDetector(),
        new IntentDenoiser(),
        new StopWordFilter(),
        new SpellChecker(),
        new SynonymExpander(),
        logger: null) { }

    /// <summary>
    /// Creates a pipeline with custom filter options and optional logger.
    /// </summary>
    public InputFilterPipeline(
        InputLengthFilter lengthFilter,
        HtmlTagFilter htmlTagFilter,
        SpecialCharacterFilter specialCharFilter,
        UnicodeNormalizer unicodeNormalizer,
        LanguageDetector languageDetector,
        IntentDenoiser intentDenoiser,
        StopWordFilter stopWordFilter,
        SpellChecker spellChecker,
        SynonymExpander synonymExpander,
        ILogger<InputFilterPipeline>? logger)
    {
        _lengthFilter = lengthFilter ?? throw new ArgumentNullException(nameof(lengthFilter));
        _htmlTagFilter = htmlTagFilter ?? throw new ArgumentNullException(nameof(htmlTagFilter));
        _specialCharFilter = specialCharFilter ?? throw new ArgumentNullException(nameof(specialCharFilter));
        _unicodeNormalizer = unicodeNormalizer ?? throw new ArgumentNullException(nameof(unicodeNormalizer));
        _languageDetector = languageDetector ?? throw new ArgumentNullException(nameof(languageDetector));
        _intentDenoiser = intentDenoiser ?? throw new ArgumentNullException(nameof(intentDenoiser));
        _stopWordFilter = stopWordFilter ?? throw new ArgumentNullException(nameof(stopWordFilter));
        _spellChecker = spellChecker ?? throw new ArgumentNullException(nameof(spellChecker));
        _synonymExpander = synonymExpander ?? throw new ArgumentNullException(nameof(synonymExpander));
        _logger = logger;
    }

    /// <summary>
    /// Executes the full filtering pipeline on the input and returns a comprehensive result.
    /// </summary>
    /// <param name="input">Raw user query text.</param>
    /// <returns>A <see cref="FilterPipelineResult"/> containing the processed output and metadata.</returns>
    public FilterPipelineResult Process(string input)
    {
        var result = new FilterPipelineResult { OriginalInput = input };

        if (string.IsNullOrWhiteSpace(input))
        {
            result.AddStep(nameof(InputLengthFilter), true, "Empty input skipped.");
            return result;
        }

        try
        {
            // Step 1: Length check.
            string? step1 = _lengthFilter.Filter(input, out int length);
            result.InputLength = length;
            result.MaxLength = _lengthFilter.MaxLength;

            if (step1 is null)
            {
                result.AddStep(nameof(InputLengthFilter), false, $"Input exceeds max length {_lengthFilter.MaxLength}.");
                result.ErrorMessage = "Input exceeds the maximum allowed length.";
                return result;
            }
            result.AddStep(nameof(InputLengthFilter), true, $"Length: {length}");

            // Step 2: HTML tag removal.
            string step2 = _htmlTagFilter.RemoveHtml(step1);
            bool hadHtml = step2 != step1;
            result.AddStep(nameof(HtmlTagFilter), true, hadHtml ? "Removed HTML tags" : "No HTML found");

            // Step 3: Control character removal.
            string step3 = _specialCharFilter.Filter(step2);
            result.AddStep(nameof(SpecialCharacterFilter), true, "Control characters stripped");

            // Step 4: Unicode normalization.
            string step4 = _unicodeNormalizer.Normalize(step3);
            result.AddStep(nameof(UnicodeNormalizer), true, "NFKC normalization applied");

            // Step 5: Language detection.
            var langResult = _languageDetector.Detect(step4);
            result.DetectedLanguage = langResult.Language;
            result.LanguageConfidence = langResult.Confidence;
            result.AddStep(nameof(LanguageDetector), true, $"{langResult.Language} (confidence: {langResult.Confidence:P0})");

            // Step 6: Intent denoising.
            var denoiseResult = _intentDenoiser.Denoise(step4);
            result.RemovedSegments = denoiseResult.RemovedSegments;
            result.IntentDensity = denoiseResult.RetentionPercent;
            result.HasIntent = denoiseResult.HasIntent;
            string step6 = denoiseResult.CoreIntent;
            result.AddStep(nameof(IntentDenoiser), true,
                $"Retention: {denoiseResult.RetentionPercent:F1}%, segments removed: {denoiseResult.RemovedSegments.Count}");

            // Step 7: Stop-word removal.
            string step7 = _stopWordFilter.Filter(step6);
            result.AddStep(nameof(StopWordFilter), true, step7 != step6 ? "Stop words removed" : "No stop words found");

            // Step 8: Spell correction.
            string step8 = _spellChecker.Correct(step7);
            var corrections = _spellChecker.GetChanges(step7);
            result.SpellCorrections = corrections;
            result.AddStep(nameof(SpellChecker), true,
                corrections.Count > 0
                    ? $"Corrected {corrections.Count} word(s)"
                    : "No corrections needed");

            // Step 9: Synonym expansion.
            string step9 = _synonymExpander.Expand(step8);
            result.MatchedSynonyms = _synonymExpander.GetMatchedCanonical(step8);
            result.FinalOutput = step9;
            result.AddStep(nameof(SynonymExpander), true,
                result.MatchedSynonyms.Count > 0
                    ? $"Expanded: {string.Join(", ", result.MatchedSynonyms)}"
                    : "No synonyms matched");

            result.Success = true;
            _logger?.LogDebug("InputFilterPipeline processed input successfully: {OriginalLength} -> {FinalLength}",
                input.Length, step9.Length);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "InputFilterPipeline failed for input length {Length}", input?.Length ?? 0);
            result.AddStep("Pipeline", false, $"Exception: {ex.Message}");
            result.ErrorMessage = ex.Message;
        }

        return result;
    }

    /// <summary>
    /// Quick sanitization that applies only the core security filters
    /// (HTML, control chars, length) without expensive NLP steps.
    /// Suitable for high-throughput, low-latency paths.
    /// </summary>
    public string QuickSanitize(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        string step1 = _lengthFilter.Filter(input, out _) ?? input[.._lengthFilter.MaxLength];
        string step2 = _htmlTagFilter.RemoveHtml(step1);
        string step3 = _specialCharFilter.Filter(step2);
        return _unicodeNormalizer.Normalize(step3);
    }
}

/// <summary>
/// Aggregates the outcome of a full pipeline run.
/// </summary>
public sealed class FilterPipelineResult
{
    public string OriginalInput { get; init; } = string.Empty;
    public string? FinalOutput { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public int InputLength { get; set; }
    public int MaxLength { get; set; }
    public Language DetectedLanguage { get; set; }
    public double LanguageConfidence { get; set; }
    public IReadOnlyList<string> RemovedSegments { get; set; } = Array.Empty<string>();
    public double IntentDensity { get; set; }
    public bool HasIntent { get; set; }
    public IReadOnlyList<(string Original, string Corrected)> SpellCorrections { get; set; } = Array.Empty<(string, string)>();
    public IReadOnlyList<string> MatchedSynonyms { get; set; } = Array.Empty<string>();
    public List<FilterStep> Steps { get; } = new();

    public void AddStep(string filterName, bool passed, string detail)
    {
        Steps.Add(new FilterStep(filterName, passed, detail));
    }

    /// <summary>
    /// Number of filter stages that passed.
    /// </summary>
    public int PassedCount => Steps.Count(s => s.Passed);

    /// <summary>
    /// Number of filter stages that failed.
    /// </summary>
    public int FailedCount => Steps.Count(s => !s.Passed);
}

/// <summary>
/// Represents a single filter stage within the pipeline.
/// </summary>
public sealed class FilterStep
{
    public string FilterName { get; }
    public bool Passed { get; }
    public string Detail { get; }
    public DateTime Timestamp { get; }

    public FilterStep(string filterName, bool passed, string detail)
    {
        FilterName = filterName;
        Passed = passed;
        Detail = detail;
        Timestamp = DateTime.UtcNow;
    }
}
