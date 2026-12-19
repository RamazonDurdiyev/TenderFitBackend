using TenderFit.Application.Common;
using TenderFit.TestSupport;

namespace TenderFit.Application.Tests.Common;

public sealed class DataStateProviderTests
{
    [Fact]
    public async Task GetAsync_Throws_WhenNothingImported()
    {
        var services = new TestServices(new InMemoryDatabase());
        await Assert.ThrowsAsync<NoDataException>(() => services.DataState.GetAsync(CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_FreezesNowAtFetchTime_InSnapshotMode()
    {
        var state = await new TestServices().DataState.GetAsync(CancellationToken.None);
        Assert.Equal(Synthetic.FetchedAt, state.Now);
        Assert.Equal(Synthetic.FetchedAt, state.DataAsOf);
        Assert.Equal(Synthetic.RunId, state.RunId);
    }

    [Fact]
    public async Task GetAsync_UsesTheTimeProvider_InSystemMode()
    {
        var real = new DateTimeOffset(2027, 1, 5, 8, 0, 0, TimeSpan.FromHours(5));
        var services = new TestServices(clock: ClockSettings.System, time: new FixedTimeProvider(real));

        var state = await services.DataState.GetAsync(CancellationToken.None);

        Assert.Equal(real, state.Now);
        Assert.Equal(TimeSpan.Zero, state.Now.Offset);
    }

    [Fact]
    public async Task GetAsync_UsesTheConfiguredInstant_InFixedMode()
    {
        var fixedAt = new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);
        var state = await new TestServices(clock: ClockSettings.Fixed(fixedAt)).DataState.GetAsync(CancellationToken.None);
        Assert.Equal(fixedAt, state.Now);
    }

    [Fact]
    public async Task GetAsync_PicksTheMostRecentlyFetchedSnapshot()
    {
        var database = new InMemoryDatabase().WithSnapshot(Synthetic.FetchedAt.AddDays(-1)).WithSnapshot();
        var state = await new TestServices(database).DataState.GetAsync(CancellationToken.None);
        Assert.Equal(Synthetic.FetchedAt, state.DataAsOf);
    }

    [Fact]
    public void TimeWindow_ExcludesStart_IncludesEnd()
    {
        var window = TimeWindow.MonthsBefore(Synthetic.FetchedAt, 12);
        Assert.False(window.Contains(Synthetic.FetchedAt.AddMonths(-12)));
        Assert.True(window.Contains(Synthetic.FetchedAt.AddMonths(-12).AddTicks(1)));
        Assert.True(window.Contains(Synthetic.FetchedAt));
        Assert.False(window.Contains(Synthetic.FetchedAt.AddTicks(1)));
    }
}
