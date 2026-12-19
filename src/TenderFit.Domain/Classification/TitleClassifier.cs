using System.Text.RegularExpressions;
using TenderFit.Domain.Common;

namespace TenderFit.Domain.Classification;

/// <summary>
/// Deterministic title classifier. A title is normalised, then dictionary stems are matched
/// at word starts; weak matches are dropped when an exclusion matches. The result lists
/// every matching category in dictionary order; an empty list means "unclassified".
/// </summary>
public sealed class TitleClassifier
{
    // A stem starts a word when it follows the start of the text or any character that is
    // not a letter, digit or apostrophe ("o'rindiq" must not match inside "bo'rindiq").
    private const string WordStart = @"(?:^|[^\p{L}\p{N}'])";
    private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.Compiled;

    private readonly IReadOnlyList<CompiledCategory> _categories;

    /// <summary>Compiles <paramref name="definitions"/> once; the instance is immutable and thread-safe.</summary>
    public TitleClassifier(IEnumerable<CategoryDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        _categories = [.. definitions.Select(Compile)];
    }

    /// <summary>A classifier over <see cref="CategoryCatalog.All"/>.</summary>
    public static TitleClassifier Default { get; } = new(CategoryCatalog.All);

    /// <summary>Returns the ids of every category the title belongs to; empty when none.</summary>
    public IReadOnlyList<string> Classify(string? title)
    {
        var text = TextNormalizer.Normalize(title);
        if (text.Length == 0)
        {
            return [];
        }

        return [.. _categories.Where(category => category.Matches(text)).Select(category => category.Id)];
    }

    private static CompiledCategory Compile(CategoryDefinition definition) => new(
        definition.Id,
        Strong: [.. definition.Strong.Select(StemPattern)],
        Weak: [.. definition.Weak.Select(StemPattern)],
        Exclusions: [.. definition.Exclusions.Select(TextNormalizer.Normalize)],
        ExclusionPatterns: [.. definition.ExclusionPatterns.Select(pattern => new Regex(pattern, Options))]);

    private static Regex StemPattern(string stem)
    {
        // Normalisation trims, so a term's meaningful trailing space ("non ") is restored.
        var normalized = TextNormalizer.Normalize(stem) + (stem.EndsWith(' ') ? " " : string.Empty);
        return new Regex(WordStart + Regex.Escape(normalized), Options);
    }

    private sealed record CompiledCategory(
        string Id,
        IReadOnlyList<Regex> Strong,
        IReadOnlyList<Regex> Weak,
        IReadOnlyList<string> Exclusions,
        IReadOnlyList<Regex> ExclusionPatterns)
    {
        public bool Matches(string text)
        {
            if (Strong.Any(pattern => pattern.IsMatch(text)))
            {
                return true;
            }

            return Weak.Any(pattern => pattern.IsMatch(text)) && !IsExcluded(text);
        }

        private bool IsExcluded(string text) =>
            Exclusions.Any(term => text.Contains(term, StringComparison.Ordinal))
            || ExclusionPatterns.Any(pattern => pattern.IsMatch(text));
    }
}
