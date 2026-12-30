using System.Globalization;
using System.Text.RegularExpressions;

namespace WindowsTimeTracking.Core;

/// <summary>
/// Ermittelt aus der Meldung von Event 6008 den Zeitpunkt, zu dem der Rechner
/// unerwartet heruntergefahren ist.
/// </summary>
/// <remarks>
/// Der Zeitstempel des Events selbst ist der Zeitpunkt des <em>nächsten</em>
/// Starts, nicht der Absturzzeit. Die Absturzzeit steckt nur im Meldungstext.
/// Deshalb wird hier der Text geparst – sprachabhängig, aber mit expliziten
/// Formatlisten statt mit heuristischer Jahres-Zweier-Zweier-Erkennung.
/// </remarks>
public static partial class CrashTimeParser
{
    [GeneratedRegex(@"\b\d{1,2}:\d{2}(?::\d{2})?(?:\s?[APap][Mm])?\b")]
    private static partial Regex TimePattern();

    [GeneratedRegex(@"\b\d{1,4}[./-]\d{1,2}[./-]\d{2,4}\b")]
    private static partial Regex DatePattern();

    /// <summary>
    /// Versucht, den Absturzzeitpunkt aus der 6008-Meldung zu lesen.
    /// Gibt <c>null</c> zurück, wenn der Text nicht ausgewertet werden kann.
    /// </summary>
    public static DateTime? Parse(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }

        var datePart = DatePattern().Match(message).Value;
        var timePart = TimePattern().Match(message).Value;

        if (string.IsNullOrEmpty(datePart) || string.IsNullOrEmpty(timePart))
        {
            return null;
        }

        var combined = $"{datePart} {timePart}";

        foreach (var format in Formats())
        {
            if (DateTime.TryParseExact(combined, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
            {
                return exact;
            }
        }

        // Letzter Versuch: aktuelle Systemkultur.
        return DateTime.TryParse(combined, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }

    private static IEnumerable<string> Formats()
    {
        // Reihenfolge = Priorität. MM/dd wird nur verwendet, wenn der Tag
        // nicht eindeutig > 12 ist; dd.MM bevorzugt, weil deutsches Windows
        // Standard ist.
        yield return "dd.MM.yyyy HH:mm:ss";
        yield return "d.M.yyyy H:mm:ss";
        yield return "d.M.yyyy HH:mm";
        yield return "dd.MM.yyyy HH:mm";
        yield return "yyyy-MM-dd HH:mm:ss";
        yield return "MM/dd/yyyy hh:mm:ss tt";
        yield return "MM/dd/yyyy h:mm:ss tt";
        yield return "MM/dd/yyyy HH:mm:ss";
        yield return "MM/dd/yyyy h:mm:ss";
        yield return "MM/dd/yyyy HH:mm";
        yield return "MM/dd/yyyy h:mm";
    }
}
