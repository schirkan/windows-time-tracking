using System.Text;
using WindowsTimeTracking.Core;

namespace WindowsTimeTracking.App;

/// <summary>
/// Headless-Prüfmodus (<c>--selftest</c>): liest das Eventlog, berechnet die
/// Laufzeiten und schreibt das Ergebnis auf die Konsole und in eine Datei.
/// </summary>
/// <remarks>
/// Ermöglicht der Pipeline, die gebaute EXE tatsächlich auszuführen und zu
/// verifizieren — ein erfolgreicher Build allein beweist nicht, dass die
/// Anwendung startet und Daten liefert. Der Dateicreport ist bewusst zusätzlich
/// vorhanden, weil die Konsolenausgabe eines GUI-Prozesses (WinExe) in
/// unterschiedlichen Umgebungen unterschiedlich angebunden sein kann.
/// </remarks>
internal static class SelfTest
{
    public static int Run(DateTime date, string? reportPath)
    {
        var report = new StringBuilder();

        void Write(string line) => report.AppendLine(line);

        Write($"WindowsTimeTracking Selbsttest — Datum {date:dd.MM.yyyy}");

        var exitCode = 0;
        try
        {
            var service = new UptimeQueryService();
            var result = service.Query(date);

            Write($"Abschnitte: {result.Segments.Count}");
            foreach (var segment in result.Segments)
            {
                Write($"  {segment.Start:dd.MM.yyyy HH:mm:ss} -> {segment.End:dd.MM.yyyy HH:mm:ss}  {segment.Duration.TotalHours:0.00} h");
            }

            Write($"Gesamtlaufzeit: {result.Total.TotalHours:0.00} h");

            if (result.Segments.Count == 0)
            {
                Write("FEHLER: Keine Segmente ermittelt.");
                exitCode = 1;
            }
            else
            {
                Write("SELBSTTEST OK");
            }
        }
        catch (Exception ex)
        {
            Write($"FEHLER: {ex.GetType().Name}: {ex.Message}");
            exitCode = 2;
        }

        if (!string.IsNullOrWhiteSpace(reportPath))
        {
            try
            {
                File.WriteAllText(reportPath, report.ToString());
            }
            catch (Exception ex)
            {
                report.AppendLine($"FEHLER beim Schreiben des Reports: {ex.Message}");
            }
        }

        Console.Write(report.ToString());
        return exitCode;
    }
}
