using TenderFit.Domain.Common;
using TenderFit.Domain.Deals;

namespace TenderFit.Domain.Entities;

/// <summary>The data of a completed deal as read from one snapshot, with derived fields already computed.</summary>
/// <param name="Id">Source deal id.</param>
/// <param name="TradeId">The lot the deal came from; its page is the deal's source link.</param>
/// <param name="DisplayNo">Display number of that lot.</param>
/// <param name="Title">Lot title (the source calls it <c>category_name</c>).</param>
/// <param name="CustomerName">Buyer name.</param>
/// <param name="CustomerTin">Buyer TIN.</param>
/// <param name="ProviderName">Winning supplier name.</param>
/// <param name="ProviderTin">Winning supplier TIN; missing on about 2% of deals.</param>
/// <param name="StartCost">Starting price.</param>
/// <param name="DealCost">Final price.</param>
/// <param name="Currency">ISO 4217, or <see langword="null"/> when unrecognised.</param>
/// <param name="ParticipantsCount">Number of bidders, when known.</param>
/// <param name="DealAt">When the deal was made.</param>
/// <param name="StatusRaw">Source status text.</param>
/// <param name="Outcome">Outcome derived from <paramref name="StatusRaw"/>.</param>
/// <param name="Categories">Classifier output; empty means unclassified.</param>
public sealed record DealDetails(
    long Id,
    long? TradeId,
    string? DisplayNo,
    string Title,
    string CustomerName,
    string CustomerTin,
    string? ProviderName,
    string? ProviderTin,
    decimal? StartCost,
    decimal? DealCost,
    string? Currency,
    int? ParticipantsCount,
    DateTimeOffset DealAt,
    string? StatusRaw,
    DealOutcome Outcome,
    IReadOnlyList<string> Categories);

/// <summary>A completed deal: the history behind competition and buyer statistics.</summary>
public sealed class Deal
{
    private Deal()
    {
    }

    /// <summary>Source deal id.</summary>
    public long Id { get; private set; }

    /// <summary>The lot (trade) the deal came from.</summary>
    public long? TradeId { get; private set; }

    /// <summary>Display number of that lot.</summary>
    public string? DisplayNo { get; private set; }

    /// <summary>Lot title.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Buyer name.</summary>
    public string CustomerName { get; private set; } = string.Empty;

    /// <summary>Buyer TIN.</summary>
    public string CustomerTin { get; private set; } = string.Empty;

    /// <summary>Winning supplier name.</summary>
    public string? ProviderName { get; private set; }

    /// <summary>Winning supplier TIN.</summary>
    public string? ProviderTin { get; private set; }

    /// <summary>Supplier identity: TIN, else <c>name:</c> + normalised name; <see langword="null"/> when neither exists.</summary>
    public string? SupplierKey { get; private set; }

    /// <summary>Starting price.</summary>
    public decimal? StartCost { get; private set; }

    /// <summary>Final price.</summary>
    public decimal? DealCost { get; private set; }

    /// <summary>ISO 4217 code, or <see langword="null"/> when unrecognised.</summary>
    public string? Currency { get; private set; }

    /// <summary>Number of bidders, when known.</summary>
    public int? ParticipantsCount { get; private set; }

    /// <summary>When the deal was made (UTC).</summary>
    public DateTimeOffset DealAt { get; private set; }

    /// <summary>Source status text.</summary>
    public string? StatusRaw { get; private set; }

    /// <summary>Outcome derived from the status.</summary>
    public DealOutcome Outcome { get; private set; }

    /// <summary>Category ids from the title classifier; empty means unclassified.</summary>
    public string[] Categories { get; private set; } = [];

    /// <summary>The snapshot this row was last imported from.</summary>
    public int SnapshotRunId { get; private set; }

    /// <summary>The public page of the deal's lot, when the trade id is known.</summary>
    public string? SourceUrl => TradeId is { } tradeId ? SourceUrls.Lot(tradeId) : null;

    /// <summary>Creates a deal from a snapshot.</summary>
    public static Deal Create(DealDetails details, int snapshotRunId)
    {
        var deal = new Deal();
        deal.Refresh(details, snapshotRunId);
        return deal;
    }

    /// <summary>Overwrites the data with a later (or the same) snapshot's copy.</summary>
    public void Refresh(DealDetails details, int snapshotRunId)
    {
        ArgumentNullException.ThrowIfNull(details);
        if (Id != 0 && Id != details.Id)
        {
            throw new ArgumentException($"Deal {Id} cannot take the data of deal {details.Id}.", nameof(details));
        }

        if (details.ParticipantsCount is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(details), details.ParticipantsCount, "Participants count cannot be negative.");
        }

        Id = Guard.PositiveId(details.Id, nameof(details.Id));
        TradeId = details.TradeId;
        DisplayNo = details.DisplayNo;
        Title = Guard.Required(details.Title, nameof(details.Title));
        CustomerName = Guard.Required(details.CustomerName, nameof(details.CustomerName));
        CustomerTin = Guard.Required(details.CustomerTin, nameof(details.CustomerTin));
        ProviderName = details.ProviderName;
        ProviderTin = details.ProviderTin;
        SupplierKey = Deals.SupplierKey.From(details.ProviderTin, details.ProviderName);
        StartCost = details.StartCost;
        DealCost = details.DealCost;
        Currency = details.Currency;
        ParticipantsCount = details.ParticipantsCount;
        DealAt = Guard.Utc(details.DealAt);
        StatusRaw = details.StatusRaw;
        Outcome = details.Outcome;
        Categories = [.. details.Categories];
        SnapshotRunId = snapshotRunId;
    }
}
