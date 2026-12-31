# Ableton Painter

## Installation und Nutzung

> **Wichtig:** Es gibt aktuell noch keine installierbare Ableton-Painter-Anwendung. Das Repository enthält bewusst zuerst die Machbarkeitsgrundlage. Installierbar ist im Moment nur die Projektgrundlage; nutzbar ist bereits die UI-Automation-Probe. Sie prüft, ob das geplante Prinzip auf echtem Ableton Live 12 überhaupt funktionieren kann.

### Voraussetzungen

- Windows 10 oder Windows 11, x64
- Ableton Live 12
- PowerShell
- Git oder GitHub CLI

Für die Probe ist **kein** .NET-SDK und keine weitere Installation nötig. Das spätere Windows-Programm soll auf .NET 8 und WPF basieren.

### 1. Repository installieren

Mit GitHub CLI:

```powershell
gh repo clone Dominic-Hostettler/Ableton-Painter
cd Ableton-Painter
```

Alternativ mit Git:

```powershell
git clone https://github.com/Dominic-Hostettler/Ableton-Painter.git
cd Ableton-Painter
```

### 2. Ableton Live 12 öffnen

Öffne Ableton Live 12 und lade ein kleines Set mit ein paar Spuren, Clips, Mixer-Elementen und mindestens einem Gerät.

### 3. Probe starten

Im Repository-Ordner in PowerShell ausführen:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1
```

Bewege die Maus langsam über Bedienelemente in Ableton. Die Probe zeigt an, welches UI-Automation-Element jeweils unter dem Mauszeiger erkannt wird, zum Beispiel:

- Name
- ControlType
- AutomationId
- Prozess
- Bounding Rectangle
- übergeordnete Elemente

Beenden mit `Ctrl+C`.

### 4. Einzelprobe als JSON erzeugen

Maus über ein Ableton-Element bewegen und dann ausführen:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1 -Once
```

Nur Ableton-Fenster anzeigen:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1 -OnlyAbleton
```

### 5. Ergebnis einordnen

Die genaue Auswertung steht in [docs/uia-probe.md](docs/uia-probe.md). Kurz gesagt:

- **Good:** Element und sichtbare Fläche stimmen ungefähr überein.
- **Coarse:** Das erkannte Rechteck ist zu groß oder zu klein.
- **Container only:** Es wird nur ein Panel oder Fenster erkannt.
- **None:** Es wird kein brauchbares Element erkannt.

Erst wenn genügend Elemente als **Good** oder **Coarse** erkannt werden, lohnt sich der Bau des eigentlichen Prototyps.

## Ziel des Projekts

Ableton Painter soll später so funktionieren:

1. Du hältst eine konfigurierbare Taste gedrückt und klickst mit der rechten Maustaste auf einen Button, ein Bedienelement oder eine UI-Fläche in Ableton Live 12.
2. Direkt neben dem Mauszeiger öffnet sich ein kleiner Farbwähler.
3. Du wählst eine Farbe.
4. Genau dieses Element wird sofort visuell eingefärbt.
5. Die Zuordnung wird gespeichert und später wiederhergestellt.

Das Projekt ist **kein klassischer Theme-Builder**. Das Schreiben von `.ask`-Theme-Dateien ist nur ein möglicher Fallback für Elemente, die sich eindeutig auf Ableton-Theme-Schlüssel abbilden lassen.

## Wichtige technische Grenzen

Es gibt keine dokumentierte Ableton-API, mit der beliebige native UI-Elemente zur Laufzeit umgefärbt werden können. Darum muss zuerst bewiesen werden, was auf einer echten Live-12-Installation möglich ist:

- Live 12 stellt viele Bedienelemente über native Accessibility-Schnittstellen bereit, aber Abdeckung und Stabilität sind noch unbekannt.
- UI Automation kann Elemente und Rechtecke identifizieren, verrät aber nicht, mit welchem internen Theme-Schlüssel sie gezeichnet werden.
- Sofortiges Einfärben einzelner Elemente wird vermutlich ein transparentes Overlay benötigen. Das kann Flächen visuell übermalen, ändert aber nicht Abletons internen Zeichencode.
- Auf vielen Windows-Tastaturen erreicht `Fn` das Betriebssystem gar nicht. `Fn + Rechtsklick` ist deshalb hardwareabhängig und kann nicht der einzige Shortcut sein.

DLL-Injection, Memory-Patching oder Veränderungen an der Ableton-Programmdatei sind nicht Teil des Standarddesigns.

## Aktueller Projektstatus

- Machbarkeitsgrundlage vorhanden
- UI-Automation-Probe vorhanden
- Architekturvorschlag vorhanden
- Roadmap vorhanden
- Noch keine installierbare Endanwendung
- Noch kein Farbwähler
- Noch kein Overlay-Renderer
- Noch kein `.ask`-Export

## Dokumentation

- [Nächste Schritte für die nächste Session](NEXT_STEPS.md)
- [Recherche und technische Grenzen](docs/research.md)
- [Geplante Architektur](docs/architecture.md)
- [Roadmap](docs/roadmap.md)
- [UI-Automation-Untersuchung](docs/uia-probe.md)

## Plattform

Die erste Zielplattform ist Windows 10/11 mit Ableton Live 12. macOS kann erst nach einem erfolgreichen Windows-Prototyp wieder betrachtet werden.
