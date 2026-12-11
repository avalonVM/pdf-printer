# Technische Bestandsaufnahme

Stand: 10.12.2026. Untersucht: stabiler Tag `0.9.3`, Commit
`0785746b5929dcb16856995a04438ec753830dbc`. Kein Entwicklungsstand von master.

## Ergebnis und Grenzen

clawPDF bietet die benötigte Drucker- und PDF-Grundfunktion bereits. Die geplante
Anwendung ist als schlanker Fork mit separater Richtlinien- und Übertragungsschicht
sinnvoll. Das ist zunächst ein Architekturvorschlag. Die Produktionsquellen bleiben
in dieser Phase unverändert. Ein erfolgreicher Build ist gesondert in
[BUILD-STATUS.md](BUILD-STATUS.md) nachzuweisen. Ein Build allein bestätigt weder
Druckerinstallation noch Windows-11-Kompatibilität oder Übertragungssicherheit.

## Bestand

| Bereich | Fundstelle | Aufgabe / Konsequenz |
|---|---|---|
| Oberfläche | `src/clawPDF/Views`, `ViewModels` | WPF, überwiegend MVVM; PrintJobWindow und PrintJobViewModel sind die primären Einstiegspunkte für den neuen Dialog |
| Ablauf | `src/clawPDF/Workflow` | WorkflowFactory wählt InteractiveWorkflow oder AutoSaveWorkflow; COM besitzt einen eigenen Ablauf |
| Druckaufträge | `src/clawPDF.Core/Jobs` | JobFactory erzeugt GhostscriptJob oder XpsJob, AbstractJob organisiert Verarbeitung und Aktionen |
| PDF | `src/clawPDF.Core/Ghostscript`, `src/PDFProcessor` | Ghostscript-Konvertierung, iText-Nachbearbeitung; zunächst wiederverwenden |
| Profile | `src/clawPDF.Settings` | ConversionProfile, PrinterMapping, ApplicationSettings; viele Dateien sind generiert, Vorlage `settings.xml` beachten |
| Persistenz | `src/clawPDF/Helper/SettingsHelper.cs` | RegistryStorage, vor allem HKCU; keine ausreichende Autorisierungsgrenze für verwaltete Ziele |
| Druckerverwaltung | `src/SetupHelper/Driver`, `Helper/Spooler.cs` | Installation und Verwaltung über Windows-Spooler, administrative Rechte notwendig |
| Portmonitor | `src/clawmon/monitor`, `monitorUI` | Native C++-DLLs; Build mit v143 und Windows SDK 10.0, Plattformen Win32/x64/ARM64 |
| Hilfsbibliotheken | Utilities, Shared, Bridge, SystemWrapper | Datei-/Registryzugriff, gemeinsame UI, COM und Systemabstraktion |
| Unnötige Aktionen | `src/clawPDF.Core/Actions` | E-Mail, FTP, Skripte und Weiterdrucken im neuen Produktpfad ausschließen |
| Installation | `src/clawPDF_setup/clawPDF_setup.vdproj` | Visual Studio Installer Projects; kein gewöhnliches MSBuild-Projekt |

Vereinfachter bestehender Datenfluss:

`Windows-Spooler → PostScript/Portmonitor → Auftragswarteschlange → WorkflowFactory
→ Profilauswahl/Dialog → Ghostscript/XPS → PDF-Nachbearbeitung → Aktionen/Ausgabe`.

Die Solution enthält 12 C#-Projekte, zwei C++-Projekte und ein Setup-Projekt; SystemWrapper-Tests und
Samples liegen zusätzlich im Quellbaum und sind nicht Teil dieser Solution.

## Abhängigkeiten und Build

Siehe [ABHAENGIGKEITEN.md](ABHAENGIGKEITEN.md) sowie maschinenlesbares
Inventar unter `docs/inventory/`. Es sind klassische, nicht SDK-basierte
.NET-Framework-Projekte. Ein aktuelles .NET-SDK ersetzt weder die 4.6.2-
Referenzassemblies noch die nativen C++-Werkzeuge oder die Setup-Erweiterung.
Der Quellbaum enthält Ghostscript 10.01.1 (x86/x64), Trainingsdaten und binäre
Bibliotheken. Das vorhandene MSI unter `src/_MSI` ist ein Upstream-Artefakt,
kein Ergebnis unseres Builds und kein Installer der geplanten Anwendung.

## Sicherheitsbefunde

* `WorkflowFactory.PreselectedProfile` fällt bei fehlender Zuordnung auf das letzte,
  Standard- oder erste Profil zurück. Für eingeschränkte Profile künftig abbrechen,
  statt ein anderes Ziel zu wählen.
* HKCU-Profile dürfen keine vertrauenswürdige Quelle für freigegebene Server,
  Pfade oder Berechtigungen sein. UI-Ausblenden schützt keine Konfiguration.
* `ApiAccess.ToString()` gibt `ApiKey` und `ApiSecret`, `Ftp.ToString()` das
  entschlüsselte Passwort aus. Das ist eine potentielle Offenlegung bei Logging,
  kein Nachweis einer tatsächlich erfolgten Protokollierung. Vor Einsatz von
  Geheimnissen entfernen; keine vollständigen Settings protokollieren.
* Passwortfelder nutzen `Data.Encrypt` aus einer mitgelieferten DLL. Verfahren,
  Schlüsselbindung und Schutzumfang sind aus dem hier vorliegenden Quellcode
  nicht nachgewiesen. Nicht für neue Zugangsdaten übernehmen.
* FTP-/SMTP-/Skriptaktionen, COM, Kommandozeile und Autosave können den neuen
  Dialog umgehen. Eine zentrale Prüfung muss jeden Einstiegspunkt abdecken.
* Veraltete Binär- und NuGet-Versionen benötigen eine eigene Schwachstellenprüfung.
  Dies ist noch kein vollständiges Security-Audit und keine Freigabe zur Produktion.

## Zu ändernde Komponenten

1. PrintJobWindow/ViewModel: Dateiname als Pflichtfeld, sichtbares Ziel, PDF fest,
   zugelassene Profile, eindeutige Statusanzeigen; E-Mail und Merge entfernen.
2. WorkflowFactory/InteractiveWorkflow/AutoSaveWorkflow/ComWorkflow und Startup:
   zentrale Richtlinienprüfung vor Konvertierung und erneut vor Übertragung.
3. Profile/SettingsHelper: getrennte verwaltete Richtlinien und persönliche Wünsche;
   Änderungen an generierten Klassen über Vorlage oder neue eigene Modelle.
4. PrinterTabViewModel und SetupHelper: Profile und Windows-Drucker getrennt
   verwalten, Zuordnungen konsistent aktualisieren, Änderungen mit UAC absichern.
5. AbstractJob/Aktionspipeline: ausschließlich erlaubte PDF-Ausgabe und expliziter
   Nextcloud-Adapter; keine Aktivierung alter Aktionen durch importierte Profile.
6. Installer/AssemblyInfo/Ressourcen: später abgestimmte Namen, Icons, Pfade,
   Produkt-GUIDs, Signierung, Upgrade/Deinstallation und Lizenzhinweise.

## Vorgeschlagene Zielstruktur

Bestehendes `src/` vorerst erhalten. Zusätzliche Projekte erst nach Baseline:

```text
src/                         ursprüngliche Engine und Windows-Integration
src/Product.Policy/          Profile, Berechtigungen, Ziel-Allowlist
src/Product.Nextcloud/       WebDAV, Fehlerabbildung, Credential-Schnittstelle
src/Product.Admin/           separat erhöhter Konfigurationsprozess
src/Product.Desktop/         schlanker WPF-Dialog (Integrationsentscheidung offen)
tests/Product.Policy.Tests/  sicherheitsrelevante Grenzfälle
tests/Product.Nextcloud.Tests/ HTTP-Verträge ohne echte Dokumente
design/                      WPF-Entwurf, Farbpalette, Vorschau
scripts/                     Diagnose, reproduzierbarer Build, Einrichtung
docs/                        Analyse, Lizenz, Sicherheit, Build-Nachweise
```

Ein kompletter Wechsel zu WinUI oder aktuellem .NET wird nicht gleichzeitig mit
der Funktionsreduktion begonnen. WPF lässt sich modern gestalten und vermeidet
zunächst eine zusätzliche Migration der Druckerintegration.

## Quellen

* [Stabiler Release](https://github.com/clawsoftware/clawPDF/releases/tag/0.9.3)
* [Originalcode am Tag](https://github.com/clawsoftware/clawPDF/tree/0.9.3)
* [Build-Anleitung des Maintainers](https://github.com/clawsoftware/clawPDF/wiki/Build-it-yourself)

Die mitgelieferte PSD-Datei wurde nicht verändert oder als endgültiges Branding
übernommen. Name und Logo bleiben bis zur Freigabe Platzhalter.
