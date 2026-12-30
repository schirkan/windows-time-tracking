# T-001: WinForms-Anwendung zur Laufzeit-Ermittlung aus dem Windows-Eventlog

## Kontext
Status: in progress
Priorität: high
Abhängigkeiten: -

## Goal
Eine schlanke Windows-Desktop-Anwendung, die für ein gewähltes Datum aus dem
Windows-Eventlog die Laufzeiten des Rechners (Anschalten bis Ausschalten)
ermittelt und tabellarisch darstellt.

## Zielplattform
- Ausschließlich Windows (Eventlog-Zugriff, WinForms).
- .NET 10 (`net10.0-windows`), WinForms, x64.
- Kein UI-Framework, keine Cloud, kein Telemetrie.

## Datenquelle
Channel `System`, relevante Event-IDs:

| ID | Quelle | Bedeutung |
|----|--------|-----------|
| 6005 | EventLog | Dienst gestartet → **Sitzungsbeginn** (Boot) |
| 6006 | EventLog | Dienst sauber beendet → **Sitzungsende** (Shutdown) |
| 6008 | EventLog | Vorheriger Shutdown unerwartet → **Sitzungsende** (Absturz/Power-Loss) |

Ergänzend wird 12/13 (Kernel-General, OS gestartet / wird heruntergefahren) nur
zur Plausibilisierung herangezogen, nicht als primäre Quelle.

Lesen über `System.Diagnostics.Eventing.Reader.EventLogQuery` mit XPath-Filter
auf `EventID` und `TimeCreated`. Kein Eventlog-Handle bleibt länger offen als
die Abfrage.

## Algorithmus
1. Suchfenster bestimmen:
   - `floor = min(Datum - 400 Tage, ältestes Event im System-Log)`
   - `ceiling = Datum + 1 Tag`
2. Events 6005 / 6006 / 6008 im Fenster lesen, chronologisch sortieren.
3. Sitzungen bilden: jede 6005 startet eine Sitzung. Sie endet an der
   nachfolgenden 6006/6008. Eine 6005 ohne Folgeereignis → Sitzung läuft noch
   (Ende = jetzt).
4. Absturz-Zeitpunkt bei 6008: bevorzugt aus den EventData-Feldern der Meldung
   („previous shutdown at …") parsen (CurrentCulture, danach InvariantCulture).
   Wenn das nicht gelingt → Ende = nächste 6005 (bzw. jetzt) und die Zeile wird
   als **ungenaue Endzeit** gekennzeichnet.
5. Filter: nur Sitzungen, die sich mit [Datum 00:00, Datum+1 00:00) überschneiden.
6. Jede Sitzung auf den Tag zuschneiden (Clipping). Ergebnis = Liste von
   Tagesabschnitten (Von, Bis).
7. Summe der Dauern = Tageslaufzeit.

## UI (bewusst minimal)
`MainForm`:
- `DateTimePicker` — Datum, **Vorbelegung: heutiges Datum**, Format „Short".
- Button „Laufzeit ermitteln".
- `DataGridView` (read-only): Spalten **Von**, **Bis**, **Dauer**, **Hinweis**.
- Statuslabel: Tageslaufzeit gesamt + Anzahl Abschnitte.

Keine weiteren Bedienelemente, keine Einstellungen, keine Menüs.

## Verhalten ohne Daten
Wenn für das Datum keine Events gefunden werden (Log rotiert, altes Datum):
Tabelle leer, Statuslabel „Keine Daten für dieses Datum im Eventlog
verfügbar." — kein Fehlerdialog.

## Fehlerfälle
| Fall | Verhalten |
|------|-----------|
| Kein Zugriff auf System-Log | Verständliche Meldung im Statuslabel, keine Exception nach außen |
| Log enthält keine 6005/6006 | Hinweis „Keine Daten …" |
| Ungültiges Datum in der Zukunft | Normale Abfrage (liefert i. d. R. nichts) |

## Projektstruktur
```
projects/windows-time-tracking/
  src/WindowsTimeTracking.Core/     # Logik, ohne UI (testbar)
    EventLogSessionReader.cs        # Eventlog lesen → Sitzungen
    UptimeCalculator.cs             # Tages-Overlap + Clipping + Summen
    RunningSession.cs / DaySegment.cs
  src/WindowsTimeTracking.App/      # WinForms (net10.0-windows)
    MainForm.cs
    Program.cs
  tests/WindowsTimeTracking.Core.Tests/   # xUnit
```

## Nicht im Scope (bewusst weggelassen)
- Fast-Startup/Hibernate: bei Resume wird teils kein 6005/6006 geschrieben →
  bekannte Ungenauigkeit, wird in der UI als Hinweis ausgewiesen, nicht gelöst.
- Mehrere Rechner / Remote-Auswertung.
- Export (CSV/Excel), Einstellungsdatei, Autostart, Tray-Icon.
- Tages-, Wochen- oder Monatsaggregation über mehrere Tage.

## Done When
- [ ] Spec und Ordnerstruktur stehen (dieses Dokument).
- [ ] `WindowsTimeTracking.Core` liest 6005/6006/6008 und bildet Sitzungen.
- [ ] `UptimeCalculator` liefert für ein Datum die Tagesabschnitte und die Summe.
- [ ] WinForms-Oberfläche mit DatePicker (Vorbelegung heute) + Tabelle.
- [ ] Unit-Tests für Clipping, Tages-Overlap und Summenbildung (grün).
- [ ] Integrationstest gegen das echte System-Eventlog dieses Rechners (grün).
- [ ] `dotnet build` und `dotnet test` erfolgreich.
- [ ] README mit Bedienung und bekannten Grenzen.
- [ ] Commit + Push nach `origin/main`.

## Approach
- Core und UI getrennt, damit die Rechenlogik ohne Windows-Forms testbar ist.
- Nur `System.Diagnostics.Eventing.Reader` (BCL), keine externen Pakete für die Logik.
- Tests: xUnit, eine Unit-Test-Datei für die Rechenlogik, eine Integrationstest-Datei gegen das reale Log.

## Log
- 2026-12-30: Spec angelegt (T-001), Projektstruktur und Datenquelle festgelegt.
