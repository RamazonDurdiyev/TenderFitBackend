using TenderFit.Domain.Deals;
using TenderFit.Domain.Entities;

namespace TenderFit.Domain.Tests.Entities;

public sealed class EntityTests
{
    private static readonly DateTimeOffset FirstFetch = new(2026, 12, 19, 11, 27, 52, TimeSpan.Zero);

    private static TenderDetails Details(string title = "SYNTHETIC mebel") => new(
        529731, "26110012529731", title, "SYNTHETIC", "900000001", 1m, "UZS",
        new DateTimeOffset(2026, 12, 14, 18, 23, 11, TimeSpan.FromHours(5)),
        new DateTimeOffset(2026, 12, 21, 18, 23, 11, TimeSpan.FromHours(5)),
        "samarqand", "Самарқанд вилояти", null, 1, ["furniture"]);

    [Fact]
    public void Tender_Refresh_KeepsFirstSeenAt_AndMovesLastSeenAt()
    {
        var tender = Tender.Create(Details(), snapshotRunId: 1, FirstFetch);
        tender.Refresh(Details("SYNTHETIC yangi"), snapshotRunId: 2, FirstFetch.AddDays(1));

        Assert.Equal(FirstFetch, tender.FirstSeenAt);
        Assert.Equal(FirstFetch.AddDays(1), tender.LastSeenAt);
        Assert.Equal("SYNTHETIC yangi", tender.Title);
        Assert.Equal(2, tender.SnapshotRunId);
    }

    [Fact]
    public void Tender_StoresInstantsInUtc()
    {
        var tender = Tender.Create(Details(), 1, FirstFetch);
        Assert.Equal(TimeSpan.Zero, tender.EndAt.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 13, 23, 11, TimeSpan.Zero), tender.EndAt);
    }

    [Fact]
    public void Tender_Refresh_RejectsAnotherId()
    {
        var tender = Tender.Create(Details(), 1, FirstFetch);
        Assert.Throws<ArgumentException>(() => tender.Refresh(Details() with { Id = 1 }, 1, FirstFetch));
    }

    [Fact]
    public void Tender_RequiresTitle() =>
        Assert.Throws<ArgumentException>(() => Tender.Create(Details(" "), 1, FirstFetch));

    [Fact]
    public void Tender_DerivesItsSourceUrl() =>
        Assert.Equal("https://etender.uzex.uz/lot/529731", Tender.Create(Details(), 1, FirstFetch).SourceUrl);

    [Fact]
    public void Deal_DerivesSupplierKeyAndSourceUrl()
    {
        var deal = Deal.Create(
            new DealDetails(177638, 521139, null, "SYNTHETIC", "SYNTHETIC", "900000001", "VM BUSINESS OOO", null,
                1m, 1m, "UZS", 2, FirstFetch, null, DealOutcome.Concluded, ["furniture"]),
            snapshotRunId: 1);

        Assert.Equal("name:vm business ooo", deal.SupplierKey);
        Assert.Equal("https://etender.uzex.uz/lot/521139", deal.SourceUrl);
    }

    [Fact]
    public void SnapshotRun_Reimport_ChangesOnlyImportedAt()
    {
        var run = SnapshotRun.Start("run", "https://etender.uzex.uz", FirstFetch, FirstFetch);
        run.Reimport(FirstFetch.AddHours(1));
        Assert.Equal(FirstFetch, run.FetchedAt);
        Assert.Equal(FirstFetch.AddHours(1), run.ImportedAt);
    }
}
