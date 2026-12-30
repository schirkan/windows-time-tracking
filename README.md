# Windows Time Tracking

Windows-Desktopanwendung, die aus dem Windows-Eventlog die **Laufzeit des Rechners**
für ein gewähltes Datum ermittelt (Anschalten bis Ausschalten).

Zielplattform: ausschließlich Windows.

## Bedienung

1. Programm starten (WindowsTimeTracking.App.exe).
2. Datum wählen — vorbelegt mit dem heutigen Datum.
3. Tabelle zeigt alle Betriebsabschnitte des Tages: **Von**, **Bis**, **Dauer**, **Hinweis**.
   Darunter steht die Tageslaufzeit gesamt.

Die Auswertung startet automatisch bei jeder Datumsänderung.

## Datenquelle

Channel `System`, Event-IDs:

| ID | Bedeutung |
|----|-----------|
| 6005 | Ereignisprotokolldienst gestartet → **Beginn** einer Sitzung (Boot) |
| 6006 | Ereignisprotokolldienst beendet → **Ende** (sauberes Herunterfahren) |
| 6008 | Vorheriges Herunterfahren war unerwartet → **Ende** (Absturz/Power-Loss) |

Bei 6008 ist der Zeitstempel des Events der Zeitpunkt des *nächsten* Starts.
Die tatsächliche Absturzzeit steckt nur im Meldungstext
(„Der vorherige Systemshutdown am … war unerwartet.") und wird dort geparst.

## Projektstruktur

```
projects/windows-time-tracking/
  specs/                          # Spezifikation (T-001)
  src/WindowsTimeTracking.Core/   # Logik ohne UI (testbar)
    EventLogSessionReader.cs      # liest 6005/6006/6008
    SessionBuilder.cs             # bildet Sitzungen
    UptimeCalculator.cs           # Tag-Overlap, Clipping, Summe
    CrashTimeParser.cs            # Absturzzeit aus der 6008-Meldung
  src/WindowsTimeTracking.App/    # WinForms-Oberfläche
  tests/WindowsTimeTracking.Core.Tests/
```

## Build & Test

```powershell
dotnet build WindowsTimeTracking.slnx
dotnet test WindowsTimeTracking.slnx
```

Getestet mit .NET 10 (SDK 10.0.x).

## Bekannte Grenzen

- **Fast Startup / Ruhezustand:** Nach dem Aufwachen aus dem Ruhezustand schreibt
  Windows teils keine 6005/6006-Events. Solche Zeiträume fehlen in der Tabelle.
- **Log-Rotation:** Das Systemprotokoll ist begrenzt. Liegt das gewählte Datum vor
  dem ältesten Logeintrag, sind keine Daten verfügbar.
- **Absturzzeit:** Nur wenn der 6008-Meldungstext lesbar ist, wird die exakte
  Absturzzeit verwendet. Sonst wird der Event-Zeitstempel genähert und in der
  Spalte „Hinweis" gekennzeichnet.
- **Rechte:** Lesen des Systemprotokolls ist normalerweise erlaubt. Fehlt die
  Berechtigung, startet die Anwendung mit Administratorrechten.

## Release

Die Anwendung wird als portable EXE veröffentlicht. Zwei Varianten:

| Variante | Größe | Benötigt .NET 10 Desktop Runtime |
|----------|-------|----------------------------------|
| `FrameworkDependent` (Standard) | **ca. 0,2 MB** | ja |
| `SelfContained` | ca. 47 MB | nein |

```powershell
# klein (Standard)
dotnet publish src\WindowsTimeTracking.App\WindowsTimeTracking.App.csproj -c Release -o publish\fwk

# eigenständig, ohne Laufzeit-Abhängigkeit
dotnet publish src\WindowsTimeTracking.App\WindowsTimeTracking.App.csproj -c Release -o publish\sc -p:PublishVariant=SelfContained
```

### Trimming

**Nicht aktiviert.** Windows Forms wird von Microsoft für Trimming nicht
unterstützt (`dotnet publish -p:PublishTrimmed=true` bricht mit **NETSDK1175** ab).
Die Größenreduktion wird stattdessen über die Publish-Variante erreicht.

### Selbsttest

Die Anwendung kann headless geprüft werden — die Pipeline nutzt das, um die
gebauten EXEs tatsächlich zu starten:

```powershell
.\publish\fwk\WindowsTimeTracking.App.exe --selftest --out report.txt
```

Ausgabe: geladene Abschnitte, Gesamtlaufzeit, Exitcode (0 = ok).

### GitHub-Actions-Pipeline

`.github/workflows/release.yml` läuft **ausschließlich** bei Push auf Release-Tags
(`v*`) — z. B. `v1.0.0`. Kein Branch- oder PR-Build.

Ablauf:
1. Restore, dann `dotnet test` (Release-Konfiguration) —
   ein fehlschlagender Test stoppt das Release.
2. Publish beider Varianten (framework-dependent + self-contained),
   Version aus dem Tag.
3. Prüfung: jede Variante muss genau eine `.exe` enthalten.
4. **Selbsttest:** beide EXEs werden gestartet und müssen Daten liefern.
5. GitHub Release am Tag wird erstellt bzw. die EXEs werden ersetzt;
   zusätzlich stehen die EXEs als Workflow-Artefakt bereit.
