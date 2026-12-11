# Einstellungen, Datenschutz und Nextcloud

**Stand 0.1:** Profile werden pro Windows-Benutzer im Einstellungsreiter
verwaltet. Der frühere Entwurf eines Administrationsbereichs ist verworfen.
Die folgende Architekturstudie dokumentiert frühere Überlegungen. Für die
spätere Nextcloud-Integration gelten benutzergebundene Anmeldung, die
Berechtigungen des Servers und die Sicherheitsrichtlinien des Betriebsumfelds.

Seit 0.1.2 kann jedes Profil einen eigenen HTTPS-WebDAV-Ordner verwenden.
Link, Benutzername und App-Passwort werden für das jeweilige Windows-Konto
verschlüsselt. Der Druckdialog zeigt das Ziel vor dem Klick auf „Speichern und
übertragen“. Die PDF wird zuerst lokal gespeichert und danach hochgeladen.
Ein vorhandener Name auf Nextcloud löst einen Konflikt aus. Wenn der Upload
scheitert, bleibt die lokale PDF erhalten.

## Vertrauensgrenzen

Der normale Druckprozess bleibt ohne administrative Rechte. Ein separater,
per UAC erhöhter Administrationsprozess verwaltet Profile, Druckerzuordnungen,
zulässige Windows-SIDs/Gruppen und Zielkonfigurationen. Änderungen werden über
eine eng begrenzte Schnittstelle validiert. Ein dauerhaft privilegierter Dienst
wird nur eingeführt, falls sich dafür ein konkreter Bedarf ergibt.

Verwaltete Richtlinien liegen unter ProgramData mit Schreibrechten ausschließlich
für Administratoren/SYSTEM. ACLs müssen vom Installer gesetzt und geprüft werden.
Vertrauliche Zielkonfigurationen zusätzlich verschlüsseln; normale Leser erhalten
nur die für ihren Auftrag notwendigen Informationen. DPAPI mit LocalMachine
ersetzt keine ACL und ist keine Benutzerautorisierung. Benutzergebundene
Nextcloud-Zugangsdaten bevorzugt im Windows Credential Manager speichern;
im Profil steht nur eine Referenz. Keine Passwörter in JSON, Registryexporten,
Kommandozeilen oder Logs. Die Identität für unbeaufsichtigte Transfers ist offen.

Zugriffsprüfung anhand des aktuellen Windows-Tokens, nicht anhand eines
frei übergebenen Benutzernamens. „Chef Drucker“ ist ein Profilname, keine
Berechtigung. Zugehörigkeit zu zugelassenen Gruppen und Drucker-ACLs getrennt
prüfen. Auch bestehende Profile müssen angelegt, bearbeitet und gelöscht werden
können. Löschen bei aktiven Aufträgen blockieren oder kontrolliert auslaufen lassen;
keine automatische Umleitung an einen anderen Empfänger. Änderungen versionieren,
Auftrag an eine Profilrevision binden und vor dem Upload erneut autorisieren.

## Ablauf

1. Druckauftrag und zugeordnetes Profil bestimmen, Berechtigung und Richtlinie prüfen.
2. Nur erlaubte Profile anzeigen; keine technischen Zieleingaben im Benutzerdialog.
3. Pflichtfeld Dateiname validieren, `.pdf` ergänzen, Unicode normalisieren.
   Keine Pfadtrenner, `..`, Steuerzeichen, reservierten Windows-Namen, abschließenden
   Punkte/Leerzeichen oder überlangen Namen akzeptieren. Existierende Datei nicht
   still überschreiben. Regeln lokal und auf WebDAV-Zielen konsistent anwenden.
4. Ziel klar anzeigen. „Speichern und übertragen“ startet die externe Übertragung
   an das administrativ freigegebene Ziel. Abbruch überträgt nichts.
5. In einem benutzergebundenen temporären Ordner mit restriktiven ACLs PDF erzeugen.
6. Vor Übertragung Richtlinie erneut prüfen; HTTPS und Zertifikat regulär validieren.
7. Erfolg erst nach bestätigtem Serverergebnis melden. Abbruch/Fehler mit verständlichem
   Status, keine erfundenen Erfolge und kein stiller Zielwechsel.
8. Temporäre Dateien nach Abschluss oder dokumentierter Ablaufzeit entfernen.
   Fehlerreste in geschütztem Zustand aufbewahren; Aufbewahrungsfrist administrativ
   festlegen. Vollständiges sicheres Löschen auf SSD wird nicht versprochen.

## WebDAV-Adapter

Nextcloud unterstützt authentifizierte Dateioperationen unter
`/remote.php/dav/files/{user}/...` und Uploads per PUT.
[Nextcloud-Dokumentation](https://docs.nextcloud.com/server/latest/developer_manual/client_apis/WebDAV/basic.html).
Serverbasis und Zielordner kommen ausschließlich aus der administrativen Allowlist.
Benutzer- und Dateinamen pro Pfadsegment URI-encodieren; keine freie absolute
Ziel-URL aus Auftrag oder Profilimport übernehmen. HTTPS erzwingen, Userinfo in
URLs verbieten, automatische Weiterleitungen deaktivieren. Credentials niemals
an einen anderen Host weiterreichen. OS-/Proxy-/DLP-Regeln unverändert beachten.

Ein App-Passwort oder Nextcloud Login Flow v2 ist später abhängig von der
bereitgestellten Nextcloud-Version auszuwählen. Keine echten Zugangsdaten im
Repository. Derzeit ist kein Server verbunden und kein Dokument hochgeladen.

| Situation | Verhalten |
|---|---|
| 201/204 | Erfolg gemäß vereinbarter Kollisionsstrategie; nicht blind überschreiben |
| 401 | Anmeldung erforderlich; Geheimnisse nicht ausgeben |
| 403 | Zugriff verweigert; keine Umgehung oder alternatives Ziel |
| 404/409 | Zielordner/Elternordner prüfen, keine automatische Zieländerung |
| 412 | Namenskonflikt bei `If-None-Match: *`, neuen Namen anbieten |
| 413/507 | Größenlimit/Speicherplatz melden |
| 429/5xx | begrenzte Wiederholung mit Backoff, Retry-After berücksichtigen |
| Timeout/Verbindungsabbruch | Ergebnis kann unklar sein; vor Wiederholung Remotezustand abgleichen |
| TLS-/Proxyfehler | abbrechen, Sicherheitsprüfung nicht deaktivieren |

MVP: vorhandener Zielordner, ein normaler PUT mit `If-None-Match: *`, keine
öffentlichen Freigabelinks. Chunking, große Dateien und atomare Remote-Abwicklung
erst nach Bedarf und Server-Kompatibilitätstest. Kein Hintergrund-Retry nach
Widerruf der Freigabe. Logs enthalten nur Vorgangs-ID, Phase und bereinigten
Fehlercode; keine Inhalte, Dateinamen, Tokens, Auth-Header oder vollständigen URLs.

## Erforderliche Abnahmetests

Standardbenutzer kann Richtlinien weder per UI noch direkt ändern; unzulässiges
Profil scheitert auch per CLI/COM/Autosave; entfernte Gruppenzugehörigkeit und
widerrufene Ziele werden vor Upload erkannt; URI-Traversal und Namenskonflikte;
gültiges/ungültiges TLS, Redirect an fremden Host, 401/403/412/507, Timeout nach
erfolgreichem PUT, Abbruch, Neustart und vertrauliche temporäre Dateien. Keine
automatischen Internetzugriffe im Offline-/Nichtfreigabe-Fall.
