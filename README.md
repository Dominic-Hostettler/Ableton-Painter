# Ableton Painter

## Download, Nutzung und Feedback

> **Ganz kurz:** Du musst nichts installieren und brauchst kein GitHub-Konto. Lade das ZIP herunter, entpacke es, starte Ableton Live 12 und dann `AbletonPainter.exe`.

### 1. Testpaket herunterladen

Direkter Download:

**[AbletonPainter-Testpaket-v0.2.zip herunterladen](https://github.com/Dominic-Hostettler/Ableton-Painter/releases/download/v0.2/AbletonPainter-Testpaket-v0.2.zip)**

Falls der Link nicht funktioniert:

1. Öffne die GitHub-Seite von Ableton Painter.
2. Klicke rechts auf **Releases**.
3. Öffne das neueste Release.
4. Klicke unter **Assets** auf `AbletonPainter-Testpaket-v0.2.zip`.

### 2. Entpacken und starten

1. Das ZIP auf dem Desktop oder in Dokumente entpacken.
2. Ableton Live 12 öffnen und ein kleines Testset laden.
3. `AbletonPainter.exe` doppelklicken.

Es gibt keine Installation und Ableton wird nicht verändert.

Falls Windows SmartScreen warnt: Die Datei ist nicht signiert. Wenn das Paket aus diesem Repository stammt, kannst du über **Weitere Informationen → Trotzdem ausführen** starten. Lade die Datei nicht von fremden Mirror-Seiten.

### 3. Farben testen

1. In Ableton Live 12 die Maus über einen Button, Regler, eine Spur oder eine Fläche bewegen.
2. **Alt + Rechtsklick** drücken.
3. Neben der Maus öffnet sich ein kleiner Farbwähler.
4. Farbe oder Hex-Wert wählen, Alpha einstellen, dann **Anwenden** klicken.
5. Das Element wird als transparente Farbfläche übermalt.
6. Mit **Alle entfernen** werden alle Farbpatches sofort entfernt.

Falls `Alt + Rechtsklick` stört, im Hauptfenster eine andere Kombination wählen:

- `Ctrl + Shift + Rechtsklick`
- `Ctrl + Alt + Rechtsklick`

`Fn + Rechtsklick` ist bewusst nicht der Standard, weil die Fn-Taste auf vielen Windows-Tastaturen gar nicht an Programme gemeldet wird.

### 4. Feedback und Fehler melden

Am besten erstellst du ein öffentliches GitHub-Issue:

**[Feedback oder Fehler melden](https://github.com/Dominic-Hostettler/Ableton-Painter/issues/new)**

Wenn du kein GitHub-Konto hast, sende die gleichen Informationen an die Person, die dir das Testpaket gegeben hat.

Bitte beilegen oder beschreiben:

1. Ein paar Screenshots von guten und schlechten Beispielen
2. Die Diagnose-Datei:

   ```text
   %LOCALAPPDATA%\AbletonPainter\ableton-painter-probe.jsonl
   ```

   Am einfachsten: im Ableton-Painter-Hauptfenster auf **Diagnose öffnen** klicken. Windows öffnet dann den Ordner mit der Datei.
3. Kurz dazuschreiben:
   - Ableton-Version und Edition
   - Windows-Version
   - Bildschirmskalierung, zum Beispiel 100 %, 125 % oder 150 %
   - was funktioniert hat
   - was nicht funktioniert hat

Wenn das Programm abstürzt oder eine Fehlermeldung zeigt:

1. Screenshot oder genauen Fehlertext notieren
2. Diagnose-Datei trotzdem mitschicken oder ins Issue hochladen
3. Wenn keine Diagnose-Datei existiert, einfach genau das melden

Fehler aus dem Programm werden ebenfalls in dieselbe Diagnose-Datei geschrieben, wenn das noch möglich ist. GitHub-Issues sind öffentlich; bitte keine privaten oder vertraulichen Informationen hochladen.

### 5. Bitte diese Bereiche testen

- Transportbuttons und Transportanzeige
- Spurheader
- Clip Slots und Clips
- Mixer: Lautstärke, Pan, Sends, Meter
- Browser-Einträge
- Device-Knöpfe und -Buttons
- Hintergrundflächen und Panels

Besonders wichtig ist:

1. Wird das richtige Element erkannt?
2. Passt das Rechteck ungefähr zur sichtbaren Fläche?
3. Bleibt die Farbe beim Scrollen, Zoomen oder Fensterbewegen richtig?
4. Stört die Farbe, weil sie Text oder Icons überdeckt?
5. Funktioniert Ableton danach normal weiter?

## Was der Prototyp bereits kann

- globaler Windows-Maus-Hook
- wählbarer Shortcut:
  - `Alt + Rechtsklick`
  - `Ctrl + Shift + Rechtsklick`
  - `Ctrl + Alt + Rechtsklick`
- Erkennen von UI-Automation-Elementen unter dem Mauszeiger
- kompakter Farbwähler neben der Maus
- Hex-Farbwerte und Alpha
- click-through-Overlay-Patches über erkannten Elementen
- Tracking der Elementpositionen zur Laufzeit
- Diagnose- und Fehler-JSONL für reale Ableton-Tests
- portables ZIP ohne Installation

## Was bewusst noch fehlt

- keine persistente Wiederherstellung nach Neustart
- keine echte Änderung von Abletons internem Zeichencode
- kein `.ask`-Export
- keine stabile Elementidentität über Live-Updates oder Sitzungen hinweg
- keine macOS-Version
- keine Signatur/kein Installer

## Wichtige technische Grenzen

Es gibt keine dokumentierte Ableton-API, mit der beliebige native UI-Elemente zur Laufzeit umgefärbt werden können. Der Prototyp nutzt deshalb einen pragmatischen Overlay-Ansatz:

- UI Automation kann Elemente und Rechtecke identifizieren, verrät aber nicht den internen Theme-Schlüssel.
- Das Overlay kann Flächen visuell tönen, ändert aber nicht Abletons eigentliche Darstellung.
- Große Hintergrundflächen können zu viel überdecken, wenn sie als ganzes Fenster oder Panel erkannt werden.
- Der Rechtsklick wird nur bei der gewählten Shortcut-Kombination für den Farbwähler konsumiert; normale Rechtsklicks bleiben unverändert.

DLL-Injection, Memory-Patching oder Veränderungen an der Ableton-Programmdatei sind nicht Teil des Designs.

## Paket selbst bauen

Nur für Entwicklung nötig; Tester müssen nichts selbst bauen. Auf Windows im Repository-Ordner:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Build-Package.ps1
```

Das Skript kompiliert `src\AbletonPainter.Prototype\Program.cs` mit dem auf Windows vorhandenen .NET-Framework-Compiler und erzeugt:

```text
build\prototype\AbletonPainter.exe
dist\AbletonPainter-Testpaket-v0.2.zip
```

## Zusätzliche UI-Automation-Probe

Der Prototyp schreibt beim Klick bereits Diagnosedaten. Für eine unabhängige, kontinuierliche Probe gibt es zusätzlich:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1
```

Einzelnes JSON-Sample:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Probe-AbletonUi.ps1 -Once
```

Details stehen in [docs/uia-probe.md](docs/uia-probe.md).

## Ziel des Projekts

Ableton Painter soll später so funktionieren:

1. Du hältst eine konfigurierbare Taste gedrückt und klickst mit der rechten Maustaste auf einen Button, ein Bedienelement oder eine UI-Fläche in Ableton Live 12.
2. Direkt neben dem Mauszeiger öffnet sich ein kleiner Farbwähler.
3. Du wählst eine Farbe.
4. Genau dieses Element wird sofort visuell eingefärbt.
5. Die Zuordnung wird gespeichert und später wiederhergestellt.

Das Projekt ist **kein klassischer Theme-Builder**. Das Schreiben von `.ask`-Theme-Dateien ist nur ein möglicher Fallback für Elemente, die sich eindeutig auf Ableton-Theme-Schlüssel abbilden lassen.

## Dokumentation

- [Nächste Schritte](NEXT_STEPS.md)
- [Recherche und technische Grenzen](docs/research.md)
- [Geplante Architektur](docs/architecture.md)
- [Roadmap](docs/roadmap.md)
- [UI-Automation-Untersuchung](docs/uia-probe.md)

## Plattform

Die erste Zielplattform ist Windows 10/11 mit Ableton Live 12. macOS kann erst nach einem erfolgreichen Windows-Prototyp wieder betrachtet werden.
