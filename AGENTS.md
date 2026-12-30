# Project: Windows Time Tracking

## Current Status
- Projekt am 30.12.2026 angelegt (Topic „Windows time tracking" im Telegram-Chat „Open Claw Bot").
- Fokus: Windows-Anwendung zur Ermittlung der Rechner-Laufzeit aus dem Eventlog.
- 30.12.2026: Spec T-001 erstellt (`specs/T-001-winforms-laufzeit-ermittlung.md`).
- 30.12.2026: WinForms-App implementiert (Core + App + xUnit-Tests), 22 Tests grün.
- 30.12.2026: Auswertung gegen das echte Systemlog verifiziert.
- 30.12.2026: Spec T-002 (Release-Pipeline) umgesetzt, Lauf mit Tag `v1.0.0` erfolgreich.
- 30.12.2026: Spec T-003 (Build-Output verkleinern) umgesetzt — Trimming bei WinForms
  nicht anwendbar (NETSDK1175), stattdessen zwei Publish-Varianten:
  framework-dependent ca. 0,2 MB und self-contained ca. 47 MB.
- 30.12.2026: Selbsttest-Modus (`--selftest`) ergänzt; Pipeline startet die gebauten
  EXEs tatsächlich. UI-Test (MainForm headless) ergänzt — 24 Tests grün.
- 30.12.2026: Release v1.1.0 verifiziert — beide EXEs aus dem Release heruntergeladen
  und ausgeführt, beide liefern korrekte Daten (Exitcode 0).
- 30.12.2026: PowerShell-Fallstrick dokumentiert: `"$dir: ..."` ist ungültig,
  `"${dir}: ..."` nötig — hat den ersten Pipeline-Lauf fehlschlagen lassen.
- Git-Repo: https://github.com/schirkan/windows-time-tracking

## Git
- Repo-Typ: GitHub (öffentlich)
- Pfad / URL: C:\Users\Admin\.openclaw\workspace\projects\windows-time-tracking — https://github.com/schirkan/windows-time-tracking
- Remote(s): origin → https://github.com/schirkan/windows-time-tracking.git
- Eingerichtet am: 30.12.2026
- `.gitignore`-Status: vorhanden

## CI/CD
- Plattform: GitHub Actions
- Workflow-Datei(en): `.github/workflows/release.yml`
- Trigger: ausschließlich Push auf Tags `v*`. Kein Branch-/PR-Trigger.
- Was wird gebaut: zwei portable Single-File-EXEs (win-x64) —
  `FrameworkDependent` (ca. 0,2 MB, benötigt .NET 10 Desktop Runtime) und
  `SelfContained` (ca. 47 MB, eigenständig). Auswahl über `-p:PublishVariant=`.
- Output / Artefakte: GitHub Release am Tag mit beiden EXEs; zusätzlich
  Workflow-Artefakt `windows-time-tracking`.
- Verifikation: `dotnet test` (Release) + Output-Prüfung „genau eine Datei je
  Variante" + Selbsttest der gebauten EXEs (`--selftest`).
- Letzter bekannter Lauf: 30.12.2026, Tag `v1.1.0`, Commit `9805006`, Status success
  (Jobs „Build portable EXEs" und „Publish GitHub Release" grün, inkl. Selbsttest
  der gebauten EXEs). Release-Assets: `WindowsTimeTracking-1.1.0.exe` (206 KB) und
  `WindowsTimeTracking-1.1.0-standalone.exe` (47 MB).

## Workboard
- Board-ID: `windows-time-tracking`
- Specs: `specs/T-001-winforms-laufzeit-ermittlung.md`,
  `specs/T-002-release-pipeline.md`, `specs/T-003-build-output-verkleinern.md`

| Card | Titel | Status |
|------|-------|--------|
| 4ff38ed6 | Core: Eventlog-Reader + UptimeCalculator | erledigt |
| bcb670a1 | WinForms-UI: DatePicker + DataGridView | erledigt |
| cc74099c | Tests: Unit + Integration | erledigt |
| cde97fe7 | Build, README, Commit, Push | erledigt |

## Entscheidungen
- Datenquelle: 6005 (Start), 6006 (Ende), 6008 (unerwartetes Ende) aus Channel `System`.
- 6008-Zeitstempel ist der *nächste* Start; die Absturzzeit wird aus dem Meldungstext geparst (`CrashTimeParser`).
- Core ist ohne UI und ohne WinForms-Abhängigkeit, damit die Rechenlogik testbar bleibt.
- Logik und UI sind getrennt; die WinForms-Oberfläche bleibt auf DatePicker + Tabelle beschränkt.
- Projekt bleibt **Windows-only** (bestätigt 30.12.2026): Core und Tests targeten
  `net10.0-windows`, kein Multi-Targeting.
- Release-Pipeline läuft nur bei Release-Tags (`v*`).
- **Kein Trimming:** Windows Forms wird von Microsoft dafür nicht unterstützt
  (NETSDK1175). Stattdessen Publish-Varianten über `-p:PublishVariant=` im csproj
  statt `.pubxml` (SDK-abhängiger Ablageort).
- **Selbsttest in der CI:** Die Pipeline startet die gebauten EXEs real und prüft
  die Reportdatei. Grund: ein grüner Build beweist nicht, dass die EXE startet
  und Daten liefert. Dabei `Start-Process -Wait` verwenden — bei GUI-Prozessen
  wartet `&` nicht und `$LASTEXITCODE` wäre veraltet.
