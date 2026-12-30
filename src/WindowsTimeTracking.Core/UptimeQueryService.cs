using System.Diagnostics.Eventing.Reader;

namespace WindowsTimeTracking.Core;

/// <summary>
/// Fachlicher Einstiegspunkt: ermittelt die Laufzeiten für ein Datum.
/// </summary>
/// <remarks>
/// Wird sowohl von der WinForms-Oberfläche als auch vom Selbsttest-Modus
/// (<c>--selftest</c>) verwendet, damit die Pipeline die gebaute EXE
/// tatsächlich prüfen kann.
/// </remarks>
public sealed class UptimeQueryService
{
    /// <summary>Wie weit in die Vergangenheit maximal zurückgelesen wird.</summary>
    public const int MaxLookbackDays = 400;

    private readonly EventLogSessionReader _reader;

    public UptimeQueryService() : this(new EventLogSessionReader())
    {
    }

    public UptimeQueryService(EventLogSessionReader reader)
    {
        _reader = reader;
    }

    /// <summary>
    /// Lädt die Ereignisse und berechnet die Tagesabschnitte.
    /// </summary>
    public UptimeResult Query(DateTime date)
    {
        var oldest = _reader.GetOldestEventTime();
        var from = date.AddDays(-MaxLookbackDays);
        if (oldest is not null && oldest.Value < from)
        {
            from = oldest.Value;
        }

        var to = date.AddDays(1);
        var events = _reader.ReadEvents(from, to);
        var sessions = SessionBuilder.Build(events, DateTime.Now);

        return UptimeCalculator.ForDate(sessions, date);
    }
}
