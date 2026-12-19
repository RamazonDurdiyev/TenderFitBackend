namespace TenderFit.Domain.Verdicts;

/// <summary>A link to a public source page that backs a claim.</summary>
public sealed record SourceLink(string LabelUz, string Url);

/// <summary>One labelled fact shown as evidence.</summary>
public sealed record EvidenceFact(string LabelUz, string Value);

/// <summary>What a signal rests on: facts and links to their sources.</summary>
public sealed record Evidence(IReadOnlyList<EvidenceFact> Facts, IReadOnlyList<SourceLink> Sources)
{
    /// <summary>No facts, no sources.</summary>
    public static Evidence None { get; } = new([], []);
}

/// <summary>One evaluated signal.</summary>
/// <param name="Key">Which signal.</param>
/// <param name="Status">Its status.</param>
/// <param name="ReasonKey">i18n key of the reason, e.g. <c>signal.budget.warn</c>.</param>
/// <param name="ReasonParams">Values of the reason's placeholders (strings and numbers only).</param>
/// <param name="ReasonUz">The reason rendered in Uzbek.</param>
/// <param name="Evidence">Facts and sources behind the reason.</param>
/// <param name="SampleSize">Size of the data behind a data claim; <see langword="null"/> when the signal is not one.</param>
public sealed record Signal(
    SignalKey Key,
    SignalStatus Status,
    string ReasonKey,
    IReadOnlyDictionary<string, object> ReasonParams,
    string ReasonUz,
    Evidence Evidence,
    int? SampleSize);

/// <summary>A general piece of advice shown with every verdict.</summary>
public sealed record ChecklistItem(string Key, string TextUz, ChecklistScope Scope);

/// <summary>How many signals have each status.</summary>
public sealed record SignalCounts(int Good, int Warn, int Block, int Unknown);

/// <summary>The engine's output for one lot and one profile.</summary>
/// <param name="Verdict">The overall answer.</param>
/// <param name="Signals">Always six, in <see cref="SignalKey"/> order.</param>
/// <param name="Checklist">General advice, deposit item included.</param>
/// <param name="CompetitionLevel"><see langword="null"/> when competition is UNKNOWN.</param>
public sealed record Evaluation(
    Verdict Verdict,
    IReadOnlyList<Signal> Signals,
    IReadOnlyList<ChecklistItem> Checklist,
    CompetitionLevel? CompetitionLevel)
{
    /// <summary>How many signals have each status.</summary>
    public SignalCounts Counts => new(
        Signals.Count(signal => signal.Status == SignalStatus.Good),
        Signals.Count(signal => signal.Status == SignalStatus.Warn),
        Signals.Count(signal => signal.Status == SignalStatus.Block),
        Signals.Count(signal => signal.Status == SignalStatus.Unknown));
}
