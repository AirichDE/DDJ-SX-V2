# V2-Patches

## Implementiert

### P1: USB-Descriptor – self-powered statt bus-powered

Basis: `updater.bin` v1.07, 176128 Bytes.

USB-Configuration-Descriptor bei `0x2972c`:

```
vorher:  09 02 f9 00 04 01 00 80 fa
nachher: 09 02 f9 00 04 01 00 c0 00
```

| Offset | vorher | nachher | Feld |
|---|---|---|---|
| `0x29733` | `0x80` | `0xC0` | `bmAttributes`: Bit 6 self-powered |
| `0x29734` | `0xFA` (500 mA) | `0x00` | `bMaxPower` |

Begründung: Das DDJ-SX wird über das mitgelieferte Netzteil versorgt und ist
nicht bus-powered. Der Descriptor sagte aber bus-powered/500 mA. Das passt zu
iPad-Meldungen „draws too much power“ und kann die USB-Erkennung/Stabilität
beeinflussen.

Status: auf Hardware getestet (2026-12-20). Voll-V2-Image mit Version 2.00
wurde erfolgreich geflasht; Windows meldet `REV_0200`, Geraet laeuft als
USB-Composite + „PIONEER DDJ-SX“. Fruehere Abbrueche lagen an einem durch
Stromausfall halb beschriebenen Flash, nicht an den V2-Aenderungen.

### P2: Version 2.00 + Updater-Anzeige „V2 / by AirichDE“

- Header `0x24–0x26`: `01 00 07` → `02 00 00`
- USB-`bcdDevice` `0x29726–0x29727`: `07 01` → `00 02` (0x0200)
- Java-Updater-Klasse `UsbDdjUpdaterApp.class` per Constant-Pool-Patch:
  - Fenstertitel: `DDJ-SX V2 Updater by AirichDE`
  - `Current Version`-Zeile: `V2 / by AirichDE - Current: Ver. ...`
  - `Update Version`-Zeile: `V2 / by AirichDE - Update: Ver. 2.00`
  - Untertitel: `... firmware - V2 / by AirichDE`

Damit zeigt der Updater als Update-Version **2.00** und sichtbar
**V2 / by AirichDE**. Die aktuelle Version kann im Update-Modus weiter
0.00 sein (Bootloader); nach normalem Start sollte die Version-Display-
Utility 2.00 zeigen.

### P3: Boot-LED-Sequencer beschleunigt (Speed-Fix)

- Offset `0x91EE` (Byte in `LDW X,#0x50`): `0x50` → `0x10`
- Der Boot-/LED-Sequencer (`INC 0x6E7` bei `0x91D5`, Reset bei `0x65`,
  Timer `0x5CC = 0x50` pro Schritt) läuft dadurch mit **16 statt 80 Ticks**
  pro Schritt – die Boot-LED-Animation ist ca. **5× schneller**.
- Auf Hardware getestet: Flash erfolgreich, Boot-LEDs sichtbar schneller,
  Gerät bootet normal mit `REV_0200`.

## Nicht implementiert / offen

- **Watchdog/USB-Re-Enumeration** gegen Control-Freeze (Audio läuft weiter,
  Regler/Pads/Jog tot). Braucht Analyse von USB-ISR, Watchdog und Reset-Pfad.
- **Demo-/Sleep-Mode**: Wake/Freeze-Problem; Workaround ist Demo-Mode im
  Utility-Menü aus. Firmware-seitig sauberes Aufwachen/Re-Enumeration.
- **Jog/Touch-Kalibrierung**: Auto-Zero/Hysterese/Driftkompensation; LED- und
  ADC-Pfad muss zuerst kartiert werden.
- **Pad-Debounce/Velocity**: nur nach Hardware-Ausschluss (Pioneer nennt in
  einigen Fällen einen Hardwarefehler).
- **Boot-LED-Muster:** Speed-Fix ist implementiert/getestet (P3). Ein komplett
  frei definierbares Muster braucht noch die LED-Index-Map; der Sequencer hat
  101 Zustaende (`0x6E7`) und ruft `0xF573` (linear `0x1F573`) mit
  Gruppe/Index auf.

## Versionsanzeige – erledigt (V2.00)

Der Updater zeigt jetzt Update-Version **2.00** und **V2 / by AirichDE**.
Die aktuelle Version im Update-Modus kann 0.00 bleiben (Bootloader); nach
normalem Start sollte die Version-Display-Utility 2.00 zeigen.

## Wichtige Korrektur

`bNumConfigurations` im Device-Descriptor (`0x2972b`) ist **1**, nicht 2.
Die „2“ an der Stelle davor ist `iSerialNumber`. Es gibt genau einen
Configuration-Descriptor; das passt zusammen.
