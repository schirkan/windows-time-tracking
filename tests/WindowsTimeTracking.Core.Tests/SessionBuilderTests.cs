using WindowsTimeTracking.Core;

namespace WindowsTimeTracking.Core.Tests;

public class SessionBuilderTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 12, 0, 0);

    private static RawEvent Ev(int id, DateTime time, string? message = null) => new(id, time, Array.Empty<string>(), message);

    [Fact]
    public void StartUndSauberesEnde_BildenEineSitzung()
    {
        var events = new[]
        {
            Ev(6005, new DateTime(2026, 12, 20, 8, 0, 0)),
            Ev(6006, new DateTime(2026, 12, 20, 17, 30, 0))
        };

        var sessions = SessionBuilder.Build(events, Now);

        var session = Assert.Single(sessions);
        Assert.Equal(new DateTime(2026, 12, 20, 8, 0, 0), session.Start);
        Assert.Equal(new DateTime(2026, 12, 20, 17, 30, 0), session.End);
        Assert.Equal(SessionEndKind.CleanShutdown, session.EndKind);
        Assert.Equal(TimeSpan.FromHours(9.5), session.Duration);
    }

    [Fact]
    public void LetzteSitzungOhneEndeMarker_LaeuftNoch()
    {
        var events = new[]
        {
            Ev(6005, new DateTime(2026, 12, 20, 8, 0, 0)),
            Ev(6006, new DateTime(2026, 12, 20, 17, 0, 0)),
            Ev(6005, new DateTime(2026, 12, 21, 9, 0, 0))
        };

        var sessions = SessionBuilder.Build(events, Now);

        Assert.Equal(2, sessions.Count);
        Assert.Equal(SessionEndKind.StillRunning, sessions[1].EndKind);
        Assert.Equal(Now, sessions[1].End);
    }

    [Fact]
    public void FehlendesEndeZwischenZweiStarts_WirdAlsLueckeMarkiert()
    {
        var events = new[]
        {
            Ev(6005, new DateTime(2026, 12, 20, 8, 0, 0)),
            Ev(6005, new DateTime(2026, 12, 21, 9, 0, 0))
        };

        var sessions = SessionBuilder.Build(events, Now);

        Assert.Equal(2, sessions.Count);
        Assert.Equal(SessionEndKind.Unknown, sessions[0].EndKind);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 0, 0), sessions[0].End);
    }

    [Fact]
    public void AbsturzMitLesbarerZeit_NutztDieAbsturzzeit()
    {
        var events = new[]
        {
            Ev(6005, new DateTime(2026, 12, 20, 8, 0, 0)),
            Ev(6008, new DateTime(2026, 12, 21, 9, 0, 0), "Der vorherige Systemshutdown am 20.12.2026 um 22:15:30 war unerwartet."),
            Ev(6005, new DateTime(2026, 12, 21, 9, 0, 0))
        };

        var sessions = SessionBuilder.Build(events, Now);

        var first = sessions[0];
        Assert.Equal(SessionEndKind.UnexpectedShutdown, first.EndKind);
        Assert.Equal(new DateTime(2026, 12, 20, 22, 15, 30), first.End);
    }

    [Fact]
    public void AbsturzMitUnlesbarerZeit_NaehertAnDenEventZeitstempel()
    {
        var events = new[]
        {
            Ev(6005, new DateTime(2026, 12, 20, 8, 0, 0)),
            Ev(6008, new DateTime(2026, 12, 21, 9, 0, 0), "unlesbarer Meldungstext"),
            Ev(6005, new DateTime(2026, 12, 21, 9, 0, 0))
        };

        var sessions = SessionBuilder.Build(events, Now);

        Assert.Equal(SessionEndKind.Unknown, sessions[0].EndKind);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 0, 0), sessions[0].End);
    }

    [Fact]
    public void UnrelevanteEreignisse_WerdenIgnoriert()
    {
        var events = new[]
        {
            Ev(6005, new DateTime(2026, 12, 20, 8, 0, 0)),
            Ev(1074, new DateTime(2026, 12, 20, 17, 0, 0)),
            Ev(6006, new DateTime(2026, 12, 20, 17, 30, 0))
        };

        var sessions = SessionBuilder.Build(events, Now);

        var session = Assert.Single(sessions);
        Assert.Equal(new DateTime(2026, 12, 20, 17, 30, 0), session.End);
    }

    [Fact]
    public void UnsortierteEingaben_WerdenChronologischVerarbeitet()
    {
        var events = new[]
        {
            Ev(6006, new DateTime(2026, 12, 20, 17, 30, 0)),
            Ev(6005, new DateTime(2026, 12, 20, 8, 0, 0))
        };

        var sessions = SessionBuilder.Build(events, Now);

        var session = Assert.Single(sessions);
        Assert.Equal(new DateTime(2026, 12, 20, 8, 0, 0), session.Start);
        Assert.Equal(new DateTime(2026, 12, 20, 17, 30, 0), session.End);
    }
}
