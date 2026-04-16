using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Extension methods for registering the input-filter pipeline
/// with the Microsoft.Extensions.DependencyInjection container.
/// </summary>
public static class InputFilterServiceExtensions
{
    /// <summary>
    /// Registers all input-filter services (FLT-001 through FLT-010) with the DI container.
    /// </summary>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <param name="configureOptions">Optional action to configure <see cref="InputFilterOptions"/>.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddInputFilters(
        this IServiceCollection services,
        Action<InputFilterOptions>? configureOptions = null)
    {
        if (configureOptions is not null)
            services.Configure(configureOptions);
        else
            services.AddOptions<InputFilterOptions>();

        // Register individual filter components.
        services.AddSingleton<HtmlTagFilter>();
        services.AddSingleton<UnicodeNormalizer>();
        services.AddSingleton<InputLengthFilter>(sp =>
        {
            var opts = sp.GetService<IOptions<InputFilterOptions>>();
            var maxLen = opts?.Value.MaxInputLength ?? 2000;
            var truncate = opts?.Value.TruncateOversizedInput ?? false;
            return new InputLengthFilter(maxLen, truncate);
        });

        services.AddSingleton<SpecialCharacterFilter>(sp =>
        {
            var opts = sp.GetService<IOptions<InputFilterOptions>>();
            var stripBiDi = opts?.Value.StripBidirectionalChars ?? true;
            return new SpecialCharacterFilter(removeOnly: true, stripBidirectional: stripBiDi);
        });

        services.AddSingleton<LanguageDetector>();
        services.AddSingleton<IntentDenoiser>(sp =>
        {
            var opts = sp.GetService<IOptions<InputFilterOptions>>();
            var customWords = opts?.Value.CustomIntentWords;
            var stripParen = opts?.Value.StripParentheticalRemarks ?? true;
            return new IntentDenoiser(customIntentWords: customWords, stripParenthetical: stripParen);
        });

        services.AddSingleton<StopWordFilter>(sp =>
        {
            var opts = sp.GetService<IOptions<InputFilterOptions>>();
            var customStops = opts?.Value.CustomStopWords;
            var removeEnglish = opts?.Value.RemoveEnglishFillers ?? true;
            return new StopWordFilter(customStopWords: customStops, removeEnglishFillers: removeEnglish);
        });

        services.AddSingleton<SpellChecker>(sp =>
        {
            var opts = sp.GetService<IOptions<InputFilterOptions>>();
            var enabled = opts?.Value.EnableSpellCorrection ?? true;
            return new SpellChecker(enableEnglishCorrection: enabled);
        });

        services.AddSingleton<SynonymExpander>();

        // Register the pipeline as a scoped service (allows per-request state if needed).
        services.AddScoped<InputFilterPipeline>();

        return services;
    }
}
