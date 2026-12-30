namespace WindowsTimeTracking.Core;

/// <summary>
/// Schneidet Betriebssitzungen auf einen Tag zu und summiert die Laufzeit.
/// </summary>
public static class UptimeCalculator
{
    /// <summary>
    /// Liefert die Abschnitte, die am angegebenen Tag in Betrieb waren.
    /// </summary>
    public static UptimeResult ForDate(IReadOnlyList<RunningSession> sessions, DateTime date)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var segments = new List<DaySegment>();
        foreach (var session in sessions)
        {
            var start = session.Start < dayStart ? dayStart : session.Start;
            var end = session.End > dayEnd ? dayEnd : session.End;

            if (end <= start)
            {
                continue;
            }

            segments.Add(new DaySegment(start, end, session.Note));
        }

        var total = TimeSpan.Zero;
        foreach (var segment in segments)
        {
            total += segment.Duration;
        }

        var earliestBoot = sessions.Count > 0 ? sessions.Min(s => s.Start) : (DateTime?)null;
        return new UptimeResult(sessions, segments, total, earliestBoot);
    }
}
