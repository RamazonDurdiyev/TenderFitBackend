using System.Globalization;
using TenderFit.Application.Ingestion;

namespace TenderFit.Cli.Commands;

/// <summary>Human-readable summaries on standard output. Logs go to standard error.</summary>
internal static class ReportPrinter
{
    public static void Print(TextWriter output, ImportReport report)
    {
        output.WriteLine();
        output.WriteLine($"Snapshot {report.RunId} (status {report.Status}, fetched {Iso(report.FetchedAt)})");
        output.WriteLine(report.DryRun ? "DRY RUN: nothing was written." : "Import committed.");
        PrintDataset(output, "Tenders", report.Tenders, report.Written?.Tenders);
        PrintDataset(output, "Deals", report.Deals, report.Written?.Deals);
        PrintCounts(output, "Unmapped deal statuses (outcome UNKNOWN)", report.UnmappedStatuses);
        PrintCounts(output, "Unmapped currencies (currency null)", report.UnmappedCurrencies);
    }

    public static void Print(TextWriter output, ClassificationReview review)
    {
        output.WriteLine();
        output.WriteLine($"Snapshot {review.RunId}: {review.DistinctTitles} distinct titles, {review.Classified} classified, " +
                         $"{review.DistinctTitles - review.Classified} unclassified.");
        output.WriteLine("Titles per category: " + string.Join(", ", review.ByCategory.Select(pair => $"{pair.Key} {pair.Value}")));
        output.WriteLine($"Random sample of {review.Samples.Count} classified titles (seed {review.Seed}):");
        output.WriteLine();

        var number = 1;
        foreach (var sample in review.Samples)
        {
            output.WriteLine($"{number++,3}. [{string.Join(", ", sample.Categories)}] {sample.Title}");
        }
    }

    private static void PrintDataset(TextWriter output, string name, DatasetSummary summary, UpsertCounts? written)
    {
        output.WriteLine();
        output.WriteLine($"{name}: {summary.Rows} rows read, {summary.Valid} valid and unique, " +
                         $"{summary.Duplicates} duplicates dropped, {summary.SkippedTotal} skipped.");
        if (written is not null)
        {
            output.WriteLine($"  written: {written.Inserted} inserted, {written.Updated} already present (refreshed)");
        }

        foreach (var (reason, count) in summary.Skipped)
        {
            output.WriteLine($"  skipped {reason}: {count}");
        }
    }

    private static void PrintCounts(TextWriter output, string title, IReadOnlyDictionary<string, int> counts)
    {
        output.WriteLine();
        output.WriteLine(counts.Count == 0 ? $"{title}: none" : $"{title}:");
        foreach (var (value, count) in counts)
        {
            output.WriteLine($"  {count,6}  {value}");
        }
    }

    private static string Iso(DateTimeOffset instant) =>
        instant.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
}
