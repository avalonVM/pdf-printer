# GitHub-Updates

Installiere Version 0.1.3 einmal über das MSI. Sie verwendet den öffentlichen
GitHub-Releasekanal von `avalonVM/pdf-printer` ohne Anmeldung oder Token.

Die App sucht danach beim Öffnen des Hauptfensters höchstens einmal täglich
nach einer veröffentlichten Version. **Nach Updates suchen** prüft sofort.
Download und Installation starten erst nach deiner Bestätigung. Dabei kann
Windows eine Administratorbestätigung verlangen. Ab Version 0.1.5 schließt
die App nach dem Download und der Paketprüfung ihr Hauptfenster regulär.
Ein separater Helfer wartet bis zu fünf Minuten auf das Prozessende, damit
laufende Druckaufträge sich beenden lassen. Danach prüft er das Paket erneut
und startet Windows Installer. Der Installer ersetzt die alte MSI-Version
im selben Vorgang. Nach Erfolg oder Abbruch lässt sich die App erneut öffnen.

Das Programm prüft den GitHub-Hash und die getrennte RSA-Projektsignatur mit
dem im Programm enthaltenen öffentlichen Schlüssel. Außerdem prüft es
MSI-Familie, Paketversion und Installationsbereich. Der private Projektschlüssel
`PdfPrinter-Release-Signing-v1` wird als nicht exportierbarer CNG-Schlüssel im
Windows-Konto des Release-Erstellers gehalten. Eine Projektsignatur ändert die
Windows-Herausgeberanzeige nicht. Dafür kann ein vertrauenswürdiges
Authenticode-Zertifikat verwendet werden.

## Ein Update bauen

1. Dateiversion in `src/clawPDF/Properties/AssemblyInfo.cs` erhöhen und die
   x64-Anwendung sowie den Portmonitor neu bauen.
2. MSI mit `scripts/Build-Installer.ps1` und WiX 3.14.1 erstellen.
   Die MSI-Version wird aus der Anwendung übernommen. Die Upgrade-ID bleibt fest.
3. Wenn ein vertrauenswürdiges Authenticode-Zertifikat vorhanden ist, zuerst
   das MSI damit signieren. Dann `scripts/Sign-ProjectUpdate.ps1 -Msi <Paket>`
   ausführen. Die Datei `.msi.sig` signiert genau die Bytes des endgültigen MSI.
4. MSI und `.msi.sig` gemeinsam als GitHub-Release mit Tag `v<Version>`
   hochladen. Der automatische Kanal liest veröffentlichte Releases, die auf
   GitHub nicht als Vorabversion markiert sind.

Historische Installationen, die bereits ein Herausgeberzertifikat in
`HKLM\SOFTWARE\PdfPrinter\Updates` festgelegt haben, verlangen zusätzlich
dessen gültige Authenticode-Signatur. Den CNG-Schlüssel und den GitHub-Token
niemals im Repository ablegen. Ein verlorener Projektschlüssel erfordert
eine neue manuelle Grundinstallation mit dem neuen öffentlichen Schlüssel.

## Teststatus

Paket und Projektsignatur lassen sich lokal prüfen. Für die Abnahme des
Installationswechsels in einer Windows-11-VM zuerst Version 0.1.5 installieren,
einen Profilordner setzen und anschließend über den eingerichteten Kanal auf
eine neuere signierte Version aktualisieren. Prüfen, ob der App-Prozess vor
Start von Windows Installer beendet ist. Drucker, Profilordner und Testdruck
nach dem Upgrade prüfen.
