using TenderFit.Domain.Classification;
using TenderFit.Domain.Currencies;
using TenderFit.Domain.Deals;
using TenderFit.Domain.Entities;
using TenderFit.Domain.Regions;

namespace TenderFit.Application.Ingestion;

/// <summary>Row counts of one dataset.</summary>
/// <param name="Rows">Raw rows read.</param>
/// <param name="Valid">Unique valid rows, i.e. what is written.</param>
/// <param name="Duplicates">Repeated rows dropped (the source repeats rows across pages and queries).</param>
/// <param name="Skipped">Invalid rows, by reason.</param>
public sealed record DatasetSummary(int Rows, int Valid, int Duplicates, IReadOnlyDictionary<SkipReason, int> Skipped)
{
    /// <summary>All skipped rows.</summary>
    public int SkippedTotal => Skipped.Values.Sum();
}

/// <summary>The domain data of a snapshot, plus what could not be mapped.</summary>
public sealed record ConversionResult(
    IReadOnlyList<TenderDetails> Tenders,
    IReadOnlyList<DealDetails> Deals,
    DatasetSummary TenderSummary,
    DatasetSummary DealSummary,
    IReadOnlyDictionary<string, int> UnmappedStatuses,
    IReadOnlyDictionary<string, int> UnmappedCurrencies);

/// <summary>
/// Turns mapped rows into domain data: validates required fields, dedupes by source id
/// (first occurrence wins, in manifest order, so the result is deterministic), classifies
/// titles, and derives region, outcome and ISO currency.
/// </summary>
internal sealed class SnapshotConverter(TitleClassifier classifier)
{
    /// <summary>Label for a status or currency that is missing altogether.</summary>
    public const string Missing = "(missing)";

    public ConversionResult Convert(SnapshotRows rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var unmappedStatuses = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var unmappedCurrencies = new SortedDictionary<string, int>(StringComparer.Ordinal);

        var (tenders, tenderSummary) = ConvertTenders(rows.Tenders, unmappedCurrencies);
        var (deals, dealSummary) = ConvertDeals(rows.Deals, unmappedStatuses, unmappedCurrencies);
        return new ConversionResult(tenders, deals, tenderSummary, dealSummary, unmappedStatuses, unmappedCurrencies);
    }

    private (List<TenderDetails>, DatasetSummary) ConvertTenders(
        IReadOnlyList<MappedRow<TenderRecord>> rows,
        IDictionary<string, int> unmappedCurrencies)
    {
        var tally = new Tally();
        var seenIds = new HashSet<long>();
        var seenDisplayNos = new HashSet<string>(StringComparer.Ordinal);
        List<TenderDetails> result = [];

        foreach (var row in rows)
        {
            tally.Rows++;
            if (row.Record is not { } record)
            {
                tally.Skip(SkipReason.Malformed);
                continue;
            }

            if (BuildTender(record, out var reason) is not { } details)
            {
                tally.Skip(reason);
                continue;
            }

            if (!seenIds.Add(details.Id))
            {
                tally.Duplicates++;
                continue;
            }

            if (!seenDisplayNos.Add(details.DisplayNo))
            {
                tally.Skip(SkipReason.DuplicateDisplayNo);
                continue;
            }

            if (details.Currency is null)
            {
                Count(unmappedCurrencies, record.CurrencyCode ?? Missing);
            }

            result.Add(details);
        }

        return (result, tally.ToSummary(result.Count));
    }

    private (List<DealDetails>, DatasetSummary) ConvertDeals(
        IReadOnlyList<MappedRow<DealRecord>> rows,
        IDictionary<string, int> unmappedStatuses,
        IDictionary<string, int> unmappedCurrencies)
    {
        var tally = new Tally();
        var seenIds = new HashSet<long>();
        List<DealDetails> result = [];

        foreach (var row in rows)
        {
            tally.Rows++;
            if (row.Record is not { } record)
            {
                tally.Skip(SkipReason.Malformed);
                continue;
            }

            if (BuildDeal(record, out var reason) is not { } details)
            {
                tally.Skip(reason);
                continue;
            }

            if (!seenIds.Add(details.Id))
            {
                tally.Duplicates++;
                continue;
            }

            if (!DealOutcomeMapper.IsMapped(record.StatusName))
            {
                Count(unmappedStatuses, record.StatusName ?? Missing);
            }

            if (details.Currency is null)
            {
                Count(unmappedCurrencies, record.CurrencyName ?? Missing);
            }

            result.Add(details);
        }

        return (result, tally.ToSummary(result.Count));
    }

    /// <summary>Builds the tender, or returns <see langword="null"/> with the reason it is invalid.</summary>
    private TenderDetails? BuildTender(TenderRecord record, out SkipReason reason)
    {
        reason = default; // Meaningful only when null is returned.
        if (record.Id is not { } id || id <= 0)
        {
            reason = SkipReason.MissingId;
            return null;
        }

        if (record.DisplayNo is not { } displayNo)
        {
            reason = SkipReason.MissingDisplayNo;
            return null;
        }

        if (record.Title is not { } title)
        {
            reason = SkipReason.MissingTitle;
            return null;
        }

        if (record.StartAt is not { } startAt || record.EndAt is not { } endAt)
        {
            reason = SkipReason.MissingDates;
            return null;
        }

        if (record.CustomerName is not { } customerName || record.CustomerTin is not { } customerTin)
        {
            reason = SkipReason.MissingCustomer;
            return null;
        }

        if (record.EstimatedCost is not { } cost)
        {
            reason = SkipReason.MissingCost;
            return null;
        }

        return new TenderDetails(
            id,
            displayNo,
            title,
            customerName,
            customerTin,
            cost,
            CurrencyNormalizer.Normalize(record.CurrencyCode),
            startAt,
            endAt,
            RegionResolver.Resolve(record.RegionName, record.DistrictName),
            record.RegionName,
            record.DistrictName,
            record.TypeId,
            classifier.Classify(title));
    }

    /// <summary>Builds the deal, or returns <see langword="null"/> with the reason it is invalid.</summary>
    private DealDetails? BuildDeal(DealRecord record, out SkipReason reason)
    {
        reason = default; // Meaningful only when null is returned.
        if (record.Id is not { } id || id <= 0)
        {
            reason = SkipReason.MissingId;
            return null;
        }

        if (record.Title is not { } title)
        {
            reason = SkipReason.MissingTitle;
            return null;
        }

        if (record.DealAt is not { } dealAt)
        {
            reason = SkipReason.MissingDates;
            return null;
        }

        if (record.CustomerName is not { } customerName || record.CustomerTin is not { } customerTin)
        {
            reason = SkipReason.MissingCustomer;
            return null;
        }

        if (record.ParticipantsCount is < 0)
        {
            reason = SkipReason.InvalidParticipants;
            return null;
        }

        return new DealDetails(
            id,
            record.TradeId,
            record.DisplayNo,
            title,
            customerName,
            customerTin,
            record.ProviderName,
            record.ProviderTin,
            record.StartCost,
            record.DealCost,
            CurrencyNormalizer.Normalize(record.CurrencyName),
            record.ParticipantsCount,
            dealAt,
            record.StatusName,
            DealOutcomeMapper.Map(record.StatusName),
            classifier.Classify(title));
    }

    private static void Count(IDictionary<string, int> counts, string key) =>
        counts[key] = counts.TryGetValue(key, out var count) ? count + 1 : 1;

    private sealed class Tally
    {
        private readonly SortedDictionary<SkipReason, int> _skipped = [];

        public int Rows { get; set; }

        public int Duplicates { get; set; }

        public void Skip(SkipReason reason) => _skipped[reason] = _skipped.GetValueOrDefault(reason) + 1;

        public DatasetSummary ToSummary(int valid) => new(Rows, valid, Duplicates, _skipped);
    }
}
