# DDJ-SX V2 – USB-Power-Fix, 5× Boot-LED-Speedfix & robustes Update-Tool

**Pioneer DDJ-SX (2012/2013) wieder fit für heute:** Dieses Toolkit patcht die
letzte offizielle Firmware 1.07 (Mai 2013) zu **V2.00** – mit USB-Power-Fix,
deutlich schnellerer Boot-LED-Animation, V2-Branding im Updater und einem
robusten Windows-Updater, der typische Fehlerquellen vor dem Flash abfängt.

> **Keine Firmware im Repo:** `*.bin`, `*.jar`, `*.exe`, `original/`, `dist/`
> sind per `.gitignore` ausgeschlossen. Die Tools bauen die V2-Dateien lokal
> aus deiner eigenen Kopie von `updater.bin` und `DDJ-SX_UpdaterApp_v1.07_2.jar`.

## Fertige Dateien (Release)

Wer nicht selbst bauen will: Im **[Release v2.00](https://github.com/AirichDE/DDJ-SX-V2/releases/tag/v2.00)**
liegen `DDJSX-V2-Updater.exe`, `DDJ-SX_Updater_V2.jar` und `SHA256SUMS.txt`
fertig zum Download. Die Binaries enthalten die modifizierte Firmware und
sind deshalb nicht im Git-Tree, sondern nur als Release-Assets.

## Highlights

- **USB-Power-Fix (iPad/iPhone):** Der USB-Config-Descriptor wird von
  *bus-powered (500 mA)* auf *self-powered (0 mA)* umgestellt
  (`bmAttributes 0x80→0xC0`, `bMaxPower 0xFA→0x00`). Damit verschwindet die
  typische Meldung **„draws too much power“** am iPad.
- **Speed-Fix Boot-LEDs:** Der 101-State-Boot-Sequencer läuft mit
  **16 statt 80 Ticks pro Schritt** – die Boot-LED-Animation ist dadurch
  **ca. 5× schneller** (auf echter Hardware getestet).
- **V2.00 + Branding:** Header-Version und USB-`bcdDevice` stehen auf
  **2.00**; der Updater zeigt **„V2 / by AirichDE“** und
  „Update Version: Ver. 2.00“.
- **Robuster Updater (Single-EXE):**
  - **Akku-Sperre:** Update startet nur mit Netzteil – verhindert genau den
    Stromausfall mitten im Flash, der das Gerät in den Fehlerzustand bringen kann.
  - **Integritätscheck:** eingebettete Firmware wird vor dem Start geprüft
    (Größe, USB-Descriptor, Version 2.00).
  - **USB-Sparmodus-Fix:** schaltet die Einstellungen für `VID_08E4&PID_0171`
    automatisch ab (kein „Gerät verschwindet“ mehr).
  - **USB neu starten:** Re-Enumeration per Knopfdruck.
  - **Aufgeräumte GUI:** Geräte-Check, Fix-Liste, Java/Image-Status, Icon,
    schnellerer Start (eine Geräteabfrage pro Refresh statt mehrerer).
- **Recovery-Anleitung:** Wenn ein Flash schiefgeht (FX1-/Deck-1-LED blinkt),
  hilft der dokumentierte 1.07-Restore mit der Original-JAR.

## Auf echter Hardware getestet

- Flash mit Voll-V2 erfolgreich; Windows meldet
  `USB\VID_08E4&PID_0171&REV_0200` → **Firmware 2.00**.
- Gerät bootet normal, USB-Composite + „PIONEER DDJ-SX“ (Audio/MIDI) vorhanden.
- Boot-LED-Animation mit Timer-Patch nachweislich schneller.
- Diagnose-Test (nur USB-Descriptor, Version 1.07) und Recovery mit
  Original-1.07-JAR liefen ebenfalls durch.

## Was ist drin

| Datei | Zweck |
|---|---|
| `tools/ddjsx_v2.py` | Firmware patchen, prüfen, Updater-JAR mit gepatchtem Image bauen |
| `tools/DDJSX-V2-Updater.cs` | **Single-EXE-GUI**: Checkliste, Akku-Sperre, USB-Sparmodus automatisch aus, Fix-Liste, startet den eingebetteten Java-Updater |
| `tools/DDJSX-V2-Control.cs` | Windows-GUI: Checkliste (Gerät, USB-Sparmodus, JAR, Java), USB-Fix, Update starten (JAR extern) |
| `tools/DDJSX-USB-Power.cs` | Konsolen-Tool: USB-Sparmodus speziell für `VID_08E4&PID_0171` aus/ein |
| `tools/app.ico`, `tools/app.manifest` | Icon und Manifest für die EXE |
| `tools/build.cmd` | Kompiliert die C#-Tools mit `csc.exe` |
| `docs/PATCHES.md` | Alle Patches, Offsets und Teststatus |
| `docs/RESEARCH.md` | Gefundene Fehlerberichte/Quellen |
| `docs/RECOVERY.md` | Recovery-Anleitung bei fehlgeschlagenem Flash |

## 1. V2-Image und Updater-JAR bauen

Voraussetzungen: Python 3, eine eigene Kopie von `updater.bin` und
`DDJ-SX_UpdaterApp_v1.07_2.jar` (z. B. aus dem offiziellen Paket).

```bat
python tools\ddjsx_v2.py all original\updater.bin original\DDJ-SX_UpdaterApp_v1.07_2.jar dist
```

Ergebnis in `dist\`:

- `DDJ-SX_V2.bin` – gepatchtes Image (V2.00, USB-Power-Fix, Boot-LED-Speedfix)
- `DDJ-SX_Updater_V2.jar` – offizieller Updater mit eingebettetem V2-Image
  und „V2 / by AirichDE“-UI

Prüfen:

```bat
python tools\ddjsx_v2.py check dist\DDJ-SX_V2.bin
python tools\ddjsx_v2.py check dist\DDJ-SX_Updater_V2.jar
```

Einzelne Schritte: `patch`, `jar`, `list`. `check` gibt `[OK]`, `[FEHLT]`
und `[WARNUNG]` aus und endet mit Exit-Code 1, wenn ein Pflicht-Patch fehlt.

## 2. Windows-Tools bauen

```bat
tools\build.cmd
```

Erzeugt `dist\DDJSX-V2-Control.exe`, `dist\DDJSX-USB-Power.exe` und – wenn
`dist\DDJ-SX_Updater_V2.jar` vorhanden ist – `dist\DDJSX-V2-Updater.exe`
(.NET Framework 4.x, `csc.exe` ist auf Windows 10/11 vorhanden).

## 2b. Single-EXE `DDJSX-V2-Updater.exe`

Diese EXE enthält die komplette Updater-JAR als Ressource, läuft mit
Adminrechten (UAC) und:

- zeigt Gerät (nur aktive), USB-Sparmodus, Java und das eingebettete Image an,
- **sperrt das Update auf Akku** und verlangt Netzteil,
- prüft die eingebettete Firmware vor dem Start,
- schaltet den USB-Sparmodus für das DDJ-SX automatisch aus,
- startet das USB-Gerät per „USB neu starten“ neu,
- startet den eingebetteten Java-Updater nach Bestätigung.

Java (JRE) muss auf dem PC installiert sein; die EXE sucht `JAVA_HOME`/`PATH`.
**Die EXE enthält Pioneer-Firmware und ist nicht für die öffentliche Weitergabe
bestimmt** – lade sie nur selbst aus deinen Originaldateien.

## 3. Update-Ablauf

1. Laptop ans **Netzteil**; DDJ-SX-Netzteil anschließen; USB direkt (kein Hub).
2. DDJ-SX in den Update-Modus bringen:
   - ausschalten,
   - am linken Deck **SHIFT + SYNC** halten,
   - einschalten, bis die Levelmeter-LEDs blinken, dann loslassen.
3. `DDJSX-V2-Updater.exe` starten (UAC bestätigen) und **Update starten**.
4. Im Java-Updater-Fenster **Start** klicken.
5. Während des Updates: **nicht ausschalten, USB nicht ziehen, Laptop nicht
   in Sleep gehen lassen.**
6. Nach Abschluss Gerät neu starten; Windows sollte `REV_0200` melden.

## 4. Recovery bei fehlgeschlagenem Flash

Wenn die FX1-/Deck-1-LED im 1-Sekunden-Takt blinkt, war der Flash nicht
vollständig. Laut Service-Manual: Update erneut durchführen, anderes
USB-Kabel/Port testen. Bewährter Weg:

1. Netzteil, anderes kurzes USB-2.0-Kabel, anderer Port.
2. Update-Modus erneut starten (`SHIFT`+`SYNC` links).
3. **Original-JAR 1.07** flashen (`DDJ-SX_UpdaterApp_v1.07_2.jar`), um einen
   sauberen Stand herzustellen.
4. Danach V2 erneut versuchen.

Details: `docs/RECOVERY.md`.

## 5. USB-Sparmodus-Tool allein

```bat
DDJSX-USB-Power.exe --status
DDJSX-USB-Power.exe --disable
DDJSX-USB-Power.exe --enable
DDJSX-USB-Power.exe --disable --global
```

`--disable` setzt für alle Instanzen von `VID_08E4&PID_0171` in
`HKLM\SYSTEM\CurrentControlSet\Enum\USB\...\Device Parameters`:

- `SelectiveSuspendEnabled=0`
- `EnhancedPowerManagementEnabled=0`
- `AllowIdleIrpInD3=0`

`--global` schaltet zusätzlich per `powercfg` die systemweite
USB-Selektiv-Suspendierung (AC/DC) ab. Für Änderungen sind Adminrechte nötig.

## 6. Stand / offene Punkte

- **Implementiert und getestet:** USB-Power-Fix, Version 2.00, V2-Branding,
  Boot-LED-Speedfix (ca. 5×), robustes Update-Tool mit Akku-Sperre,
  USB-Sparmodus-Fix, USB-Re-Enumeration, Recovery-Anleitung.
- **Noch offen:** Firmware-Watchdog, Demo-/Sleep-Pfad, Jog-/Touch-Kalibrierung,
  Pad-Debounce/Velocity, komplett freies Boot-LED-Muster (LED-Index-Map).
  Dafür müssen die jeweiligen Routinen noch sauber reverse-engineered und
  am Gerät getestet werden.

> **Warnung:** Firmware-Patchen und -Flashen kann das Gerät bricklen. Auf
> eigenes Risiko testen. Vorher Original-Image sichern; nichts während des
> Updates ausschalten oder USB ziehen.

Details: `docs/PATCHES.md`.
