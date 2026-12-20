#!/usr/bin/env python3
"""DDJ-SX V2 patch/check tool.

Applies the known USB descriptor fixes to the extracted firmware image,
checks which fixes are present, and can rebuild the official updater JAR
with the patched image embedded.

Only stdlib. Does not flash anything.
"""
import argparse
import hashlib
import os
import struct
import sys
import zipfile

SIZE = 176128
ORIG_SHA = "ffc4b8305ac0bbd032c4dd3e474241dbd7331be9ab834c34c5c264642a18f382"

# USB configuration descriptor at file offset 0x2972c:
# 09 02 f9 00 04 01 00 80 fa
CONFIG_OFF = 0x2972C
ATTR_OFF = CONFIG_OFF + 7       # 0x29733 bmAttributes
MAXP_OFF = CONFIG_OFF + 8       # 0x29734 bMaxPower
BNUM_OFF = 0x2972B              # device descriptor bNumConfigurations (ist bereits 1)

PATCHES = {
    "usb_self_powered": {
        "desc": "USB-Config: bus-powered (0x80, 500mA) -> self-powered (0xC0, 0mA)",
        "offsets": {ATTR_OFF: (0x80, 0xC0), MAXP_OFF: (0xFA, 0x00)},
    },
    "version_2": {
        "desc": "Version 1.07 -> 2.00 (Header + USB bcdDevice)",
        "offsets": {0x24: (0x01, 0x02), 0x26: (0x07, 0x00), 0x29726: (0x07, 0x00), 0x29727: (0x01, 0x02)},
    },
    "boot_led_speed": {
        "desc": "Boot-LED-Sequencer: 80 -> 16 Ticks pro Schritt (ca. 5x schneller)",
        "offsets": {0x91EE: (0x50, 0x10)},
    },
}

UI_REPLACEMENTS = {
    b"Current Version: Ver. ": b"V2 / by AirichDE - Current: Ver. ",
    b"Update Version: Ver. ": b"V2 / by AirichDE - Update: Ver. ",
    b" firmware.": b" firmware - V2 / by AirichDE",
    b"Updater Program": b"DDJ-SX V2 Updater by AirichDE",
}


def _parse_class(b):
    pos = 8
    count = struct.unpack_from(">H", b, pos)[0]
    pos += 2
    entries = []
    i = 1
    while i < count:
        tag = b[pos]
        pos += 1
        if tag == 1:
            ln = struct.unpack_from(">H", b, pos)[0]
            pos += 2
            val = b[pos:pos + ln]
            pos += ln
            entries.append((tag, val))
        elif tag in (3, 4):
            entries.append((tag, b[pos:pos + 4]))
            pos += 4
        elif tag in (5, 6):
            entries.append((tag, b[pos:pos + 8]))
            pos += 8
            entries.append((0, b""))
            i += 1
        elif tag in (7, 8, 16, 19, 20):
            entries.append((tag, b[pos:pos + 2]))
            pos += 2
        elif tag in (9, 10, 11, 12, 17, 18):
            entries.append((tag, b[pos:pos + 4]))
            pos += 4
        elif tag == 15:
            entries.append((tag, b[pos:pos + 3]))
            pos += 3
        else:
            raise ValueError("class tag %d at 0x%x" % (tag, pos))
        i += 1
    return entries, b[pos:]


def patch_updater_class(b):
    entries, rest = _parse_class(b)
    hit = 0
    new = []
    for tag, val in entries:
        if tag == 1 and val in UI_REPLACEMENTS:
            val = UI_REPLACEMENTS[val]
            hit += 1
        new.append((tag, val))
    out = bytearray(b[:8]) + struct.pack(">H", len(new) + 1)
    for tag, val in new:
        if tag == 0:
            continue
        out.append(tag)
        if tag == 1:
            out += struct.pack(">H", len(val)) + val
        else:
            out += val
    out += rest
    return bytes(out), hit


def load_image(path):
    if path.lower().endswith(".jar"):
        with zipfile.ZipFile(path) as z:
            return z.read("updater.bin"), "jar"
    with open(path, "rb") as f:
        return f.read(), "bin"


def config_descriptor_offsets(data):
    out = []
    for i in range(len(data) - 9):
        if data[i] == 9 and data[i + 1] == 2:
            total = data[i + 2] | (data[i + 3] << 8)
            nif = data[i + 4]
            attrs = data[i + 7]
            if 9 <= total <= 0x400 and 1 <= nif <= 8 and attrs in (0x80, 0xA0, 0xC0, 0xE0):
                out.append(i)
    return out


def patch_status(data, name):
    p = PATCHES[name]
    ok = True
    for off, (_orig, new) in p["offsets"].items():
        if data[off] != new:
            ok = False
    return ok


def check(data, verify_size=True):
    print("== DDJ-SX Firmware-Check ==")
    ok_all = True
    if verify_size and len(data) != SIZE:
        print("[FEHLER] Groesse %d, erwartet %d" % (len(data), SIZE))
        ok_all = False
    else:
        print("[OK] Groesse %d" % len(data))
    h = hashlib.sha256(data).hexdigest()
    print("SHA-256: %s" % h)
    if h == ORIG_SHA:
        print("[INFO] Original-Image v1.07 (unveraendert)")
    if data[:8] == b"\x06DDJ-SX\x00":
        print("[OK] Header 06DDJ-SX")
    else:
        print("[WARNUNG] Header nicht 06DDJ-SX")
        ok_all = False
    if data[0x20:0x24] == bytes.fromhex("08e40171"):
        print("[OK] USB-ID 08E4:0171")
    else:
        print("[WARNUNG] USB-ID nicht 08E4:0171")
    print("Version (Header 0x24-0x26): %02x %02x %02x" % (data[0x24], data[0x25], data[0x26]))

    for name, p in PATCHES.items():
        st = patch_status(data, name)
        tag = "OK" if st else ("FEHLT (optional)" if p.get("optional") else "FEHLT")
        print("[%s] %s" % (tag, p["desc"]))
        if name == "usb_self_powered":
            print("       Descriptor: %s" % data[CONFIG_OFF:CONFIG_OFF + 9].hex(" "))
        if not st and not p.get("optional"):
            ok_all = False

    cfgs = config_descriptor_offsets(data)
    bnum = data[BNUM_OFF]
    print("[INFO] bNumConfigurations=%d, gefundene Config-Deskriptoren=%d" % (bnum, len(cfgs)))
    if bnum != len(cfgs):
        print("[WARNUNG] bNumConfigurations passt nicht zur Anzahl der Config-Deskriptoren")
    return ok_all


def apply_patch(data, name):
    p = PATCHES[name]
    for off, (old, new) in p["offsets"].items():
        # accept either original or already patched value
        if data[off] not in (old, new):
            raise SystemExit("Unerwarteter Wert bei 0x%x: 0x%02x (erwartet 0x%02x oder 0x%02x)" % (off, data[off], old, new))
        data[off] = new


def cmd_patch(args):
    raw, _ = load_image(args.original)
    data = bytearray(raw)
    if len(data) != SIZE:
        raise SystemExit("Falsche Groesse: %d" % len(data))
    h0 = hashlib.sha256(data).hexdigest()
    if h0 != ORIG_SHA:
        print("[WARNUNG] Original-Hash weicht ab: %s" % h0)
    before = bytes(data)
    apply_patch(data, "usb_self_powered")
    apply_patch(data, "boot_led_speed")
    if not args.no_version_bump:
        apply_patch(data, "version_2")
    diffs = [(i, before[i], data[i]) for i in range(len(data)) if before[i] != data[i]]
    os.makedirs(os.path.dirname(os.path.abspath(args.output)), exist_ok=True)
    with open(args.output, "wb") as f:
        f.write(data)
    print("Geschrieben: %s" % args.output)
    print("Geaenderte Bytes: %d" % len(diffs))
    for i, a, b in diffs:
        print("  0x%x: %02x -> %02x" % (i, a, b))
    print("SHA-256: %s" % hashlib.sha256(data).hexdigest())
    check(data)


def cmd_jar(args):
    with open(args.patched_bin, "rb") as f:
        newdata = f.read()
    if len(newdata) != SIZE:
        raise SystemExit("Falsche Image-Groesse: %d" % len(newdata))
    with zipfile.ZipFile(args.original_jar, "r") as zin, zipfile.ZipFile(args.output_jar, "w", zipfile.ZIP_DEFLATED) as zout:
        for item in zin.infolist():
            if item.filename == "updater.bin":
                zi = zipfile.ZipInfo("updater.bin", date_time=item.date_time)
                zi.compress_type = zipfile.ZIP_DEFLATED
                zout.writestr(zi, newdata)
            elif item.filename == "usbddjupdaterapp/UsbDdjUpdaterApp.class":
                patched, hits = patch_updater_class(zin.read(item.filename))
                print("Updater-UI-Strings gepatcht: %d" % hits)
                zi = zipfile.ZipInfo(item.filename, date_time=item.date_time)
                zi.compress_type = zipfile.ZIP_DEFLATED
                zout.writestr(zi, patched)
            else:
                zout.writestr(item, zin.read(item.filename))
    with zipfile.ZipFile(args.output_jar) as z:
        embedded = z.read("updater.bin")
        print("JAR geschrieben: %s" % args.output_jar)
        print("Eingebettetes updater.bin: %d Bytes, SHA-256 %s" % (len(embedded), hashlib.sha256(embedded).hexdigest()))


def cmd_check(args):
    data, kind = load_image(args.image)
    print("Quelle: %s (%s)" % (args.image, kind))
    ok = check(data)
    sys.exit(0 if ok else 1)


def cmd_all(args):
    os.makedirs(args.outdir, exist_ok=True)
    bin_path = os.path.join(args.outdir, "DDJ-SX_V2.bin")
    jar_path = os.path.join(args.outdir, "DDJ-SX_Updater_V2.jar")
    raw, _ = load_image(args.original_bin)
    data = bytearray(raw)
    if len(data) != SIZE:
        raise SystemExit("Falsche Groesse: %d" % len(data))
    apply_patch(data, "usb_self_powered")
    apply_patch(data, "boot_led_speed")
    if not args.no_version_bump:
        apply_patch(data, "version_2")
    with open(bin_path, "wb") as f:
        f.write(data)
    print("Firmware: %s (SHA-256 %s)" % (bin_path, hashlib.sha256(data).hexdigest()))
    with zipfile.ZipFile(args.original_jar, "r") as zin, zipfile.ZipFile(jar_path, "w", zipfile.ZIP_DEFLATED) as zout:
        for item in zin.infolist():
            if item.filename == "updater.bin":
                zi = zipfile.ZipInfo("updater.bin", date_time=item.date_time)
                zi.compress_type = zipfile.ZIP_DEFLATED
                zout.writestr(zi, data)
            elif item.filename == "usbddjupdaterapp/UsbDdjUpdaterApp.class":
                patched, hits = patch_updater_class(zin.read(item.filename))
                print("Updater-UI-Strings gepatcht: %d" % hits)
                zi = zipfile.ZipInfo(item.filename, date_time=item.date_time)
                zi.compress_type = zipfile.ZIP_DEFLATED
                zout.writestr(zi, patched)
            else:
                zout.writestr(item, zin.read(item.filename))
    print("Updater-JAR: %s" % jar_path)
    check(data)


def cmd_list(args):
    for name, p in PATCHES.items():
        print("%s%s: %s" % (name, " (optional)" if p.get("optional") else "", p["desc"]))
        for off, (old, new) in p["offsets"].items():
            print("  0x%x: %02x -> %02x" % (off, old, new))


def main():
    ap = argparse.ArgumentParser(description="DDJ-SX V2 Firmware-Patch-/Check-Tool")
    sub = ap.add_subparsers(dest="cmd", required=True)

    p = sub.add_parser("check", help="Image oder JAR pruefen")
    p.add_argument("image")
    p.set_defaults(func=cmd_check)

    p = sub.add_parser("patch", help="Original-Image patchen")
    p.add_argument("original")
    p.add_argument("output")
    p.add_argument("--no-version-bump", action="store_true")
    p.set_defaults(func=cmd_patch)

    p = sub.add_parser("jar", help="Updater-JAR mit gepatchtem Image bauen")
    p.add_argument("original_jar")
    p.add_argument("patched_bin")
    p.add_argument("output_jar")
    p.set_defaults(func=cmd_jar)

    p = sub.add_parser("all", help="V2-Image und Updater-JAR in einem Schritt bauen")
    p.add_argument("original_bin")
    p.add_argument("original_jar")
    p.add_argument("outdir")
    p.add_argument("--no-version-bump", action="store_true")
    p.set_defaults(func=cmd_all)

    p = sub.add_parser("list", help="Patches anzeigen")
    p.set_defaults(func=cmd_list)

    args = ap.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
