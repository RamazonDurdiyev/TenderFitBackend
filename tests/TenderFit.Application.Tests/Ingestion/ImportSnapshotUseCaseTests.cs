using Microsoft.Extensions.Logging.Abstractions;
using TenderFit.Application.Ingestion;
using TenderFit.Domain.Deals;
using TenderFit.TestSupport;

namespace TenderFit.Application.Tests.Ingestion;

public sealed class ImportSnapshotUseCaseTests
{
    private static readonly ImportOptions Default = new(null, AllowPartial: false, DryRun: false);

    private static ImportSnapshotUseCase UseCase(FakeSnapshotReader reader, FakeImportStore store) =>
        new(reader, store, TimeProvider.System, NullLogger<ImportSnapshotUseCase>.Instance);

    [Fact]
    public async Task Import_RefusesAnIncompleteSnapshot()
    {
        var store = new FakeImportStore();
        var exception = await Assert.ThrowsAsync<SnapshotException>(() =>
            UseCase(new FakeSnapshotReader("stopped"), store).ExecuteAsync(Default, CancellationToken.None));

        Assert.Contains("--allow-partial", exception.Message, StringComparison.Ordinal);
        Assert.Null(store.Written);
    }

    [Fact]
    public async Task Import_AcceptsAnIncompleteSnapshot_WhenAllowed()
    {
        var store = new FakeImportStore();
        var report = await UseCase(new FakeSnapshotReader("stopped").WithTender(FakeSnapshotReader.Tender()), store)
            .ExecuteAsync(Default with { AllowPartial = true }, CancellationToken.None);

        Assert.Equal("stopped", report.Status);
        Assert.NotNull(store.Written);
    }

    [Fact]
    public async Task Import_DerivesCategoriesRegionCurrencyAndOutcome()
    {
        var store = new FakeImportStore();
        var reader = new FakeSnapshotReader().WithTender(FakeSnapshotReader.Tender()).WithDeal(FakeSnapshotReader.Deal());

        await UseCase(reader, store).ExecuteAsync(Default, CancellationToken.None);

        var tender = Assert.Single(store.Written!.Tenders);
        Assert.Equal(["furniture"], tender.Categories);
        Assert.Equal("toshkent-sh", tender.RegionKey); // no region, Tashkent-city district
        Assert.Equal("UZS", tender.Currency);

        var deal = Assert.Single(store.Written.Deals);
        Assert.Equal(DealOutcome.Concluded, deal.Outcome);
        Assert.Equal("UZS", deal.Currency);
        Assert.Equal(Synthetic.FetchedAt, store.Written.FetchedAt);
    }

    [Fact]
    public async Task Import_SkipsInvalidRows_WithReasons_AndNeverGuesses()
    {
        var reader = new FakeSnapshotReader()
            .WithTender(null)
            .WithTender(FakeSnapshotReader.Tender(id: null))
            .WithTender(FakeSnapshotReader.Tender(title: null))
            .WithTender(FakeSnapshotReader.Tender() with { EndAt = null })
            .WithTender(FakeSnapshotReader.Tender(id: 2) with { CustomerTin = null })
            .WithTender(FakeSnapshotReader.Tender(id: 3) with { EstimatedCost = null })
            .WithDeal(FakeSnapshotReader.Deal(participants: -1))
            .WithDeal(FakeSnapshotReader.Deal() with { DealAt = null });

        var report = await UseCase(reader, new FakeImportStore()).ExecuteAsync(Default, CancellationToken.None);

        Assert.Equal(0, report.Tenders.Valid);
        Assert.Equal(1, report.Tenders.Skipped[SkipReason.Malformed]);
        Assert.Equal(1, report.Tenders.Skipped[SkipReason.MissingId]);
        Assert.Equal(1, report.Tenders.Skipped[SkipReason.MissingTitle]);
        Assert.Equal(1, report.Tenders.Skipped[SkipReason.MissingDates]);
        Assert.Equal(1, report.Tenders.Skipped[SkipReason.MissingCustomer]);
        Assert.Equal(1, report.Tenders.Skipped[SkipReason.MissingCost]);
        Assert.Equal(1, report.Deals.Skipped[SkipReason.InvalidParticipants]);
        Assert.Equal(1, report.Deals.Skipped[SkipReason.MissingDates]);
    }

    [Fact]
    public async Task Import_DedupesBySourceId_FirstOccurrenceWins()
    {
        var store = new FakeImportStore();
        var reader = new FakeSnapshotReader()
            .WithDeal(FakeSnapshotReader.Deal(participants: 2))
            .WithDeal(FakeSnapshotReader.Deal(participants: 7))
            .WithTender(FakeSnapshotReader.Tender())
            .WithTender(FakeSnapshotReader.Tender())
            .WithTender(FakeSnapshotReader.Tender(id: 99))                                                    // another lot
            .WithTender(FakeSnapshotReader.Tender(id: 100, displayNo: FakeSnapshotReader.Tender().DisplayNo)); // another id, taken display no

        var report = await UseCase(reader, store).ExecuteAsync(Default, CancellationToken.None);

        Assert.Equal(1, report.Deals.Duplicates);
        Assert.Equal(2, Assert.Single(store.Written!.Deals).ParticipantsCount);
        Assert.Equal(1, report.Tenders.Duplicates);
        Assert.Equal(1, report.Tenders.Skipped[SkipReason.DuplicateDisplayNo]);
        Assert.Equal(2, report.Tenders.Valid);
    }

    [Fact]
    public async Task Import_ReportsUnmappedStatusesAndCurrencies()
    {
        var reader = new FakeSnapshotReader()
            .WithDeal(FakeSnapshotReader.Deal(1, status: "Янги ҳолат", currency: "Тенге"))
            .WithDeal(FakeSnapshotReader.Deal(2, status: null))
            .WithTender(FakeSnapshotReader.Tender(currency: "KZT"));

        var report = await UseCase(reader, new FakeImportStore()).ExecuteAsync(Default, CancellationToken.None);

        Assert.Equal(1, report.UnmappedStatuses["Янги ҳолат"]);
        Assert.Equal(1, report.UnmappedStatuses["(missing)"]);
        Assert.Equal(1, report.UnmappedCurrencies["Тенге"]);
        Assert.Equal(1, report.UnmappedCurrencies["KZT"]);
    }

    [Fact]
    public async Task Import_DryRun_WritesNothing()
    {
        var store = new FakeImportStore();
        var report = await UseCase(new FakeSnapshotReader().WithTender(FakeSnapshotReader.Tender()), store)
            .ExecuteAsync(Default with { DryRun = true }, CancellationToken.None);

        Assert.True(report.DryRun);
        Assert.Null(report.Written);
        Assert.Null(store.Written);
        Assert.Equal(1, report.Tenders.Valid);
    }

    [Fact]
    public async Task Import_CountsSkippedRowsOnTheRun()
    {
        var store = new FakeImportStore();
        await UseCase(new FakeSnapshotReader().WithTender(null).WithDeal(null).WithDeal(FakeSnapshotReader.Deal()), store)
            .ExecuteAsync(Default, CancellationToken.None);

        Assert.Equal(2, store.Written!.SkippedCount);
    }

    [Fact]
    public async Task ClassificationReview_IsDeterministicForASeed()
    {
        var reader = new FakeSnapshotReader();
        for (var id = 1; id <= 40; id++)
        {
            reader.WithTender(FakeSnapshotReader.Tender(id, title: $"SYNTHETIC mebel {id}"));
        }

        reader.WithTender(FakeSnapshotReader.Tender(99, title: "SYNTHETIC avtobus"));
        var useCase = new ReviewClassificationUseCase(reader);

        var first = await useCase.ExecuteAsync(null, 30, 7, CancellationToken.None);
        var second = await useCase.ExecuteAsync(null, 30, 7, CancellationToken.None);

        Assert.Equal(30, first.Samples.Count);
        Assert.Equal(first.Samples.Select(sample => sample.Title), second.Samples.Select(sample => sample.Title));
        Assert.Equal(41, first.DistinctTitles);
        Assert.Equal(40, first.Classified);
        Assert.Equal(40, first.ByCategory["furniture"]);
    }
}
