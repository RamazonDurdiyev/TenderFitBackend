using TenderFit.Domain.Classification;

namespace TenderFit.Application.Ingestion;

/// <summary>A title and the categories the classifier gave it.</summary>
public sealed record ClassifiedTitle(string Title, IReadOnlyList<string> Categories);

/// <summary>A seeded random sample of classified titles, for manual review of the dictionary.</summary>
/// <param name="RunId">The snapshot reviewed.</param>
/// <param name="DistinctTitles">Distinct tender and deal titles in it.</param>
/// <param name="Classified">How many of them got at least one category.</param>
/// <param name="ByCategory">Titles per category id (a title can count in several).</param>
/// <param name="Seed">The seed; the same seed and snapshot always give the same sample.</param>
/// <param name="Samples">The sample.</param>
public sealed record ClassificationReview(
    string RunId,
    int DistinctTitles,
    int Classified,
    IReadOnlyDictionary<string, int> ByCategory,
    int Seed,
    IReadOnlyList<ClassifiedTitle> Samples);

/// <summary>
/// Samples classified titles straight from a snapshot (no database needed), so the
/// dictionary can be reviewed by a person (spec 6, the <c>classify:review</c> deliverable).
/// </summary>
public sealed class ReviewClassificationUseCase(ISnapshotReader reader)
{
    /// <summary>Default sample size.</summary>
    public const int DefaultCount = 30;

    /// <summary>Default seed.</summary>
    public const int DefaultSeed = 20261219;

    /// <summary>Builds the review.</summary>
    public async Task<ClassificationReview> ExecuteAsync(
        string? snapshot,
        int count,
        int seed,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        var manifest = await reader.OpenAsync(snapshot, cancellationToken);
        var rows = await reader.ReadRowsAsync(manifest, cancellationToken);

        // Ordinal sort before shuffling: the sample depends on the seed only, not on file order.
        var titles = rows.Tenders.Select(row => row.Record?.Title)
            .Concat(rows.Deals.Select(row => row.Record?.Title))
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        var classified = titles
            .Select(title => new ClassifiedTitle(title, TitleClassifier.Default.Classify(title)))
            .Where(item => item.Categories.Count > 0)
            .ToArray();

        var byCategory = CategoryCatalog.All.ToDictionary(
            category => category.Id,
            category => classified.Count(item => item.Categories.Contains(category.Id)));

        var sample = classified.ToArray();
        new Random(seed).Shuffle(sample);

        return new ClassificationReview(
            manifest.RunId,
            titles.Length,
            classified.Length,
            byCategory,
            seed,
            [.. sample.Take(count)]);
    }
}
