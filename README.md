# Ableton Painter

## Installation und Nutzung

> **Stand:** Es gibt jetzt einen portablen Test-Prototyp für Windows. Er ist noch kein fertiges Produkt, aber der Kernablauf ist bereits implementiert: Shortcut + Rechtsklick in Ableton, Farbwähler neben der Maus, Farb-Overlay auf dem erkannten UI-Element.

### Für deinen Bruder ohne GitHub

Dein Bruder braucht **kein GitHub, kein Git, keine Entwicklungsumgebung und kein .NET-SDK**.

1. Schicke ihm diese Datei, zum Beispiel per USB, WeTransfer, Drive oder E-Mail:

   ```text
   dist\AbletonPainter-Testpaket-v0.1.zip
   ```

2. Er soll das ZIP auf dem Desktop oder in Dokumente entpacken.
3. Ableton Live 12 öffnen und ein kleines Testset laden.
4. `AbletonPainter.exe` doppelklicken.
5. In Ableton die Maus über ein Element bewegen und **Alt + Rechtsklick** drücken.
6. Im kleinen Farbmenü eine Farbe oder einen Hex-Wert wählen, Alpha einstellen und **Anwenden** klicken.
7. Mit **Alle entfernen** können alle Farbpatches sofort entfernt werden.

Falls Windows SmartScreen warnt: Die Datei ist nicht signiert. Wenn sie direkt von dir kommt, kann dein Bruder über **Weitere Informationen → Trotzdem ausführen** starten.

Die gleiche Anleitung liegt auch als `LIESMICH.txt` im ZIP.

### Feedback, das dein Bruder zurückschicken soll

Nach dem Test braucht ihr:

1. Screenshots von guten und schlechten Beispielen
2. Die Diagnose-Datei:

   ```text
   %LOCALAPPDATA%\AbletonPainter\ableton-painter-probe.jsonl
   ```

   Im Hauptfenster kann er dafür **Diagnose öffnen** klicken.
3. Ableton-Version/Edition, Windows-Version und Bildschirmskalierung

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
- Diagnose-JSONL für den Bruder-Test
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
- Auf vielen Windows-Tastaturen erreicht `Fn` das Betriebssystem gar nicht. `Fn + Rechtsklick` ist deshalb hardwareabhängig und nicht der Standard.
- Der Rechtsklick wird nur bei der gewählten Shortcut-Kombination für den Farbwähler konsumiert; normale Rechtsklicks bleiben unverändert.

DLL-Injection, Memory-Patching oder Veränderungen an der Ableton-Programmdatei sind nicht Teil des Designs.

## Paket selbst bauen

Auf Windows im Repository-Ordner:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Build-Package.ps1
```

Das Skript kompiliert `src\AbletonPainter.Prototype\Program.cs` mit dem auf Windows vorhandenen .NET-Framework-Compiler und erzeugt:

```text
build\prototype\AbletonPainter.exe
dist\AbletonPainter-Testpaket-v0.1.zip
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
