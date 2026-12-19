using TenderFit.Application.Abstractions;
using TenderFit.Domain.Entities;

namespace TenderFit.TestSupport;

/// <summary>Shared state behind the in-memory repositories.</summary>
public sealed class InMemoryDatabase
{
    /// <summary>Imported snapshots.</summary>
    public List<SnapshotInfo> Snapshots { get; } = [];

    /// <summary>Lots.</summary>
    public List<Tender> Tenders { get; } = [];

    /// <summary>Deals.</summary>
    public List<Deal> Deals { get; } = [];

    /// <summary>Whether the "database" answers.</summary>
    public bool IsUp { get; set; } = true;

    /// <summary>Adds the synthetic snapshot, so use cases have a data state.</summary>
    public InMemoryDatabase WithSnapshot(DateTimeOffset? fetchedAt = null)
    {
        Snapshots.Add(new SnapshotInfo(Synthetic.RunId, Synthetic.Source, fetchedAt ?? Synthetic.FetchedAt));
        return this;
    }

    internal void EnsureUp()
    {
        if (!IsUp)
        {
            throw new InvalidOperationException("SYNTHETIC: the in-memory database is down.");
        }
    }
}
