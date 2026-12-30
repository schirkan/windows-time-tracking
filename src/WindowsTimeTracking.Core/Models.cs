namespace WindowsTimeTracking.Core;

/// <summary>Wie eine Betriebssitzung beendet wurde.</summary>
public enum SessionEndKind
{
    /// <summary>Sauberes Herunterfahren (Event 6006).</summary>
    CleanShutdown,

    /// <summary>Unerwartete Beendigung, Absturzzeit aus Event 6008 ermittelt.</summary>
    UnexpectedShutdown,

    /// <summary>Herunterfahren wurde eingeleitet (Event 1074), aber nicht sauber beendet.</summary>
    InterruptedShutdown,

    /// <summary>Sitzung läuft noch.</summary>
    StillRunning,

    /// <summary>Endzeit nicht ermittelbar (Lücke im Eventlog).</summary>
    Unknown
}

/// <summary>Eine zusammenhängende Betriebszeit des Rechners.</summary>
public sealed record RunningSession(DateTime Start, DateTime End, SessionEndKind EndKind, string? Note)
{
    public TimeSpan Duration => End - Start;
}

/// <summary>Ein auf den angefragten Tag zugeschnittener Abschnitt einer Sitzung.</summary>
public sealed record DaySegment(DateTime Start, DateTime End, string? Note)
{
    public TimeSpan Duration => End - Start;
}

/// <summary>Rohes Logereignis, entkoppelt vom Eventlog-Provider (für Tests).</summary>
public sealed record RawEvent(int EventId, DateTime TimeCreated, IReadOnlyList<string> Properties, string? Message);

/// <summary>Ergebnis einer Auswertung.</summary>
public sealed record UptimeResult(
    IReadOnlyList<RunningSession> Sessions,
    IReadOnlyList<DaySegment> Segments,
    TimeSpan Total,
    DateTime? EarliestKnownBoot)
{
    public static UptimeResult Empty { get; } = new(Array.Empty<RunningSession>(), Array.Empty<DaySegment>(), TimeSpan.Zero, null);
}
