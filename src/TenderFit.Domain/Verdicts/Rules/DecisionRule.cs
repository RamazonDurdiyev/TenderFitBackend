namespace TenderFit.Domain.Verdicts.Rules;

/// <summary>
/// Combines signals into a verdict; the first matching rule wins (spec 7.6):
/// any BLOCK gives KIRMA; 2+ WARN or 3+ UNKNOWN give EHTIYOT_BOL; otherwise KIR.
/// </summary>
internal static class DecisionRule
{
    public static Verdict Decide(IReadOnlyCollection<Signal> signals)
    {
        if (signals.Any(signal => signal.Status == SignalStatus.Block))
        {
            return Verdict.Kirma;
        }

        var warnings = signals.Count(signal => signal.Status == SignalStatus.Warn);
        var unknowns = signals.Count(signal => signal.Status == SignalStatus.Unknown);
        return warnings >= Thresholds.Decision.CautionMinWarn || unknowns >= Thresholds.Decision.CautionMinUnknown
            ? Verdict.EhtiyotBol
            : Verdict.Kir;
    }
}
