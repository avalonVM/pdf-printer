# Lizenzprüfung vor Weitergabe

Stand: 10.12.2026. Technische Prüfung der im stabilen Quellbaum enthaltenen Texte;
offene Rechtefragen sind ausdrücklich keine abgeschlossene Vertriebsfreigabe.

## clawPDF und AGPL v3

Modifikation, eigener Name und auch entgeltliche Weitergabe sind unter den
Bedingungen der AGPL grundsätzlich möglich. Bei Weitergabe einer abgeleiteten
Anwendung sind insbesondere Lizenz- und Urheberhinweise zu erhalten, Änderungen
und Änderungsdatum kenntlich zu machen und der entsprechende vollständige
Quellcode einschließlich nötiger Build-/Installationsskripte AGPL-konform
bereitzustellen. Empfängern dürfen diese Rechte nicht durch zusätzliche
Beschränkungen entzogen werden. Interaktive Oberflächen müssen die anwendbaren
rechtlichen Hinweise zugänglich halten. Ein vollständiger proprietärer Fork ist
auf Grundlage dieser Lizenz nicht vorgesehen.

Abschnitt 13 betrifft modifizierte Software, mit der Nutzer über ein Netzwerk
interagieren: diesen Nutzern ist eine Möglichkeit zum Erhalt des entsprechenden
Quellcodes anzubieten. Ein WebDAV-Upload allein ist nicht automatisch ein
Serverangebot des Forks; Netzwerkdruck und die konkrete Bereitstellung sind
gesondert zu beurteilen. Keine pauschale Gleichsetzung von interner Nutzung,
Weitergabe und Netzwerkbetrieb.

AGPL erteilt keine pauschalen Markenrechte. Eigener Name und eigene Symbole
können verwendet werden, ohne Herkunft oder Zustimmung von clawSoft/pdfforge
vorzutäuschen. Urheber- und Lizenzangaben bleiben im Bereich „Über / Lizenzen“
und in der Distribution sichtbar. Der endgültige Name benötigt die Freigabe
des Auftraggebers und eine gesonderte Markenprüfung.

## Zusätzliche Lizenzgrenzen

`DataStorage.dll` und `DynamicTranslator.dll` stehen laut Projekt unter der
mitgelieferten **pdfforge Freeware License 1.1**, nicht einfach unter AGPL.
Der Text gestattet bestimmte freie Programme und kommerzielle Nutzung im
Unternehmen, verlangt aber für die Verwendung in kommerziellen Anwendungen
eine separate Lizenz und beschränkt Verkauf sowie Modifikation der Bibliotheken.
Der geplante Vertriebsfall muss daher vor Weitergabe geklärt werden. Mögliche
Wege: Rechte schriftlich klären oder beide Bibliotheken durch unabhängig
implementierte, passend lizenzierte Lösungen ersetzen. Ihre bloße Aufnahme
im Upstream beweist keine freie Weiterlizenzierung des gesamten Pakets.

Microsoft-PostScript-Dateien sind separat urheberrechtlich geschützt. Vor einem
eigenen Installer sind die konkreten Redistributionsrechte zu prüfen. Ein
öffentliches Git-Repository allein ist kein ausreichender Nachweis.

clawmon: GPL v2, SystemWrapper: Ms-PL, iText/Ghostscript: AGPL, NLog: BSD,
PdfToSvg/ftplib: MIT. Die jeweils tatsächlichen Lizenztexte und Hinweise beilegen.
Die Kompatibilität der konkreten Kombination und des gewählten Vertriebsmodells
bleibt als Freigabepunkt dokumentiert. Bestehende CC-BY-ND-Icons nicht umgestalten;
für das neue Branding eigene Code-/Vektor-Icons einsetzen.

## Vor Veröffentlichung erforderlich

* Vollständige Komponenten-/Lizenzliste inklusive transitiver Pakete und nativer
  Binärdateien, Herkunft und Prüfsummen erstellen.
* Rechte an Freeware-DLLs, Microsoft-Dateien, Fonts, ICC-Profilen und Sprachdaten
  prüfen; ungenutzte Bestandteile aus dem eigenen Installer ausschließen.
* Quellcodebereitstellung, Build-Reproduzierbarkeit, Änderungsnachweise,
  Lizenzdialog und Installation gemeinsam prüfen.
* Keine upstream Signierschlüssel als eigene Identität verwenden; Zertifikat und
  Schlüsselverwaltung für das eigene Produkt separat einrichten.

## Primärquellen

* [AGPL-Lizenz am geprüften Tag](https://github.com/clawsoftware/clawPDF/blob/0.9.3/LICENSE), insbesondere Abschnitte 4–6, 7 und 13.
* [Mitgelieferte Lizenztexte](https://github.com/clawsoftware/clawPDF/tree/0.9.3/src/clawPDF/docs/licenses).
* [Upstream-Komponentenliste](https://github.com/clawsoftware/clawPDF/tree/0.9.3#third-party).
