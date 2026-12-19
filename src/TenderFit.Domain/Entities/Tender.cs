using TenderFit.Domain.Common;

namespace TenderFit.Domain.Entities;

/// <summary>The data of a tender as read from one snapshot, with derived fields already computed.</summary>
/// <param name="Id">Source id (stable).</param>
/// <param name="DisplayNo">14-digit display number.</param>
/// <param name="Title">Lot title, trimmed.</param>
/// <param name="CustomerName">Buyer name.</param>
/// <param name="CustomerTin">Buyer TIN.</param>
/// <param name="EstimatedCost">Lot budget in <paramref name="Currency"/>.</param>
/// <param name="Currency">ISO 4217, or <see langword="null"/> when the source code was not recognised.</param>
/// <param name="StartAt">Publication time.</param>
/// <param name="EndAt">Application deadline.</param>
/// <param name="RegionKey">Derived region; <see langword="null"/> means unknown.</param>
/// <param name="RegionRaw">Source region text, trimmed.</param>
/// <param name="DistrictRaw">Source district text, trimmed.</param>
/// <param name="TypeId">Procedure type: 1 competitive selection, 2 tender.</param>
/// <param name="Categories">Classifier output; empty means unclassified.</param>
public sealed record TenderDetails(
    long Id,
    string DisplayNo,
    string Title,
    string CustomerName,
    string CustomerTin,
    decimal EstimatedCost,
    string? Currency,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    string? RegionKey,
    string? RegionRaw,
    string? DistrictRaw,
    int? TypeId,
    IReadOnlyList<string> Categories);

/// <summary>An open (or recently open) lot. Keyed by the source id, so imports upsert it.</summary>
public sealed class Tender
{
    private Tender()
    {
    }

    /// <summary>Source id.</summary>
    public long Id { get; private set; }

    /// <summary>14-digit display number. Unique.</summary>
    public string DisplayNo { get; private set; } = string.Empty;

    /// <summary>Lot title.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Buyer name.</summary>
    public string CustomerName { get; private set; } = string.Empty;

    /// <summary>Buyer TIN.</summary>
    public string CustomerTin { get; private set; } = string.Empty;

    /// <summary>Lot budget in <see cref="Currency"/>.</summary>
    public decimal EstimatedCost { get; private set; }

    /// <summary>ISO 4217 code, or <see langword="null"/> when unrecognised.</summary>
    public string? Currency { get; private set; }

    /// <summary>Publication time (UTC).</summary>
    public DateTimeOffset StartAt { get; private set; }

    /// <summary>Application deadline (UTC).</summary>
    public DateTimeOffset EndAt { get; private set; }

    /// <summary>Derived region key; <see langword="null"/> means unknown.</summary>
    public string? RegionKey { get; private set; }

    /// <summary>Source region text.</summary>
    public string? RegionRaw { get; private set; }

    /// <summary>Source district text, shown as-is.</summary>
    public string? DistrictRaw { get; private set; }

    /// <summary>Procedure type: 1 competitive selection, 2 tender.</summary>
    public int? TypeId { get; private set; }

    /// <summary>Category ids from the title classifier; empty means unclassified.</summary>
    public string[] Categories { get; private set; } = [];

    /// <summary>The snapshot this row was last imported from.</summary>
    public int SnapshotRunId { get; private set; }

    /// <summary>Fetch time of the first snapshot that contained the lot. Never changes.</summary>
    public DateTimeOffset FirstSeenAt { get; private set; }

    /// <summary>Fetch time of the latest snapshot that contained the lot.</summary>
    public DateTimeOffset LastSeenAt { get; private set; }

    /// <summary>The public lot page.</summary>
    public string SourceUrl => SourceUrls.Lot(Id);

    /// <summary>Creates a tender first seen in the snapshot fetched at <paramref name="seenAt"/>.</summary>
    public static Tender Create(TenderDetails details, int snapshotRunId, DateTimeOffset seenAt)
    {
        var tender = new Tender { FirstSeenAt = Guard.Utc(seenAt) };
        tender.Refresh(details, snapshotRunId, seenAt);
        return tender;
    }

    /// <summary>
    /// Overwrites the data with a later (or the same) snapshot's copy. <see cref="FirstSeenAt"/>
    /// is kept, which is what makes re-importing the same snapshot a no-op.
    /// </summary>
    public void Refresh(TenderDetails details, int snapshotRunId, DateTimeOffset seenAt)
    {
        ArgumentNullException.ThrowIfNull(details);
        if (Id != 0 && Id != details.Id)
        {
            throw new ArgumentException($"Tender {Id} cannot take the data of tender {details.Id}.", nameof(details));
        }

        Id = Guard.PositiveId(details.Id, nameof(details.Id));
        DisplayNo = Guard.Required(details.DisplayNo, nameof(details.DisplayNo));
        Title = Guard.Required(details.Title, nameof(details.Title));
        CustomerName = Guard.Required(details.CustomerName, nameof(details.CustomerName));
        CustomerTin = Guard.Required(details.CustomerTin, nameof(details.CustomerTin));
        EstimatedCost = details.EstimatedCost;
        Currency = details.Currency;
        StartAt = Guard.Utc(details.StartAt);
        EndAt = Guard.Utc(details.EndAt);
        RegionKey = details.RegionKey;
        RegionRaw = details.RegionRaw;
        DistrictRaw = details.DistrictRaw;
        TypeId = details.TypeId;
        Categories = [.. details.Categories];
        SnapshotRunId = snapshotRunId;
        LastSeenAt = Guard.Utc(seenAt);
    }
}
