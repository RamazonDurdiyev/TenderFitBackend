using TenderFit.Application.Ingestion;
using TenderFit.TestSupport;

namespace TenderFit.Application.Tests.Ingestion;

/// <summary>A SYNTHETIC snapshot reader: rows are given directly, no files.</summary>
internal sealed class FakeSnapshotReader(string status = SnapshotManifest.CompleteStatus) : ISnapshotReader
{
    public List<MappedRow<TenderRecord>> Tenders { get; } = [];

    public List<MappedRow<DealRecord>> Deals { get; } = [];

    public Task<SnapshotManifest> OpenAsync(string? snapshot, CancellationToken cancellationToken) =>
        Task.FromResult(new SnapshotManifest(Synthetic.RunId, Synthetic.Source, status, Synthetic.FetchedAt, "SYNTHETIC", 1));

    public Task<SnapshotRows> ReadRowsAsync(SnapshotManifest manifest, CancellationToken cancellationToken) =>
        Task.FromResult(new SnapshotRows(Tenders, Deals));

    public FakeSnapshotReader WithTender(TenderRecord? record)
    {
        Tenders.Add(new MappedRow<TenderRecord>("raw/tenders/open/0001.json", Tenders.Count, record));
        return this;
    }

    public FakeSnapshotReader WithDeal(DealRecord? record)
    {
        Deals.Add(new MappedRow<DealRecord>("raw/deals-recent/latest/0001.json", Deals.Count, record));
        return this;
    }

    public static TenderRecord Tender(long? id = 529731, string? title = "SYNTHETIC Самарқанд мебел", string? displayNo = null, string? currency = "UZS") => new(
        id, displayNo ?? $"2611001{id ?? 0:D7}", title, "SYNTHETIC буюртмачи", "900000001", 1_882_100_000m, currency,
        Synthetic.FetchedAt.AddDays(-5), Synthetic.FetchedAt.AddDays(2), null, "Чилонзор тумани", 1);

    public static DealRecord Deal(long? id = 177638, string? status = "Баённома шакллантирилган", string? currency = "Сум", int? participants = 2) => new(
        id, 521139, "26110012521139", "SYNTHETIC мебел ва жиҳозлар", "SYNTHETIC буюртмачи", "900000001",
        "SYNTHETIC OOO", null, 3_606_053_595m, 3_569_992_073m, currency, participants, Synthetic.FetchedAt.AddDays(-47), status);
}

/// <summary>Records what an import would write.</summary>
internal sealed class FakeImportStore : IImportStore
{
    public SnapshotImport? Written { get; private set; }

    public Task<ImportWriteResult> WriteAsync(SnapshotImport import, CancellationToken cancellationToken)
    {
        Written = import;
        return Task.FromResult(new ImportWriteResult(new UpsertCounts(import.Tenders.Count, 0), new UpsertCounts(import.Deals.Count, 0)));
    }
}
