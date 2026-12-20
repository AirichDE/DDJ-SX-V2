# Recherche: gemeldete DDJ-SX-Probleme

Stand der Online-Recherche. Viele Meldungen sind alt (2012–2014) und können
Hardware, Kabel, Software oder Firmware betreffen.

## Control-Freeze (Audio läuft weiter)

- Pioneer-Community: **[OPEN] DDJ-SX – Everything stopped working**
  https://community.pioneerdj.com/hc/en-us/community/posts/22978612105753--OPEN-DDJ-SX-Everything-stopped-working
  - Regler, Levelmeter, Pads, Jog des PC-Kanals frieren ein; Audio/Software
    laufen weiter; Master-Volume geht noch; Umschalten auf CD-Eingang geht;
    USB ab/an hilft nicht, nur Power-Cycle.
  - Ein Nutzer fand einen lockeren USB-Port/Kabel; ein anderer hatte
    10-Sekunden-Freeze mit Selbstheilung.
  - Passt zu einem Lockup des Control-/USB-MIDI-Teils. Kandidaten:
    Firmware-Watchdog/Re-Enumeration + USB-Sparmodus am PC aus.

## iPad „draws too much power“

- Algoriddim: **Upgrade From Djay Pro -> Djay (iPad). DDJ SX Not Working**
  https://community.algoriddim.com/t/upgrade-from-djay-pro-djay-ipad-ddj-sx-not-working/14824
  - 30-W-Netzteil statt 12 W löste den Fehler bei einem Nutzer.
  - Im Image: USB-Config-Descriptor bus-powered/500 mA, obwohl das Gerät ein
    eigenes Netzteil hat → P1.

## Pad-LED-Flackern in djay

- Algoriddim: **DDJ SX iPad problem**
  https://community.algoriddim.com/t/ddj-sx-ipad-problem/25729
  - Hot-Cue-/Sampler-Pads flackern alle ~20 s, nur bei laufendem Deck.
  - Tritt auch mit originalem Apple-Adapter und mit djay auf PC auf;
    djay 5.2/iPadOS 26 und App-Neuinstallation spielen eine Rolle.
  - Eher Software/OS/Adapter/Kabel als Firmware.

## Sleep-/Demo-Mode-Freeze

- Serato-Archiv: **Screen Saver Mode aka DDJ-SX Sleep Mode**
  https://serato.com/forum/discussion/1049521
  - Nach Sleep/Demo-Mode verliert der Controller die Verbindung bzw. friert
    ein; Workaround: Demo-Mode im Utility-Menü (TAP-Taste) ausschalten.

## Jog/Vinyl/Touch

- Pioneer: **[SOLVED] Pioneer ddj sx Platter Problem**
  https://forums.pioneerdj.com/hc/en-us/community/posts/203076539--SOLVED-Pioneer-ddj-sx-Platter-Problem
- Pioneer: **Concerned about buying the SX**
  https://forums.pioneerdj.com/hc/en-us/community/posts/203076019-Concerned-about-buying-the-SX
- Pioneer: **DDJ-SX Vinyl Mode**
  https://forums.pioneerdj.com/hc/en-us/community/posts/204993606-DDJ-SX-Vinyl-Mode
- DJTechTools: **Ddj-sx bug fix**
  https://forum.djtechtools.com/t/ddj-sx-bug-fix/57808
  - Statische Aufladung/Grounding, Sensitivitätsregler, linkes Jog.
  - v1.07 optimierte nur den Bereich nahe Maximum.

## Pads lösen selbst aus / falscher Cue

- Pioneer: **[SOLVED] Track Restarting**
  https://forums.pioneerdj.com/hc/en-us/community/posts/203078689--SOLVED-Track-Restarting
- Pioneer: **[SOLVED] DDJ SX Issues with Pads**
  https://forums.pioneerdj.com/hc/en-us/community/posts/203079439--SOLVED-DDJ-SX-Issues-with-Pads
  - Pioneer nennt teilweise einen Hardwarefehler; in einem Fall half
    Firmware neu aufspielen + Serato neu installieren.

## Offiziell in 1.07 gefixt

Change History:
https://downloads.support.alphatheta.com/firmwares/dj-controllers/DDJ-SX/DDJ-SX-Firmware-Change-History-Ver107-en.pdf

- 1.07: Jog-Sensitivity nahe Maximum
- 1.05: Mikrofon-Verzerrung bei hohem Pegel; Sampler-Velocity-Mode
- 1.02: Scratchen bei ausgeschaltetem Vinyl-Mode und stehender Wiedergabe;
  generische MIDI-Steuerung
- 1.01: zu enger Touch-Sensor-Einstellbereich

## Support-Artikel (vom Nutzer verlinkt)

- https://support.alphatheta.com/de/articles/20550657978777 (HTTP 403 beim
  Abruf; englische Fassung per Suche):
  https://support.alphatheta.com/en-US/articles/20550657978777
  - „DDJ-SX is not recognized even when Serato DJ is launched“:
    Treiber/ASIO, USB-Kabel direkt (kein Hub), andere USB-Ports, andere
    Programme/USB-Geräte ausschließen, macOS Audio-MIDI-Setup bereinigen.
