using System.Diagnostics.Eventing.Reader;

namespace WindowsTimeTracking.Core;

/// <summary>
/// Liest die relevanten Ereignisse aus dem Windows-Systemprotokoll.
/// </summary>
public sealed class EventLogSessionReader
{
    private const string SystemLogName = "System";

    /// <summary>
    /// Liest 6005/6006/6008 aus dem Systemlog im Zeitfenster.
    /// </summary>
    /// <param name="from">Beginn des Fensters (inklusive).</param>
    /// <param name="to">Ende des Fensters (exklusive).</param>
    public IReadOnlyList<RawEvent> ReadEvents(DateTime from, DateTime to)
    {
        var query = new EventLogQuery(SystemLogName, PathType.LogName,
            $"*[System[(EventID={SessionBuilder.EventIdServiceStarted} or EventID={SessionBuilder.EventIdServiceStopped} or EventID={SessionBuilder.EventIdUnexpectedShutdown}) and TimeCreated[@SystemTime>='{ToSystemTime(from)}' and @SystemTime<='{ToSystemTime(to)}']]]")
        {
            ReverseDirection = false,
            TolerateQueryErrors = false
        };

        var events = new List<RawEvent>();
        using var reader = new EventLogReader(query);

        for (EventRecord? record = reader.ReadEvent(); record is not null; record = reader.ReadEvent())
        {
            using (record)
            {
                var properties = new List<string>();
                if (record.Properties is not null)
                {
                    foreach (var property in record.Properties)
                    {
                        properties.Add(property.Value?.ToString() ?? string.Empty);
                    }
                }

                events.Add(new RawEvent(
                    record.Id,
                    record.TimeCreated?.ToLocalTime() ?? DateTime.MinValue,
                    properties,
                    SafeFormatDescription(record)));
            }
        }

        return events;
    }

    /// <summary>
    /// Liefert den Zeitpunkt des ältesten Events im Systemlog, um die Grenze
    /// der Log-Rotation zu bestimmen.
    /// </summary>
    public DateTime? GetOldestEventTime()
    {
        // Ohne ReverseDirection liefert der Reader die ältesten Ereignisse zuerst.
        var query = new EventLogQuery(SystemLogName, PathType.LogName)
        {
            ReverseDirection = false,
            TolerateQueryErrors = true
        };

        using var reader = new EventLogReader(query);
        while (reader.ReadEvent() is { } record)
        {
            using (record)
            {
                return record.TimeCreated?.ToLocalTime();
            }
        }

        return null;
    }

    private static string? SafeFormatDescription(EventRecord record)
    {
        try
        {
            return record.FormatDescription();
        }
        catch
        {
            return null;
        }
    }

    private static string ToSystemTime(DateTime value) =>
        value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
}
