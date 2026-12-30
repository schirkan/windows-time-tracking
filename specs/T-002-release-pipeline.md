# T-002: Release-Pipeline für portable Single-File-EXE

## Kontext
Status: in progress
Priorität: high
Abhängigkeiten: T-001

## Goal
Eine GitHub-Actions-Pipeline, die ausschließlich bei neuen Release-Tags läuft,
das Projekt baut und als Ergebnis **eine einzige portable EXE** erzeugt.

## Entscheidungen (bestätigt durch Martin, 30.12.2026)
- Projekt bleibt **Windows-only** — kein Multi-Targeting, kein Linux-Runner.
- Pipeline läuft **nur** bei Push auf Tags `v*`.
- Output: **eine** portable EXE (self-contained, Single-File).

## Trigger
- `push` auf Tags `v*` (z. B. `v1.0.0`).
- Kein Trigger auf Branch-Push, kein `workflow_dispatch`, kein PR-Trigger.

## Plattform
- GitHub Actions, Runner `windows-latest`.
- .NET SDK 10.0.x via `actions/setup-dotnet@v4`.

## Jobs
| Job | Zweck |
|-----|-------|
| `build` | Restore → Test → Publish → Prüfung → Artefakt |
| `release` | Lädt Artefakt, erstellt/ergänzt GitHub Release mit der EXE |

## Build-Schritte
1. `dotnet restore WindowsTimeTracking.slnx`
2. `dotnet test WindowsTimeTracking.slnx --configuration Release` —
   ein fehlschlagender Test blockiert das Release.
3. `dotnet publish src/WindowsTimeTracking.App/... --configuration Release --output publish`
   mit `-p:Version=<Tag ohne v-Präfix>`.
4. EXE umbenennen auf `WindowsTimeTracking-<Version>.exe`.
5. Prüfschritt: genau **eine** Datei im Output-Ordner, Endung `.exe`.
6. Upload als Workflow-Artefakt `windows-time-tracking`.

## Publish-Profil (im csproj, nicht nur im Workflow)
- `RuntimeIdentifier=win-x64`
- `SelfContained=true` — keine .NET-Laufzeit auf dem Zielrechner nötig
- `PublishSingleFile=true`
- `IncludeNativeLibrariesForSelfExtract=true`
- `EnableCompressionInSingleFile=true`
- `SatelliteResourceLanguages=en`
- `DebugType=none` / `DebugSymbols=false` zusätzlich projektweit in
  `Directory.Build.props` → verhindert PDB-Dateien im Output.

## Output / Artefakte
- **Primär:** GitHub Release am Tag mit angehängter `WindowsTimeTracking-<Version>.exe`.
- **Sekundär:** Workflow-Artefakt `windows-time-tracking` (gleiche EXE).
- Verifizierte Größe lokal: ca. 47 MB (self-contained, komprimiert).

## Nicht im Scope
- Signierung (Code-Sign) der EXE.
- Installer (MSI/Setup) — portable EXE reicht.
- Verteilung an fremde Rechner (Intune, etc.).
- Nightly-Builds ohne Tag.
