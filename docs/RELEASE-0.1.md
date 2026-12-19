# PDF Drucker 0.1

Testversion für Windows 11 x64. PDF Drucker ist der Arbeitstitel.
Für die Erstinstallation die aktuelle [MSI-Datei von GitHub](https://github.com/avalonVM/pdf-printer/releases/tag/v0.1.7)
ausführen.
Falls Windows die
Laufzeit nicht schon hat, zuerst das aktuelle [Microsoft Visual C++ Redistributable
(x64)](https://aka.ms/vc14/vc_redist.x64.exe) installieren.

Öffne nach der Installation **PDF Drucker** im Startmenü. Unter **Einstellungen**
kannst du als normaler Windows-Benutzer Profile anlegen, bearbeiten und löschen.
Wähle links einen Drucker aus. Rechts siehst du seinen Status und seine Einstellungen.
Du kannst pro Profil festlegen, in welchem Ordner der Speicherdialog startet und
ob die PDF anschließend geöffnet wird. Beim Drucken stehen **Normaldrucker**
und **Chef Drucker** zur Wahl. Jedes weitere Profil erhält beim Speichern
einen gleichnamigen virtuellen Windows-Drucker. Bereits vorhandene Profile
lassen sich über **Einstellungen → Drucker einrichten** nachrüsten.
Der Druckdialog wählt das Profil des gewählten Druckers voraus, fragt den Dateinamen ab und
verwendet das PDF-Format.

Windows kann bei der Erstinstallation Administratorrechte anfordern, weil
virtuelle Drucker systemweit eingerichtet werden. Windows kann diese Bestätigung
auch beim Anlegen, Umbenennen und Löschen einer Warteschlange anzeigen.
Änderungen an Startordnern und Nextcloud-Zielen brauchen keine erhöhten Rechte.
Der Installer verwendet die PostScript-Dateien
aus Windows. Bei aktivierter Windows-Richtlinie gegen Drittanbieterdruckertreiber
oder einer bereits vorhandenen clawPDF-Installation kann das Setup abbrechen.

Unter **Einstellungen → Nextcloud-Link** kannst du je Profil einen
normalen Nextcloud-Freigabelink für „Nur Upload“ ohne Passwort einfügen.
Die öffentliche WebDAV-Schnittstelle dafür gibt es ab Nextcloud 29.
Alternativ einen HTTPS-WebDAV-Link, Benutzernamen und ein App-Passwort speichern.
Nach „Speichern und übertragen“ wählst du den lokalen Speicherort. Anschließend
lädt das Programm die erzeugte PDF in den sichtbaren Nextcloud-Ordner hoch.
Auf dem Server vorhandene Dateien werden nicht überschrieben.

Mit **Nur hochladen** entfällt die Ordnerauswahl. Du gibst weiterhin den
Dateinamen ein. Die App erstellt pro Auftrag eine temporäre PDF unter
`%LOCALAPPDATA%\PdfPrinter\Uploads` und löscht sie nach Bestätigung durch
Nextcloud. Bei Uploadfehlern zeigt sie den lokalen Pfad an. Die Datei bleibt
bis zur manuellen Entfernung erhalten. Bei bestehenden Profilen ist die
Option zunächst ausgeschaltet.

Die neue Version liest den öffentlichen Updatekanal ohne GitHub-Anmeldung.
Ab 0.1.5 beendet sich PDF Drucker nach der Paketprüfung. Ein separater
Helfer wartet auf das Prozessende und startet dann Windows Installer.
Über **Übersicht → Deinstallieren …** oder **Windows → Installierte Apps**
kannst du die App und ihre virtuellen Drucker entfernen. Persönliche
Profile und gespeicherte PDFs bleiben erhalten.
Der Installer führt `V_M99` als Hersteller. Windows kann weiterhin
„Unbekannter Herausgeber“ anzeigen, da dieses MSI keine Authenticode-Signatur hat.
Die Anwendung prüft Folgepakete anhand ihrer eigenen Projektsignatur.

## Quellen und Lizenz

Der zugehörige [Quellstand](https://github.com/avalonVM/pdf-printer/tree/v0.1.7)
und die [Buildskripte](https://github.com/avalonVM/pdf-printer/tree/v0.1.7/scripts)
liegen im Projekt. Die Anwendung basiert auf [clawPDF 0.9.3](https://github.com/clawsoftware/clawPDF/tree/0.9.3).
Copyright Andrew Hess / clawSoft und die Hinweise der jeweiligen Komponenten
bleiben in den beiliegenden Lizenzdateien erhalten. Der Quellstand zu
[Ghostscript 10.01.1](https://github.com/ArtifexSoftware/ghostpdl-downloads/releases/tag/gs10011)
ist beim Hersteller verfügbar. Die Testversion wird kostenlos zur Erprobung
bereitgestellt. Weitere Vertriebsfälle siehe `docs/LIZENZPRUEFUNG.md`.
