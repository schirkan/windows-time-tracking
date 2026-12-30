namespace WindowsTimeTracking.Core;

/// <summary>
/// Bildet aus Logereignissen Betriebssitzungen (Anschalten bis Ausschalten).
/// </summary>
/// <remarks>
/// Reiner Algorithmus ohne Eventlog-Zugriff – dadurch direkt testbar.
/// </remarks>
public static class SessionBuilder
{
    public const int EventIdServiceStarted = 6005;
    public const int EventIdServiceStopped = 6006;
    public const int EventIdUnexpectedShutdown = 6008;

    /// <summary>
    /// Erzeugt Sitzungen aus den chronologisch sortierten Ereignissen.
    /// </summary>
    /// <param name="events">Ereignisse (6005/6006/6008) in beliebiger Reihenfolge.</param>
    /// <param name="now">Referenzzeitpunkt für laufende Sitzungen.</param>
    public static IReadOnlyList<RunningSession> Build(IEnumerable<RawEvent> events, DateTime now)
    {
        var ordered = events
            .Where(e => e.EventId is EventIdServiceStarted or EventIdServiceStopped or EventIdUnexpectedShutdown)
            .OrderBy(e => e.TimeCreated)
            .ToList();

        var starts = ordered
            .Where(e => e.EventId == EventIdServiceStarted)
            .Select(e => e.TimeCreated)
            .ToList();

        var shutdowns = BuildShutdownMarkers(ordered);

        var sessions = new List<RunningSession>();
        for (var i = 0; i < starts.Count; i++)
        {
            var start = starts[i];
            var nextStart = i + 1 < starts.Count ? starts[i + 1] : (DateTime?)null;

            // Erster Shutdown-Marker nach dem Start und noch vor dem nächsten Start.
            var shutdown = shutdowns.FirstOrDefault(s =>
                s.Time > start && (nextStart is null || s.Time <= nextStart.Value));

            if (shutdown is not null)
            {
                sessions.Add(new RunningSession(start, shutdown.Time, shutdown.Kind, shutdown.Note));
                continue;
            }

            if (nextStart is null)
            {
                // Letzte Sitzung: läuft noch (oder der Log endet ohne Ende-Marker).
                sessions.Add(new RunningSession(start, now, SessionEndKind.StillRunning, null));
                continue;
            }

            // Lücke im Log: Absturzzeit nicht ermittelbar.
            sessions.Add(new RunningSession(
                start,
                nextStart.Value,
                SessionEndKind.Unknown,
                "Kein sauberer Shutdown protokolliert – Absturzzeit nicht ermittelbar."));
        }

        return sessions;
    }

    private static List<ShutdownMarker> BuildShutdownMarkers(List<RawEvent> ordered)
    {
        var markers = new List<ShutdownMarker>();

        foreach (var ev in ordered)
        {
            switch (ev.EventId)
            {
                case EventIdServiceStopped:
                    markers.Add(new ShutdownMarker(ev.TimeCreated, SessionEndKind.CleanShutdown, null));
                    break;

                case EventIdUnexpectedShutdown:
                    var crashTime = CrashTimeParser.Parse(ev.Message);
                    if (crashTime is not null)
                    {
                        markers.Add(new ShutdownMarker(crashTime.Value, SessionEndKind.UnexpectedShutdown, "Unerwartetes Herunterfahren (Event 6008)."));
                    }
                    else
                    {
                        // Zeitstempel des 6008 ist der nächste Start → nur Näherung.
                        markers.Add(new ShutdownMarker(ev.TimeCreated, SessionEndKind.Unknown, "Unerwartetes Herunterfahren (Event 6008) – Absturzzeit nicht lesbar, Endzeit genähert."));
                    }

                    break;
            }
        }

        return markers;
    }

    private sealed record ShutdownMarker(DateTime Time, SessionEndKind Kind, string? Note);
}
