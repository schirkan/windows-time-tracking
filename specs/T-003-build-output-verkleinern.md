# T-003: Build-Output verkleinern (Publish-Varianten, Trimming-Analyse)

## Kontext
Status: in progress
Priorität: medium
Abhängigkeiten: T-002

## Goal
Das Build-Output verkleinern und dabei die Portabilität der Anwendung
erhalten. Martin meldet: „.net framework ist lokal installiert" — die
.NET-Laufzeit steht auf den Zielrechnern zur Verfügung.

## Analyse: Trimming
**Ergebnis: Trimming ist bei Windows Forms nicht anwendbar.**

- `dotnet publish -p:PublishTrimmed=true` bricht mit **NETSDK1175** ab:
  „Windows Forms wird nicht unterstützt oder empfohlen, wenn das Zuschneiden
  aktiviert ist."
- Der Fehler tritt auch bei `TrimMode=partial` und mit `NoWarn=NETSDK1175` auf.
- Das SDK bietet einen Opt-out (`_SuppressWinFormsTrimError=true`), dieser
  ist aber ein nicht dokumentierter Schalter und führt zu
  nicht garantiert unterstütztem Verhalten (Designer-Serialisierung,
  Reflection in der WinForms-Laufzeit).
- **Entscheidung: kein Trimming.** Die Framing-Größe wird stattdessen über
  self-contained vs. framework-dependent gesteuert.

## Publish-Varianten
Gesteuert über `-p:PublishVariant=...` im App-csproj (bewusst keine
`.pubxml`-Dateien: der erwartete Ablageordner unterscheidet sich zwischen den
.NET-SDKs — `PublishProfiles\` (SDK 10) vs. `Properties\PublishProfiles\` (SDK 11)).

| Variante | Größe | Laufzeit-Abhängigkeit |
|----------|-------|-----------------------|
| `FrameworkDependent` (Standard) | **ca. 0,2 MB** | .NET 10 Desktop Runtime nötig |
| `SelfContained` | ca. 47 MB | keine |

- `PublishSingleFile=true`, `IncludeNativeLibrariesForSelfExtract=true`
  (beide Varianten).
- `EnableCompressionInSingleFile=true` nur bei `SelfContained` — bei
  framework-dependent verbietet das SDK die Komprimierung (NETSDK1176).
- `SatelliteResourceLanguages=en`, `DebugType=none` (zusätzlich
  projektweit via `Directory.Build.props`) — verhindert PDB-Zweitdateien.

## Selbsttest-Modus
Neu: `WindowsTimeTracking.App.exe --selftest [datum] [--out <datei>]`

- Headless: liest das Eventlog, berechnet die Laufzeiten, schreibt einen Report.
- **Zweck:** Die Pipeline startet die gebauten EXEs tatsächlich und prüft, dass
  sie starten und Daten liefern. Ein grüner Build beweist das nicht.
- Der Report wird zusätzlich in eine Datei geschrieben, weil die
  Konsolenausgabe eines GUI-Prozesses (`WinExe`) nicht zuverlässig angebunden
  ist. `ConsoleBridge` hängt sie an die Elternkonsole an.
- Exitcode: 0 = ok, 1 = keine Segmente, 2 = Exception.

## Fallstricke, die im Projekt verankert wurden
1. **Exitcode bei GUI-Prozessen:** PowerShell wartet beim Aufrufoperator `&`
   bei GUI-Prozessen nicht — `$LASTEXITCODE` ist dann ein *veralteter* Wert.
   Die Pipeline nutzt deshalb `Start-Process -Wait -PassThru` und prüft
   `ExitCode` sowie den Reportinhalt.
2. **PublishSingleFile ohne `EnableCompressionInSingleFile`:**
   framework-dependent + Komprimierung → NETSDK1176.
3. **PDB im Output:** `DebugType=none` muss projektweit gelten, sonst landet
   eine `.pdb` neben der EXE und der „genau eine Datei"-Check schlägt fehl.

## Tests
- Neuer Test `MainFormTests`: instanziiert das Formular headless auf einem
  STA-Thread und prüft DatePicker-Vorbelegung (heute), Spalten und dass die
  Abfrage die Tabelle füllt.
- `InternalsVisibleTo` im App-csproj, damit die Test-Assembly auf
  `Grid`/`StatusLabel` zugreifen kann.
- Gesamter Stand: 24 Tests grün.

## Done When
- [x] Trimming-Analyse dokumentiert (nicht anwendbar bei WinForms).
- [x] Zwei Publish-Varianten im csproj, lokal verifiziert.
- [x] Selbsttest-Modus implementiert und gegen beide EXEs verifiziert.
- [x] Pipeline baut beide Varianten, prüft Output und führt den Selbsttest aus.
- [x] UI-Test ergänzt (24 Tests grün).
- [ ] Release mit beiden EXEs verifiziert.
