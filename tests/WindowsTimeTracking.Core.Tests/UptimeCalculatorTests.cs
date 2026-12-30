using WindowsTimeTracking.Core;

namespace WindowsTimeTracking.Core.Tests;

public class UptimeCalculatorTests
{
    private static readonly DateTime Day = new(2026, 12, 15);

    [Fact]
    public void SessionInnerhalbDesTages_WirdUnveraendertUebernommen()
    {
        var session = new RunningSession(Day.AddHours(8), Day.AddHours(12), SessionEndKind.CleanShutdown, null);

        var result = UptimeCalculator.ForDate(new[] { session }, Day);

        var segment = Assert.Single(result.Segments);
        Assert.Equal(Day.AddHours(8), segment.Start);
        Assert.Equal(Day.AddHours(12), segment.End);
        Assert.Equal(TimeSpan.FromHours(4), result.Total);
    }

    [Fact]
    public void SessionUeberMitternacht_HatAnteilAmZieltag()
    {
        var session = new RunningSession(Day.AddHours(20), Day.AddDays(1).AddHours(6), SessionEndKind.CleanShutdown, null);

        var result = UptimeCalculator.ForDate(new[] { session }, Day);

        var segment = Assert.Single(result.Segments);
        Assert.Equal(Day.AddHours(20), segment.Start);
        Assert.Equal(Day.AddDays(1), segment.End);
        Assert.Equal(TimeSpan.FromHours(4), result.Total);
    }

    [Fact]
    public void SessionAusVorherigemTag_WirdAufMitternachtZuschnitten()
    {
        var session = new RunningSession(Day.AddDays(-1).AddHours(22), Day.AddHours(6), SessionEndKind.CleanShutdown, null);

        var result = UptimeCalculator.ForDate(new[] { session }, Day);

        var segment = Assert.Single(result.Segments);
        Assert.Equal(Day, segment.Start);
        Assert.Equal(Day.AddHours(6), segment.End);
        Assert.Equal(TimeSpan.FromHours(6), result.Total);
    }

    [Fact]
    public void SessionLiegtVollstaendigAnAnderemTag_WirdAusgelassen()
    {
        var session = new RunningSession(Day.AddDays(1).AddHours(8), Day.AddDays(1).AddHours(12), SessionEndKind.CleanShutdown, null);

        var result = UptimeCalculator.ForDate(new[] { session }, Day);

        Assert.Empty(result.Segments);
        Assert.Equal(TimeSpan.Zero, result.Total);
    }

    [Fact]
    public void MehrereSitzungen_WerdenSummiert()
    {
        var sessions = new[]
        {
            new RunningSession(Day.AddHours(8), Day.AddHours(10), SessionEndKind.CleanShutdown, null),
            new RunningSession(Day.AddHours(14), Day.AddHours(17), SessionEndKind.CleanShutdown, null)
        };

        var result = UptimeCalculator.ForDate(sessions, Day);

        Assert.Equal(2, result.Segments.Count);
        Assert.Equal(TimeSpan.FromHours(5), result.Total);
    }

    [Fact]
    public void KeineSitzungen_LiefertLeeresErgebnis()
    {
        var result = UptimeCalculator.ForDate(Array.Empty<RunningSession>(), Day);

        Assert.Empty(result.Segments);
        Assert.Equal(TimeSpan.Zero, result.Total);
        Assert.Null(result.EarliestKnownBoot);
    }

    [Fact]
    public void FruehesterStart_WirdAlsEarliestKnownBootGemeldet()
    {
        var sessions = new[]
        {
            new RunningSession(Day.AddHours(8), Day.AddHours(10), SessionEndKind.CleanShutdown, null),
            new RunningSession(Day.AddDays(-3).AddHours(8), Day.AddDays(-3).AddHours(10), SessionEndKind.CleanShutdown, null)
        };

        var result = UptimeCalculator.ForDate(sessions, Day);

        Assert.Equal(Day.AddDays(-3).AddHours(8), result.EarliestKnownBoot);
    }
}
