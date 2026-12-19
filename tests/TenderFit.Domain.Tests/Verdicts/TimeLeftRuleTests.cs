using TenderFit.Domain.Verdicts;
using static TenderFit.Domain.Tests.Verdicts.SyntheticEngine;

namespace TenderFit.Domain.Tests.Verdicts;

public sealed class TimeLeftRuleTests
{
    private static readonly TimeSpan OneMs = TimeSpan.FromMilliseconds(1);

    [Fact]
    public void TimeLeft_IsGood_AtExactlyFiveDays() =>
        Assert.Equal(SignalStatus.Good, StatusFor(TimeSpan.FromDays(5)));

    [Fact]
    public void TimeLeft_IsWarn_AtFiveDaysMinusOneMillisecond() =>
        Assert.Equal(SignalStatus.Warn, StatusFor(TimeSpan.FromDays(5) - OneMs));

    [Fact]
    public void TimeLeft_IsWarn_AtExactlyOneDay() =>
        Assert.Equal(SignalStatus.Warn, StatusFor(TimeSpan.FromDays(1)));

    [Fact]
    public void TimeLeft_IsBlock_AtOneDayMinusOneMillisecond() =>
        Assert.Equal(SignalStatus.Block, StatusFor(TimeSpan.FromDays(1) - OneMs));

    [Fact]
    public void TimeLeft_IsBlockClosed_WhenDeadlineEqualsNow()
    {
        var signal = SignalFor(TimeSpan.Zero);
        Assert.Equal(SignalStatus.Block, signal.Status);
        Assert.Equal("signal.timeLeft.closed", signal.ReasonKey);
    }

    [Fact]
    public void TimeLeft_IsBlockClosed_WhenDeadlinePassed() =>
        Assert.Equal("signal.timeLeft.closed", SignalFor(TimeSpan.FromHours(-3)).ReasonKey);

    [Fact]
    public void TimeLeft_ReportsFlooredDays_InReason()
    {
        var signal = SignalFor(TimeSpan.FromDays(2) + TimeSpan.FromHours(23));
        Assert.Equal(2, signal.ReasonParams["days"]);
        Assert.Equal("Ariza topshirishga 2 kun qoldi.", signal.ReasonUz);
    }

    [Fact]
    public void TimeLeft_ReportsHours_WhenUnderOneDay()
    {
        var signal = SignalFor(TimeSpan.FromHours(7.9));
        Assert.Equal("signal.timeLeft.block", signal.ReasonKey);
        Assert.Equal(7, signal.ReasonParams["hours"]);
    }

    [Fact]
    public void TimeLeft_IsNotADataClaim_AndLinksTheLotPage()
    {
        var signal = SignalFor(TimeSpan.FromDays(3));
        Assert.Null(signal.SampleSize);
        Assert.Equal("https://etender.uzex.uz/lot/529731", Assert.Single(signal.Evidence.Sources).Url);
        Assert.Contains(signal.Evidence.Facts, fact => fact.LabelUz == "Tugash vaqti");
    }

    [Fact]
    public void TimeLeft_ShowsDeadlineInTashkentTime()
    {
        // SYNTHETIC: 13:23 UTC is 18:23 in Tashkent (spec 8.6 example).
        var lot = Lot() with { EndAt = new DateTimeOffset(2026, 12, 21, 13, 23, 11, TimeSpan.Zero) };
        var signal = Evaluate(lot: lot).Signal(SignalKey.TimeLeft);
        Assert.Equal("21.12.2026 18:23", signal.Evidence.Facts[0].Value);
    }

    private static SignalStatus StatusFor(TimeSpan timeLeft) => SignalFor(timeLeft).Status;

    private static Signal SignalFor(TimeSpan timeLeft) =>
        Evaluate(lot: Lot(timeLeft: timeLeft)).Signal(SignalKey.TimeLeft);
}
