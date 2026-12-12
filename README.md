# PDF Drucker – Entwicklungsprojekt

Ein vereinfachter virtueller Windows-PDF-Drucker auf Basis von clawPDF.
**Der Programmname ist ein Platzhalter.** Version 0.1.4 bietet lokale PDF-Ausgabe,
Nextcloud-WebDAV und Updatezugang. [Download und Hinweise](docs/RELEASE-0.1.md).

## Schnellzugriff

- [Technische Bestandsaufnahme und Komponentenplan](docs/TECHNISCHE_BESTANDSAUFNAHME.md)
- [Entwicklungsplan](ROADMAP.md)
- [Build-Status und genaue Grenzen](docs/BUILD-STATUS.md)
- [GitHub-Updater, Einrichtung und Release-Ablauf](docs/UPDATES.md)
- [Abhängigkeiten](docs/ABHAENGIGKEITEN.md)
- [Lizenzprüfung](docs/LIZENZPRUEFUNG.md)
- [Datenschutz und Nextcloud](docs/SICHERHEIT_UND_NEXTCLOUD.md)
- [Gestaltung und Farbpalette](design/DESIGN.md)
- [Änderungsprotokoll](CHANGELOG.md)
- [Unveränderte ursprüngliche README](docs/upstream/README.md)

## Ausgangsbasis und aktueller Stand

Stabiler Upstream: [clawPDF 0.9.3](https://github.com/clawsoftware/clawPDF/releases/tag/0.9.3),
Commit `0785746b5929dcb16856995a04438ec753830dbc`.
Arbeitsbranch: `develop/minimal-pdf`. Die vollständige Git-Historie ist vorhanden;
der ursprüngliche Remote ist als `upstream` eingetragen.
Projektname auf GitHub: `avalonVM/pdf-printer`. Der veröffentlichte Quellstand
verweist auf die Upstream-Historie und enthält keine mitkopierten Microsoft-Druckertreiber.

Visual Studio Build Tools 2022 sind eingerichtet. Der unveränderte Quellcode
kompiliert mit ausdrücklich deaktivierter Signierung als Entwicklungsbuild
Release/x64. Der Originalbuild mit seinen Signiereinstellungen scheitert an
fehlenden `signClawPDF.pfx`-Dateien. Für Version 0.1.0 wurde ein eigenes
Windows-x64-MSI mit WiX gebaut und per Windows Installer probeweise entpackt.
Die Abnahme von Druckerinstallation und Testdruck steht aus.
Der Updater ist im Hauptfenster integriert. Er liest öffentliche GitHub-Releases
ohne Anmeldung und prüft das Folgepaket anhand der Projektsignatur.

## Produktumfang

- Normaldrucker als Standardprofil und separates Profil Chef Drucker.
- Je Profil wird eine echte virtuelle Windows-Druckerwarteschlange angelegt.
- Im Einstellungsreiter verwaltet jeder Windows-Benutzer seine eigenen Profile,
  Startordner und die Option, die PDF nach dem Speichern zu öffnen.
- Der Druckdialog fragt den Dateinamen ab und bietet lokale PDF-Ausgabe.
- Je Profil sind Nextcloud-Uploadfreigaben ohne Passwort oder persönliche
  Nextcloud-WebDAV-Ordner möglich.

## Entwicklung

Die nachgewiesene Basis benötigt MSBuild 17, .NET Framework 4.6.2 Targeting Pack,
MSVC v143 und Windows SDK. Vollständige IDE-Empfehlung des Upstreams: Visual Studio
2022 mit C# und C++ sowie Installer Projects 2022. `.vsconfig` ist ein Ausgangspunkt
für eine IDE-Installation; die Erweiterung wird separat installiert.

```powershell
# Bereits auf diesem Rechner ausgeführt; für andere Entwicklungsrechner:
./scripts/Setup-BuildTools.ps1

# Nachgewiesener Entwicklungsbuild ohne die nicht mitgelieferten Signierschlüssel:
./scripts/Build-Upstream.ps1 -Scope Solution -UnsignedDevelopment -LogDirectory ./build-evidence/unsigned

# Installationspaket mit WiX 3.14.1:
./scripts/Build-Installer.ps1 -WixPath <WiX-Ordner> -Destination ./artifacts -BuildDirectory <Arbeitsordner>

# Abhängigkeits-/Binärinventar aktualisieren:
./scripts/Export-Inventory.ps1

# Statische WPF-Vorschau rendern (PowerShell 7 unter Windows):
./scripts/Render-Design.ps1
```

Das Vorschau-XAML greift nicht auf Drucker oder Netzwerk zu. Die Grafik ist eine
Gestaltungsstudie; Buttons besitzen noch keine Produktfunktion. Änderungen in
`src/`, an Projektdateien oder der Solution werden erst nach Bewertung der
Baseline schrittweise vorgenommen. Sicherheitsrelevante Logik erhält gezielte
Negativtests, danach folgen isolierte Drucker- und Nextcloud-Integrationstests.

## Repositorystruktur

```text
src/            unveränderte Upstream-Projekte und mitgelieferte Binärdateien
scripts/        Einrichtung, Inventar, Build und Designvorschau
design/         vorläufiger WPF-Druckdialog und gerenderte Vorschau
docs/           Analyse, Lizenzprüfung, Sicherheitskonzept und Buildstatus
build-evidence/ protokollierte Buildversuche (ohne Geheimnisse)
```

Die geplante Aufteilung zusätzlicher Produktmodule steht in der technischen
Bestandsaufnahme. Keine vorschnelle Umbenennung der Engine-Namespaces oder
Treiberidentitäten. Programmeigener Name, Symbol und Logo werden später abgestimmt;
die bereitgestellte PSD-Datei wurde nicht verändert oder eingebunden.

## Lizenz und Weitergabe

clawPDF steht unter AGPL v3; [LICENSE](LICENSE) bleibt unverändert. Modifikation
und eigenes Branding sind unter den Lizenzbedingungen möglich. Die Distribution
enthält allerdings weitere Lizenzen, insbesondere die pdfforge Freeware License
für zwei DLLs und separate Microsoft-Rechte. Eine kommerzielle Weitergabe ist
vor Klärung dieser Punkte nicht freigegeben. Einzelheiten und Quellen stehen
in der Lizenzprüfung. Copyright- und Lizenzhinweise bleiben erhalten.
