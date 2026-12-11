# Entwicklungsplan

## Phase 0 – belastbare Ausgangsbasis (in Arbeit)

- [x] Stabile Version über GitHub-Releases bestimmen, Tag 0.9.3 klonen.
- [x] Eigener Git-Branch; Upstream-Historie und Original-Lizenz behalten.
- [x] Architektur, Abhängigkeiten, Lizenzgrenzen und Sicherheitsbefunde dokumentieren.
- [x] Unveränderten Original-Build versuchen und Ergebnis protokollieren.
- [x] Build Tools 2022 einrichten; Restore und unsignierten Entwicklungsbuild Release/x64 erfolgreich abschließen.
- [ ] Signierten Original-Release nachweisen; fehlende Upstream-Schlüssel durch eigene Signierstrategie lösen.
- [ ] Vollständigen MSI-Build mit Installer Projects 2022 nachweisen.
- [ ] Original in isolierter Windows-11-Testumgebung installieren und Testdruck prüfen.

**Abnahme:** sauberer Checkout des Tags, dokumentierte Toolversionen, erfolgreiche
Engine-/Native-/Installer-Builds; keine Verwechslung mit mitgelieferten Binärdateien.
Bis dahin keine größeren Änderungen am Produktionscode.

## Phase 1 – Anforderungen und Gestaltung

- [x] Vorläufige Farbwelt aus Olive, Salbei, Mandelblüte und Bougainvillea.
- [x] Separater WPF-Entwurf für den einfachen Druckdialog.
- [ ] Name, Logo, Programmsymbol und Farben mit Auftraggeber final abstimmen.
- [ ] Nextcloud-Version, erlaubte Server und Zielordner, Identitäten und Gruppen festlegen.
- [ ] Vertriebsmodell klären; zusätzliche Lizenzrechte erwerben oder betroffene Komponenten ersetzen.

**Abnahme:** freigegebener Benutzerablauf mit Pflichtdateiname, sichtbarem Ziel,
eindeutiger Aktion „Speichern und übertragen“ und verständlichen Fehlern.

## Phase 2 – Einstellungen und Profile

- Normaldrucker als Standardprofil, Chef Drucker als separates Profil.
- CRUD für alle Profile, stabile IDs und eindeutige Windows-Druckerzuordnungen.
- Einstellungsreiter für alle Benutzer mit getrennten Einstellungen pro Windows-Konto.
- Windows verwaltet Druckerrechte und die Ersteinrichtung der virtuellen Drucker.

**Abnahme:** Standardbenutzer kann die eigenen Profile ohne erhöhte Rechte
bearbeiten. Andere Windows-Konten behalten ihre Einstellungen.

## Phase 3 – schlanker PDF-Ablauf

- Neuen Dialog integrieren, Ausgabe auf PDF beschränken.
- Datei- und Kollisionsregeln, Abbruch, Fortschritt, Mehrbenutzersitzungen.
- Unerwünschte Aktionen zunächst zentral deaktivieren, danach Abhängigkeiten
  schrittweise entfernen. Vorher nachvollziehen, welche Basiskomponenten sie teilen.
- Lokale PDF-Ausgabe mit Testdokumenten prüfen; keine echten vertraulichen Dokumente.

**Abnahme:** echter Druck aus mehreren Windows-Anwendungen, korrekte Seiten,
Schriften, Dateiname und zuverlässiges Aufräumen auch nach Fehler/Neustart.

## Phase 4 – Nextcloud

- HTTPS-WebDAV-Adapter, benutzergebundene Anmeldung und Prüfung der Zielberechtigung.
- Upload nach „Speichern und übertragen“.
- Konfliktschutz, Abbruch, Zeitlimits, begrenzte Wiederholungen und bereinigte Logs.
- Vertragsprüfungen und Integration mit dediziertem freigegebenem Nextcloud-Testkonto.

**Abnahme:** Erfolg sowie 401/403/412/507, ungültiges TLS, fremde Redirects,
Netzabbruch und unklarer Uploadstatus geprüft. Gesperrte Transfers bleiben gesperrt.

## Phase 5 – wartbare Veröffentlichung

- Abhängigkeiten aktualisieren, Schwachstellen- und Lizenzinventar abschließen.
- Eigene Installer-Identität, Signatur, Upgrade, Reparatur und Deinstallation.
- Windows 11 x64 zuerst; weitere Architekturen separat freigeben.
- Tests für nicht administrative Benutzer und mehrere parallele Sitzungen.
- Quellcodepaket, Lizenzhinweise, Benutzerhandbuch und Wiederherstellung.
- GitHub-Updater integriert. Signierten MSI-Upgradepfad vom ersten installierten
  Paket zur nächsten Version einschließlich Erhalt der Drucker in einer VM prüfen.

**Abnahme:** reproduzierbare Release-Artefakte, vollständige Lizenzrechte,
nachgewiesene Richtliniendurchsetzung, dokumentierter Support-/Updateweg ohne
ungefragte Telemetrie oder versteckte Dateiübertragung.
