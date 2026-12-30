using WindowsTimeTracking.Core;

namespace WindowsTimeTracking.Core.Tests;

/// <summary>
/// Integrationstest gegen das echte System-Eventlog des laufenden Rechners.
/// </summary>
public class EventLogIntegrationTests
{
    [Fact]
    public void LiestEreignisseAusDemSystemlog()
    {
        var reader = new EventLogSessionReader();
        var to = DateTime.Now;
        var from = to.AddDays(-30);

        var events = reader.ReadEvents(from, to);

        Assert.NotNull(events);
        Assert.All(events, e => Assert.InRange(e.TimeCreated, from.AddDays(-1), to.AddDays(1)));
    }

    [Fact]
    public void BautSitzungenUndBerechnetTageslaufzeit()
    {
        var reader = new EventLogSessionReader();
        var to = DateTime.Now;
        var from = to.AddDays(-30);

        var events = reader.ReadEvents(from, to);
        var sessions = SessionBuilder.Build(events, DateTime.Now);
        var result = UptimeCalculator.ForDate(sessions, DateTime.Today);

        Assert.NotNull(result.Segments);
        Assert.True(result.Total >= TimeSpan.Zero);
    }

    [Fact]
    public void LiefertDenAeltestenLogeintrag()
    {
        var reader = new EventLogSessionReader();

        var oldest = reader.GetOldestEventTime();

        Assert.True(oldest is null || oldest.Value <= DateTime.Now);
    }
}
