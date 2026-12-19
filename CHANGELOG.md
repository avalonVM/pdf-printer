# Änderungsprotokoll

## 0.1.8

- Gleichzeitige Meldungen desselben Druckauftrags werden zusammengefasst. Nur ein Verarbeitungsthread öffnet den Speicherdialog.

## 0.1.7

- „Nur hochladen“ überspringt die Ordnerauswahl und löscht die temporäre PDF nach bestätigtem Nextcloud-Upload. Bei Fehlern zeigt die App den Wiederherstellungspfad an.

## 0.1.6

- Die Einstellungen zeigen alle Druckprofile in einer Seitenliste. Rechts stehen
  der Name des gewählten Profils, sein Windows-Druckerstatus und seine Einstellungen.
- Updateprüfung und Lizenzhinweise sind auch im Fußbereich der Einstellungen erreichbar.

## 0.1.5

- Orbit-Oberfläche mit Graphit, Signalorange, Chakra Petch und dem PDF-Blatt als App- und Startmenü-Symbol.
- Einstellungen, Speicherdialog, Konvertierungsfortschritt und Lizenzansicht greifen das neue Design auf.
- Nach der Prüfung des Updatepakets beendet sich die App regulär. Ein separater Helfer wartet auf das Prozessende, prüft das Paket erneut und startet Windows Installer.

## 0.1.4

- Jedes Druckprofil erhält eine eigene Windows-Druckerwarteschlange. Beim
  Drucken wählt die App das zugehörige Profil voraus. Umbenennen und Löschen
  wirken auch auf den Windows-Drucker.
- Bereits gespeicherte Profile können unter „Drucker einrichten“ nachgerüstet
  werden.
- Das App-Symbol ist im Windows-Installer ausdrücklich für das Startmenü und
  die Liste installierter Programme hinterlegt.

## 0.1.3

- Deinstallation aus der App erreichbar. Windows Installer kann belegte
  Programmdateien wie gewohnt behandeln. Die Druckerbereinigung startet die
  Windows-Druckwarteschlange nicht neu.
- GitHub-Updates lesen öffentliche Releases ohne Anmeldung. Die Prüfung der
  Projektsignatur bleibt aktiv.
- Nextcloud-Freigabelinks für „Nur Upload“ ohne Passwort direkt im Profil
  eintragen. WebDAV mit Anmeldung bleibt als zweite Möglichkeit verfügbar.
- Mitgelieferte Windows-PostScript-Dateien und historisches Upstream-MSI
  aus dem aktuellen Quellstand entfernt.

## 0.1.2

- Lesbare Beschriftungen im hellen und dunklen Windows-Umfeld sowie eigenes
  blaues Symbol aus Dokument, Blatt und Luftblasen.
- Optionales Nextcloud-WebDAV-Ziel je Profil. Zugang geschützt speichern,
  lokalen Speicherort wählen und mit der sichtbaren Übertragungsaktion hochladen.
- Update-Zugang in der Oberfläche einrichten. GitHub-Installer werden anhand
  einer Projektsignatur geprüft und nach Rückfrage mit Windows Installer installiert.

## 0.1.1 – Installer-Korrektur

- Die Abfrage der Windows-Buildnummer entfällt. Windows Installer prüft die
  Kompatibilität des x64-Pakets selbst.
- Paket-Hersteller `V_M99` eingetragen. Für die verifizierte Herausgeberanzeige
  ist ein vertrauenswürdiges Code-Signing-Zertifikat erforderlich.

## 0.1.0 – private Testversion

- Einstellungsreiter für persönliche Druckprofile ohne erhöhte Rechte.
- Lokaler PDF-Druckdialog mit Pflichtdateiname und Profilwahl.
- Windows-11-x64-MSI mit WiX und zwei virtuellen Druckern. Die PostScript-Dateien
  stammen aus dem Windows-Treiberspeicher.

## Unreleased – Updates

- Berechtigungs-Checkbox aus dem Druckdialog-Entwurf entfernt. Profilrechte und
  das konfigurierte Ziel bleiben Teil des geplanten Druckablaufs.
- Automatische GitHub-Updateprüfung beim Öffnen des Hauptfensters mit manueller
  Suche, Bestätigung vor Download, Paketprüfung und Windows Installer.
- Eigenständige MSI-Upgradefamilie für x64 und Bedingungen zum Erhalt bereits
  eingerichteter Drucker bei App-Updates vorgesehen.
- Einrichtung und Release-Ablauf dokumentiert. Signierter Windows-11-Upgrade-Test
  steht aus.

## Unreleased – 10.12.2026

Fortsetzung und Buildnachweis: 11.12.2026.

### Hinzugefügt

- Projektanalyse, Komponentenplan, Abhängigkeits- und Lizenzübersicht.
- Sicherheits- und Nextcloud-Konzept sowie strukturierter Entwicklungsplan.
- Reproduzierbare Diagnose-, Inventar- und Build-Skripte.
- WPF-Designentwurf mit vorläufigen Mallorca-Pflanzenfarben und neutralem Branding.
- Visual Studio Build Tools 2022 eingerichtet; unsignierter Entwicklungsbuild
  Release/x64 erfolgreich, ohne Änderung an Produktionsquellen.

### Ausgangsbasis

- clawPDF 0.9.3, Commit `0785746b5929dcb16856995a04438ec753830dbc`.
- Original-README unter `docs/upstream/README.md` erhalten.
- Keine Änderungen an Produktionsquellen, kein eigener Drucker installiert,
  keine Nextcloud-Verbindung und kein Dokumentupload.
- Build-Ergebnisse und verbleibende Voraussetzungen: `docs/BUILD-STATUS.md`.
