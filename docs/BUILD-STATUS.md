# Build-Status

Abgeschlossen am 11.12.2026 (Europe/Berlin), Beginn am 10.12.2026.

## Prüfung des unveränderten Originals

Quellstand: `0.9.3` / `0785746b5929dcb16856995a04438ec753830dbc`.
`git diff 0.9.3 -- src clawPDF.sln LICENSE` ist leer. Es wurden keine
Produktionsquellen oder Projektdateien für die folgenden Builds geändert.

| Prüfung | Ergebnis |
|---|---|
| Ursprünglich vorhandenes Framework-MSBuild 4.x | Fehlgeschlagen mit internem MSB1025/FormatException; ungeeignet für diese Toolchain |
| VS-2022-MSBuild, Release/x64, Original-Signiereinstellungen | Fehlgeschlagen: MSB3322, `signClawPDF.pfx` fehlt; native x64-Komponenten gebaut |
| VS-2022-MSBuild, Release/x64, explizit unsignierter Entwicklungsbuild | **Erfolgreich**, Exitcode 0, 0 Fehler, 4 Warnungen beim abschließenden Lauf |
| Vollständiger MSI-Installer | Nicht gebaut; Visual Studio IDE und Installer Projects 2022 fehlen |
| Installation und echter Testdruck | Nicht durchgeführt; kein Drucker/Portmonitor auf diesem Rechner installiert |
| Nextcloud-Integration | Noch nicht implementiert/getestet; kein Upload |

Der erfolgreiche Lauf ist ein **Entwicklungsbuild mit abweichenden
MSBuild-Eigenschaften**, kein erfolgreicher signierter Original-Release und
kein freigabefähiger Installer. SignAssembly, SignManifests, GenerateManifests
und RegisterForComInterop wurden für diesen Lauf per Kommandozeile deaktiviert.
Das Deaktivieren der Manifestgenerierung bedeutet insbesondere, dass dieser
Build nicht als Nachweis der späteren UAC-/Installer-Funktion verwendet wird.
Es wurden keine fremden Schlüssel erzeugt, kopiert oder verwendet.

## Eingerichtete Werkzeuge

- Git 2.56.0.windows.4, vollständiger Clone inklusive Historie und Tags.
- Visual Studio Build Tools 2022 17.14.46, Installation mit .NET-Desktop-
  Buildwerkzeugen, C++-Buildwerkzeugen und empfohlenen Komponenten.
- MSBuild 17.14.60.43110.
- MSVC v143, Toolversion 14.44.35207.
- Windows SDK 10.0.26100.0 im Compilerprotokoll.
- .NET Framework 4.6.2 Referenzassemblies vorhanden.
- NuGet-Restore im autorisierten Build erfolgreich ausgeführt.

Ein erster sandboxbeschränkter Restore konnte die benutzerbezogene NuGet.Config
nicht lesen; der anschließend autorisierte Build konnte regulär wiederherstellen.
Diese Umgebungsgrenze ist vom tatsächlichen Signierfehler des Originals getrennt.

## Reproduktion

Aus dem Repositoryverzeichnis mit PowerShell 7:

```powershell
# Originale Signiereinstellungen; erwartet ohne eigene Schlüssel MSB3322.
./scripts/Build-Upstream.ps1 -Scope Solution

# Nachgewiesener Entwicklungsbuild; Produktionsquellen bleiben unverändert.
./scripts/Build-Upstream.ps1 -Scope Solution -UnsignedDevelopment -LogDirectory ./build-evidence/unsigned

# Einzelne Bereiche bei Bedarf
./scripts/Build-Upstream.ps1 -Scope Native -Platform x64
./scripts/Build-Upstream.ps1 -Scope Managed -UnsignedDevelopment
```

Nur der Solution-Lauf Release/x64 wurde bisher geprüft; die zusätzlichen
Bereichsoptionen sind Hilfsmittel und keine weiteren dokumentierten Erfolge.
`scripts/Build-Upstream.ps1` beendet sich bei einem Buildfehler mit einer Ausnahme.

Die ursprünglichen Buildprotokolle verbleiben im privaten Entwicklungsverlauf.
Die 4 verbleibenden Warnungen betreffen Assemblykonflikte im SetupHelper
(MSB3276), ein ungenutztes Ereignis (CS0067) und eine ungenutzte Variable (CS0219);
sie sind vor Freigabe aufzulösen.
Der erste native Compile zeigte zusätzlich Makro-Neudefinitionen im alten
Ressourcenheader; im abschließenden inkrementellen Lauf wurde C++ nicht neu kompiliert.

Erzeugte Dateien liegen unter `src/_Build/Release`, darunter clawPDF.exe,
SetupHelper.exe, clawPDF.Bridge.exe und `clawmon/x64/*.dll`. Sie sind unveränderte
Upstream-Entwicklungsartefakte und bleiben von der Git-Versionierung ausgeschlossen.

## Weiteres Vorgehen

Eigene Entwicklungs-/Release-Signierung konzipieren, Manifestverhalten getrennt
prüfen, die Visual Studio Installer Projects Toolchain ergänzen und einen sauberen
Rebuild einschließlich MSI in einer Testumgebung durchführen. Erst danach
Druckerinstallation, Mehrbenutzerbetrieb und Windows-11-Testdruck abnehmen.
