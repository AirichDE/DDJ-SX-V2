# Recovery nach fehlgeschlagenem Update

## Symptom

- Updater bricht bei 22 %, 37 % o. ä. ab: „An error has occurred. It was not
  possible to update the program.“
- Die **FX1-Assign-/Deck-1-LED blinkt im 1-Sekunden-Takt**.

Laut Pioneer-Service-Manual: **FLASH-ROM des MAIN_UCOM wurde nicht korrekt
geschrieben**. Der Bootloader ist meist noch aktiv und erwartet einen neuen
Update-Lauf. Häufigste Ursache: Stromausfall/Akku während des Flash.

## Ablauf

1. Laptop **ans Netzteil**, DDJ-SX-Netzteil anschließen; alle Programme
   schließen; Sleep aus.
2. USB **direkt** am PC (kein Hub), am besten anderes kurzes USB-2.0-Kabel
   und anderen USB-Port testen.
3. DDJ-SX aus; am linken Deck **SHIFT + SYNC** halten, einschalten, bis die
   Levelmeter-LEDs blinken, dann loslassen.
4. Zuerst die **Original-JAR 1.07** flashen (`DDJ-SX_UpdaterApp_v1.07_2.jar`),
   um einen sauberen Stand herzustellen.
5. Wenn 1.07 durchläuft: Gerät neu starten, Windows sollte `REV_0107` melden.
6. Danach V2 erneut versuchen.
7. Wenn die Original-JAR mit anderem Kabel/Port weiter abbricht: Service-Manual
   sagt dann USB-Kabel tauschen; wenn weiterhin, DSP-Platine prüfen/lassen.

## Wichtig

- Während des Updates nicht ausschalten, USB nicht ziehen, Laptop nicht in
  Sleep gehen lassen.
- Der V2-Updater sperrt den Start auf Akku; das ist Absicht.
- Ein durch Stromausfall halb beschriebener Flash ist kein Brick: Der
  1.07-Restore mit Original-JAR hat das im Test behoben.
