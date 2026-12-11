# Vorläufige Gestaltung

Version 0.1.2 nutzt ein eigenes blaues Zeichen mit Dokument, Blatt und
Luftblasen. Die Vektorquelle liegt in `src/clawPDF/Resources/PdfPrinterBrand.xaml`.
`scripts/Render-Brand.ps1` rendert daraus das Windows-Icon und die
PNG-Vorschau. Der Programmname bleibt ein Arbeitstitel.

Native WPF-Studie, getrennt vom Produktionscode. `PrintDialog.xaml` ist eine
statische Darstellung mit bearbeitbaren Standardfeldern, ohne Speichern,
Druckerinstallation, Anmeldung oder Netzwerkzugriff. Die Profilliste zeigt
Beispieldaten; Berechtigungen und Buttons sind noch nicht implementiert.

| Farbe | Hex | Rolle |
|---|---|---|
| Olivenblatt | `#52663E` | primäre Aktion und vorläufiges Symbol |
| Salbei | `#DFE7D7` | ruhige seitliche Fläche |
| Mandelblüte | `#FFFEFA` | Inhaltsfläche |
| Bougainvillea | `#A23C67` | sparsamer dekorativer Akzent |
| Dunkles Blattgrün | `#243B30` | Haupttext |
| Stein / Laub | `#EEEFE7` | Fensterhintergrund |

Segoe UI, große Abstände, klare Beschriftungen, ein primärer Abschlussknopf.
Der Dateiname ist Pflicht, das feste PDF-Format erscheint als Suffix. Das Ziel
wird aus dem Profil angezeigt. Bei lokaler Ausgabe heißt der Knopf „PDF speichern“.
„Speichern und übertragen“ startet den Auftrag bei gültigem Dateinamen und
zulässigem Profil.

Erfolgszustand: „PDF gespeichert und an Nextcloud übertragen.“ mit Zielanzeige.
Fehlerzustand: konkrete Ursache und passende Aktion, etwa „Ziel nicht erreichbar.
Bitte prüfen Sie die Verbindung.“ Kein Erfolg bei nur lokaler Konvertierung.
Fehler nicht nur durch Farbe kommunizieren; Status für Screenreader ankündigen.

Der Reiter „Einstellungen“ ist für alle Benutzer zugänglich. Version 0.1
bietet Profilname, Startordner und automatisches Öffnen der gespeicherten PDF.
Änderungen werden pro Windows-Konto gespeichert.

Noch zu prüfen: Tastaturnavigation, Tab-Reihenfolge, hohe Kontraste, Screenreader,
150/200-%-Skalierung, kleine Displays und dunkles Design. Die feste Vorschaugröße
ist keine endgültige responsive Fensterimplementierung.

Vorschau erzeugen:

```powershell
pwsh.exe -NoProfile -STA -File .\scripts\Render-Design.ps1
```

Name, P-Symbol, Farben und botanisches Motiv sind austauschbare Platzhalter.
Die angegebene PSD bleibt unangetastet. Vor Übernahme werden Logo, Icon-Ableitungen
und endgültige Benennung mit dem Auftraggeber abgestimmt.
