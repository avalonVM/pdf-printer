# Orbit-Design

Orbit ist die gemeinsame Designsprache für eigenständige Windows-Programme. Der PDF Drucker trägt sie als erste Anwendung. Graphit gibt dem Fenster einen klaren Rahmen, Signalorange hebt die Hauptaktion hervor, und schräge Flächen geben der Oberfläche ihren sportlichen Charakter.

## Farben

| Rolle | Farbe | Einsatz |
|---|---|---|
| Graphit | `#202329` | Fensterkopf, Navigation, Symbolgrund, dunkler Teil des Streifenmotivs |
| Signalorange | `#FF762E` | Hauptaktion, Logoakzente und Streifenmotiv |
| Text auf Signalorange | `#1D120B` | Beschriftung der primären Schaltfläche |
| Apricot | `#FFB386` | Aktiver Reiter, Fokus und Hover auf Graphit |
| Heller Text auf Graphit | `#E4E6EA` | Inaktive Reiter und Versionshinweis |
| Weiß | `#FFFFFF` | Inhaltsflächen, Logo-Blatt und App-Name auf Graphit |
| Hellgrau | `#F1F2F4` | Titelband, Formulareingaben und sekundäre Schaltflächen |
| Text | `#181B20` | Überschriften, Formularwerte und Beschriftungen |
| Sekundärtext | `#4E545E` | Hilfetexte und deaktivierte Beschriftungen |
| Helle Auswahlfläche | `#FFE0CC` | Optionale Auswahlmarkierung für Listen |
| Kontrollrahmen | `#7F858E` | Eingabefelder und sekundäre Schaltflächen |
| Trennlinie | `#C8CCD1` | Struktur und Unterteilung von Inhaltsbereichen |
| Dunkelorange | `#A33300` | Fokus und interaktive Konturen auf hellem Grund |
| Erfolg | `#215E42` | Positive Rückmeldung |
| Fehler | `#A12632` | Validierungsfehler und kritische Zustände |

Für normalen Text gilt ein Kontrastziel von mindestens 4,5 zu 1. Verwende dunkle Beschriftungen auf Signalorange und Apricot auf Graphit. Gib Erfolg und Fehler als Text aus, damit der Zustand auch ohne Farberkennung verständlich bleibt. Bei Tastaturfokus bleibt eine erkennbare Kontur sichtbar. Inaktive Bedienelemente erhalten eine graue Fläche und eine lesbare Beschriftung.

## Schrift

**Chakra Petch** ist die Hausschrift für App-Namen, Navigation, Überschriften, Schaltflächen und Formulare. Die kantigen Formen passen zum Streifenmotiv. Groß- und Kleinschreibung entsprechen normalem Deutsch.

| Element | Größe in WPF-DIP | Schnitt |
|---|---:|---|
| Seiten- und Dialogtitel | 32 | Bold 700 |
| Programmname im Fensterkopf | 16 bis 17 | Bold 700 |
| Eingabefelder und Fließtext | 14 | Regular 400 |
| Formularlabels und aktiver Reiter | 14 | SemiBold 600 |
| Primäre Schaltflächen | 14 | Bold 700 |
| Zusatzinformationen | 13 bis 14 | Regular 400 |

Die Windows-App bettet die statischen TTF-Schnitte Regular, Medium, SemiBold und Bold ein. Segoe UI dient als Fallback. Chakra Petch steht unter der SIL Open Font License 1.1. Die Lizenz wird zusammen mit der App ausgeliefert. [Schrift und Lizenz bei Google Fonts](https://github.com/google/fonts/tree/main/ofl/chakrapetch)

## Formen und Abstände

- Fenster behalten die Windows-Fensterleiste mit ihren gewohnten Bedienelementen. Direkt darunter steht der graphitfarbene App-Kopf mit Zeichen, Name und optionaler Versionsangabe.
- Navigation und App-Kopf bilden eine gemeinsame dunkle Fläche. Der aktive Reiter erscheint in Apricot mit einer 3 DIP starken Unterlinie.
- Das Titelband ist hellgrau. Titel und kurzer Hilfetext stehen links. Die diagonalen Graphit- und Orangestreifen laufen rechts bis an den Rand. In der Windows-Referenz ist der Motivbereich 210 DIP breit. Bei schmaleren Nachfolge-Apps bleibt genügend Platz zwischen Text und Motiv.
- Inhaltsflächen sind weiß. Hauptbereiche haben rund 24 DIP seitlichen Innenabstand. Innerhalb von Formularen liegen zusammengehörige Elemente etwa 8 bis 12 DIP auseinander.
- Schaltflächen verwenden einen Eckradius von 4 DIP und mindestens 34 DIP Höhe. Der Eckradius des quadratischen Logos beträgt etwa zwölf Prozent seiner Breite.
- Glatte Vollfarben, klare Kanten und feine Trennlinien prägen die Oberfläche. Die Diagonale bleibt dem Logo und dem Titelband vorbehalten.

## Logo und App-Symbol

Das **PDF-Blatt** sitzt auf einem abgerundeten Graphitquadrat. Das Blatt ist weiß und wird oben rechts durch eine orange Falz ergänzt. Ein kleiner dunkler Schlitz trennt die Blattpartien. Unten rechts greift ein orangefarbener Schrägschnitt die Diagonale des Titelbands auf. Das Zeichen enthält keine Buchstaben und lässt sich dadurch auch allein verwenden.

Im Fensterkopf steht das Zeichen links neben „PDF Drucker“. Im Startmenü, in der Taskleiste und in der Liste der installierten Programme steht es für sich. Das ICO enthält Formate in 16, 24, 32, 48, 64, 128 und 256 Pixeln. Für andere Programme in der Orbit-Familie bleiben quadratischer Graphitgrund, helle Form und Signalorange erhalten. Das Motiv kann sich an der Funktion des jeweiligen Programms orientieren.

## Bedienelemente und Zustände

- **Hauptaktion** erhält Signalorange mit dunkler Schrift. „Profil speichern“ und „Weiter zum Speicherort“ sind die Beispiele im PDF Drucker.
- **Nebenaktionen** erscheinen hellgrau mit dunklem Text und sichtbarem Rand. Beschriftungen verwenden ein direktes Verb, etwa „Ordner wählen“.
- **Eingabefelder** zeigen das Label oberhalb des Felds. Pflichtfelder tragen ein Sternchen. Ein Fehler steht in der Nähe des betreffenden Felds und benennt die erforderliche Korrektur.
- **Fortschritt** erhält eine kurze Tätigkeitsbeschreibung und bei unbestimmter Dauer einen Fortschrittsbalken.
- **Systemdialoge** für Dateiauswahl, Windows Installer und Benutzerkontensteuerung behalten ihre Windows-Darstellung.

## Referenz im PDF Drucker

Die Übersicht bietet einen Einstieg in das Drucken und führt zu Updates, Lizenzen und Deinstallation. Im Einstellungsreiter stehen links die Druckprofile auf hellgrauem Grund. Das gewählte Profil erhält die helle Auswahlfläche und eine dunkelorange Kontur. Rechts stehen Profilname, Windows-Druckerstatus und die Felder für den lokalen Startordner und Nextcloud. Updateprüfung und Lizenzhinweise sind im Fußbereich erreichbar. Der Speicherdialog verwendet dieselbe Hierarchie und hebt den Pflicht-Dateinamen sowie die nächste Aktion hervor.

Die WPF-Ressourcen liegen in `src/clawPDF/Resources/PdfPrinterControls.xaml`. Die verbindliche Geometrie des PDF-Blatts liegt in `src/clawPDF/Resources/PdfPrinterBrand.xaml`. `scripts/Render-Brand.ps1` rendert daraus das Windows-Symbol.
