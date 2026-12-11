# Abhängigkeiten

Stand: stabiler Tag 0.9.3. Direkte Paketversionen, Frameworks und binäre Dateien
werden zusätzlich mit `scripts/Export-Inventory.ps1` erfasst. Transitive Pakete
sind erst nach erfolgreichem Restore vollständig bestimmbar.

| Abhängigkeit | Version / Voraussetzung | Verwendung |
|---|---|---|
| Visual Studio 2022 | C#/.NET Desktop und C++ Desktop | vom Upstream dokumentierte vollständige Entwicklungsumgebung |
| MSBuild | 17.x | klassische C#-/C++-Projekte; Framework-MSBuild 4.x ungeeignet |
| .NET Framework | primär 4.6.2 Targeting Pack/Developer Pack | WPF, WinForms, Bibliotheken; einzelne SystemWrapper-Konfigurationen deklarieren 4.5 |
| MSVC | v143 | Portmonitor und dessen UI |
| Windows SDK | 10.0 | native Win32-/Spooler-APIs; konkrete installierte SDK-Version im Build festhalten |
| Installer Projects 2022 | VS-Erweiterung | `.vdproj`, vollständiger MSI-Build über Visual Studio/devenv |
| Visual C++ Redistributable | 14, passende Architektur | Laufzeitvoraussetzung laut Upstream |
| Ghostscript | mitgelieferte DLLs 10.01.1 x86/x64 | PDF-Konvertierung, AGPL; vor produktivem Einsatz aktualisieren und testen |
| iText7 + commons | 7.2.5 | PDF-Nachbearbeitung, AGPL |
| NLog | 5.1.4 | Logging, BSD-3-Clause |
| PdfToSvg.NET | 0.8.2 | SVG, MIT; künftig entfernen, wenn Abhängigkeit entkoppelt |
| System.ComponentModel | 4.3.0 | SetupHelper |
| DataStorage.dll | mitgelieferte Binärdatei | Settings, pdfforge Freeware License |
| DynamicTranslator.dll | mitgelieferte Binärdatei | Übersetzung, pdfforge Freeware License |
| SystemWrapper / SystemInterface | Quellprojekte | Microsoft Public License; SourceLink-Buildimporte prüfen |
| ftplib | Quellprojekt | MIT; im Zielprodukt keine FTP-Funktion |
| clawmon | Quellprojekt | GPL v2, Lizenztext und Hinweise erhalten |
| Microsoft PostScript-Dateien | in `src/lib/clawmon` | separate Microsoft-Rechte; Weitergaberecht gesondert klären |
| OCR-Sprachdaten | deu/eng/fra/spa | aktuell mitgeliefert, Zielprodukt benötigt kein OCR |
| Bestehende UI-Icons | diverse | CC BY-ND 3.0; unveränderte Attribution oder eigene neue Icons |

Für die erste Entwicklungsphase wird x64 priorisiert. Win32 und ARM64 bleiben
eigene Build-/Installationsprüfungen. Vorhandene ARM64-Projekte beweisen keine
vollständige ARM64-Lauffähigkeit aller Binärabhängigkeiten.

Nextcloud: zunächst `System.Net.Http` und Windows Credential Manager bzw. DPAPI
über eine eigene Schnittstelle; kein zusätzlicher WebDAV-Client zwingend nötig.
Neue Pakete erst nach Lizenz-, Wartungs- und Sicherheitsprüfung aufnehmen.

Die Build-Tools-Installation ist eine Vorbereitung für Engine-Builds. Sie enthält
keine Visual-Studio-IDE und ersetzt die Installer-Projects-Erweiterung nicht.
