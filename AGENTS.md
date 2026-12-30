# Project: Windows Time Tracking

## Current Status
- Projekt am 30.12.2026 angelegt (Topic „Windows time tracking" im Telegram-Chat „Open Claw Bot").
- Fokus: Windows-Anwendung zur Ermittlung der Rechner-Laufzeit aus dem Eventlog.
- 30.12.2026: Spec T-001 erstellt (`specs/T-001-winforms-laufzeit-ermittlung.md`) — Datenquelle, Algorithmus, UI und Grenzen festgelegt.
- 30.12.2026: WinForms-App implementiert (Core + App + xUnit-Tests), Build ohne Warnungen, 22 Tests grün.
- 30.12.2026: Auswertung gegen das echte Systemlog dieses Rechners verifiziert (95 Events, 48 Sitzungen, Tageslaufzeit plausibel).
- 30.12.2026: Spec T-002 (Release-Pipeline) erstellt und umgesetzt (`.github/workflows/release.yml`).
- 30.12.2026: Publish-Profil ins App-csproj verschoben; lokaler Publish liefert genau eine portable EXE (ca. 47 MB, self-contained), Start verifiziert.
- 30.12.2026: Release-Pipeline mit Tag `v1.0.0` ausgelöst — beide Jobs grün, GitHub Release `v1.0.0` mit `WindowsTimeTracking-1.0.0.exe` (46,9 MB) erstellt; heruntergeladene Release-EXE startet verifiziert.
- Git-Repo eingerichtet: https://github.com/schirkan/windows-time-tracking

## Git
- Repo-Typ: GitHub (öffentlich)
- Pfad / URL: C:\Users\Admin\.openclaw\workspace\projects\windows-time-tracking — https://github.com/schirkan/windows-time-tracking
- Remote(s): origin → https://github.com/schirkan/windows-time-tracking.git
- Eingerichtet am: 30.12.2026
- `.gitignore`-Status: vorhanden

## CI/CD
- Plattform: GitHub Actions
- Workflow-Datei(en): `.github/workflows/release.yml`
- Trigger: ausschließlich Push auf Tags `v*` (Release-Tags). Kein Branch-/PR-Trigger.
- Was wird gebaut: `WindowsTimeTracking.App` als self-contained Single-File-EXE
  (win-x64, keine .NET-Laufzeit auf dem Zielrechner nötig).
- Output / Artefakte: GitHub Release am Tag mit angehängter
  `WindowsTimeTracking-<Version>.exe`; zusätzlich Workflow-Artefakt
  `windows-time-tracking`. Zwischenschritt `dotnet test` blockiert das Release.
- Letzter bekannter Lauf: 30.12.2026, Tag `v1.0.0`, Commit `ba78976`, Status success
  (Jobs „Build portable EXE" und „Publish GitHub Release" grün).

## Workboard
- Board-ID: `windows-time-tracking`
- Specs: `specs/T-001-winforms-laufzeit-ermittlung.md`, `specs/T-002-release-pipeline.md`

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
- Release-Pipeline läuft nur bei Release-Tags (`v*`); Ausgabe ist eine einzige
  portable EXE ohne separate .NET-Laufzeit-Abhängigkeit.
