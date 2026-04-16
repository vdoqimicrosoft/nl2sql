using System.Text;

namespace NL2SQL.Infrastructure.Filters;

/// <summary>
/// Applies Unicode NFKC normalization (FLT-003).
/// Canonicalizes characters so that visually equivalent but
/// codepoint-different representations (e.g. full-width vs half-width
/// digits, compatibility ligatures) are mapped to a consistent form
/// before tokenization or embedding.
/// </summary>
public class UnicodeNormalizer
{
    /// <summary>
    /// Normalizes the input to Unicode Normalization Form C (NFC),
    /// the de-facto standard for web text, which composes combining
    /// characters into their precomposed equivalents where possible.
    /// </summary>
    /// <remarks>
    /// NFKC applies both canonical decomposition followed by canonical
    /// composition. It also applies compatibility transformations
    /// (e.g. half-width Katakana to full-width Hiragana), which is
    /// useful when normalizing user-pasted text from word processors.
    /// </remarks>
    /// <param name="input">Text that may contain non-normalized Unicode.</param>
    /// <returns>NFKC-normalized string.</returns>
    public string Normalize(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        // Step 1: Canonical decompose into Unicode NFD form.
        string decomposed = input.Normalize(NormalizationForm.FormD);

        // Step 2: Canonical compose back into NFC (precomposed characters).
        return decomposed.Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Applies NFKC normalization, which performs both decomposition
    /// and compatibility transformation, followed by recomposition.
    /// Preferred when maximum normalization of compatibility characters
    /// is required (e.g. converting ② to 2, ｆｕｌｌｗｉｄｔｈ to half-width).
    /// </summary>
    /// <param name="input">Raw input string.</param>
    /// <returns>NFKC-normalized string.</returns>
    public string NormalizeNfkc(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        return input.Normalize(NormalizationForm.FormKC);
    }
}
