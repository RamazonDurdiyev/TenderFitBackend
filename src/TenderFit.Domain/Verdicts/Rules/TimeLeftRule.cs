using TenderFit.Domain.Common;
using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Verdicts.Rules;

/// <summary>
/// GOOD with at least 5 days left; WARN from 1 day up to 5; BLOCK under 1 day or once the
/// deadline has passed. Not a data claim, so it has no sample size.
/// </summary>
internal static class TimeLeftRule
{
    public static Signal Evaluate(LotFacts lot, DateTimeOffset now)
    {
        var evidence = new Evidence(
            [new EvidenceFact(Uz.Text("evidence.deadline"), UzFormat.DateTime(lot.EndAt))],
            [new SourceLink(Uz.Text("evidence.lotPage"), SourceUrls.Lot(lot.Id))]);

        var remaining = lot.EndAt - now;
        if (remaining <= TimeSpan.Zero)
        {
            return SignalFactory.Create(SignalKey.TimeLeft, SignalStatus.Block, "signal.timeLeft.closed", [], evidence, null);
        }

        if (remaining < Thresholds.TimeLeft.WarnMin)
        {
            return SignalFactory.Create(
                SignalKey.TimeLeft,
                SignalStatus.Block,
                "signal.timeLeft.block",
                new() { ["hours"] = (int)remaining.TotalHours },
                evidence,
                null);
        }

        var (status, reasonKey) = remaining < Thresholds.TimeLeft.GoodMin
            ? (SignalStatus.Warn, "signal.timeLeft.warn")
            : (SignalStatus.Good, "signal.timeLeft.good");

        return SignalFactory.Create(
            SignalKey.TimeLeft,
            status,
            reasonKey,
            new() { ["days"] = (int)remaining.TotalDays },
            evidence,
            null);
    }
}
