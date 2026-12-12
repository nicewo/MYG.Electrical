#!/usr/bin/env python3
"""MYG Electrical sürücü (asenkron motor inverteri) kütüphanesi üreticisi, EPLAN düzeni.

Çıktı:
  src/MYG.Electrical.Symbols/Library/12-surucu-eplan.json
  src/MYG.Electrical.Symbols/Devices/drives.json

Düzen (firma EPLAN projelerindeki VEICHI AC10 gibi): dik kara kutu. Üst kenarda şebeke uçları (L1 L2 L3 PE), alt
kenarda motor uçları (U V W PE), sağ kenarda kumanda uçları (röle, çıkış, besleme, girişler) 5 mm aralıkla; üst ve
alt kenarın sağında haberleşme / güvenlik / analog uçları (adları dik). Sol kenarda uç yok: yan yana sürücüler
birbirine bağlanmaz. Ortada dik model yazısı. A4 sayfaya sığar.
Kumanda ucunun işlevi (ÇALIŞ, ARIZA...) yerleşimde pin işlev yazısı olarak girilir, kutunun içinde ucun solunda
yazılır. Klemens adları üretici kılavuzlarından; doğrulanamayanlar cihaz açıklamasında belirtildi.
Yayımlanan kimlikler DEĞİŞTİRİLMEZ.

Kullanım:  python3 tools/symbolgen/drives.py
"""
import json
import os

HERE = os.path.dirname(__file__)
SYM_OUT = os.path.join(HERE, "..", "..", "src", "MYG.Electrical.Symbols", "Library", "12-surucu-eplan.json")
DEV_OUT = os.path.join(HERE, "..", "..", "src", "MYG.Electrical.Symbols", "Devices", "drives.json")
VERSION = "1.0.0"

W = 70           # kutu genişliği
TOP = 10         # ilk kumanda ucu
STEP = 5         # kumanda uçları aralığı
PIN_TEXT = 1.8
C = "Motor ve Sürücü"

FN = {"l": "power", "pe": "protectiveEarth", "in": "input", "out": "output", "+": "supplyPositive",
      "-": "supplyNegative", "com": "communication", "c": "contactCommon", "no": "contactNo", "nc": "contactNc",
      "g": "general"}


def num(v):
    v = float(v)
    return int(round(v)) if abs(v - round(v)) < 1e-9 else v


def pin(pid, x, y, direction, fn, vertical_label=False):
    assert abs(x / 5 - round(x / 5)) < 1e-9 and abs(y / 5 - round(y / 5)) < 1e-9, (pid, x, y)
    p = {"id": pid, "x": num(x), "y": num(y), "direction": direction}
    if FN[fn] != "general":
        p["function"] = FN[fn]
    if direction == "right":
        p["labelX"], p["labelY"], p["labelAlign"] = num(x - 1.6), num(y), "right"
    elif direction == "left":
        p["labelX"], p["labelY"], p["labelAlign"] = num(x + 1.6), num(y), "left"
    elif vertical_label:
        # 5 mm aralıklı üst/alt uçlar: ad dik, kutunun içine doğru
        p["labelX"], p["labelY"] = num(x), num(y + 1.6 if direction == "up" else y - 1.6)
        p["labelAlign"] = "right" if direction == "up" else "left"
        p["labelRotation"] = 270
    elif direction == "up":
        p["labelX"], p["labelY"], p["labelAlign"] = num(x + 1), num(y + 2.5), "left"
    else:
        p["labelX"], p["labelY"], p["labelAlign"] = num(x + 1), num(y - 2.5), "left"
    p["labelHeight"] = PIN_TEXT
    return p


def drive(sid, name, model_text, line, motor, control, top, bottom, description, keywords):
    """line / motor: şebeke / motor uçları (üst / alt kenarın solu); control: sağ kenar, yukarıdan aşağı (röle, dijital
    G/Ç, besleme); top / bottom: üst / alt kenarın sağındaki ek uçlar, 5 mm aralık (haberleşme, güvenlik, analog).
    Sol kenarda uç yoktur: yan yana konan sürücülerin uçları birbirine kendiliğinden bağlanmasın."""
    assert len(top) <= 4 and len(bottom) <= 4, sid
    h = TOP + STEP * (len(control) - 1) + 10
    h = int(-(-h // 5) * 5)
    prims = [{"kind": "rect", "x": 0, "y": 0, "width": W, "height": h},
             {"kind": "text", "x": 30, "y": num(h / 2), "text": model_text, "height": 4.5, "rotation": 270}]
    pins = []
    for k, (pid, fn) in enumerate(line):
        pins.append(pin(pid, 10 + 10 * k, 0, "up", fn))
    for k, (pid, fn) in enumerate(motor):
        pins.append(pin(pid, 10 + 10 * k, h, "down", fn))
    for k, (pid, fn) in enumerate(top):
        pins.append(pin(pid, 50 + 5 * k, 0, "up", fn, vertical_label=True))
    for k, (pid, fn) in enumerate(bottom):
        pins.append(pin(pid, 50 + 5 * k, h, "down", fn, vertical_label=True))
    for k, item in enumerate(control):
        if item:
            pins.append(pin(item[0], W, TOP + STEP * k, "right", item[1]))
    ids = [p["id"] for p in pins]
    assert len(ids) == len(set(ids)), (sid, ids)
    for p in pins:
        prims.append({"kind": "circle", "centerX": p["x"], "centerY": p["y"], "radius": 0.7})
    return {"id": sid, "name": name, "category": None, "description": description, "keywords": keywords,
            "referencePrefix": "T", "referencePosition": "left", "primitives": prims, "pins": pins}


SYMBOLS = []
DEVICES = []


def add(did, sid, brand, model, model_text, line, motor, control, top, bottom, description, props, keywords):
    cat = f"{C}/{brand}"
    s = drive(sid, model, model_text, line, motor, control, top, bottom, description, keywords)
    s["category"] = cat
    SYMBOLS.append(s)
    d = {"id": did, "name": model, "category": cat, "manufacturer": brand.upper(), "model": model,
         "description": description, "keywords": keywords, "symbol": sid, "properties": props}
    DEVICES.append(d)


# ---------------------------------------------------------------- VEICHI
# AC10: klemens adları firma EPLAN projesindeki AC10 çiziminden (R/L, S, T/N; TC TB TA, Y, 24V, GND, 10V, AI, AO,
# A+ B-, X1–X4).
add("dev.vfd.veichi.ac10", "vfd.veichi.ac10", "VEICHI", "AC10", "VEICHI AC10",
    [("R/L", "l"), ("S", "l"), ("T/N", "l"), ("PE", "pe")],
    [("U", "l"), ("V", "l"), ("W", "l"), ("PE2", "pe")],
    [("TA", "no"), ("TB", "nc"), ("TC", "c"), ("Y", "out"), ("24V", "+"), ("GND", "-"), ("X1", "in"), ("X2", "in"),
     ("X3", "in"), ("X4", "in"), ("AO", "out")],
    [("A+", "com"), ("B-", "com")],
    [("10V", "g"), ("AI", "in")],
    "Genel amaçlı inverter. Röle TA-TC (NO) / TB-TC (NC), Y açık kollektör çıkış, X1–X4 dijital giriş, AI / AO, "
    "RS-485 A+ B-. 1 faz modelde (S2) şebeke R/L ve T/N uçlarına bağlanır.",
    {"Güç": "", "Besleme": "1x220V / 3x380V"}, ["VEICHI", "AC10", "inverter", "VFD", "sürücü"])
# AC310: VEICHI AC300 / AC70 ailesinin klemens adlandırması (+24V, PLC, COM, X1–X7, Y1, TA TB TC, +10V, GND, AI1,
# AI2, AO1, AO2, A+ B-). Giriş sayısını kendi modelinizin kılavuzundan doğrulayın.
add("dev.vfd.veichi.ac310", "vfd.veichi.ac310", "VEICHI", "AC310", "VEICHI AC310",
    [("R", "l"), ("S", "l"), ("T", "l"), ("PE", "pe")],
    [("U", "l"), ("V", "l"), ("W", "l"), ("PE2", "pe")],
    [("TA", "no"), ("TB", "nc"), ("TC", "c"), ("Y1", "out"), ("+24V", "+"), ("COM", "-"), ("PLC", "c"),
     ("X1", "in"), ("X2", "in"), ("X3", "in"), ("X4", "in"), ("X5", "in"), ("X6", "in"), ("X7", "in"), ("AO1", "out"),
     ("AO2", "out")],
    [("A+", "com"), ("B-", "com")],
    [("+10V", "g"), ("GND", "-"), ("AI1", "in"), ("AI2", "in")],
    "Genel amaçlı vektör inverter. Röle TA-TC (NO) / TB-TC (NC), Y1 çıkış, X1–X7 dijital giriş (PLC ucu sink/source "
    "seçimi), AI1 AI2 / AO1 AO2, RS-485 A+ B-. Klemens adları VEICHI AC300/AC70 düzenine göre; kılavuzdan doğrulayın.",
    {"Güç": "", "Besleme": "3x380V"}, ["VEICHI", "AC310", "inverter", "VFD", "sürücü"])

# ---------------------------------------------------------------- Delta
# ME300: R/L1 S/L2 T/L3, U/T1 V/T2 W/T3; MI1–MI5, +24V, DCM, RA RB RC, MO1, MCM, AFM, AVI, ACM, +10V, S1 S2 (STO).
add("dev.vfd.delta.me300", "vfd.delta.me300", "Delta", "ME300", "DELTA ME300",
    [("R/L1", "l"), ("S/L2", "l"), ("T/L3", "l"), ("PE", "pe")],
    [("U/T1", "l"), ("V/T2", "l"), ("W/T3", "l"), ("PE2", "pe")],
    [("RA", "no"), ("RB", "nc"), ("RC", "c"), ("MO1", "out"), ("MCM", "c"), ("+24V", "+"), ("DCM", "-"),
     ("MI1", "in"), ("MI2", "in"), ("MI3", "in"), ("MI4", "in"), ("MI5", "in"), ("AFM", "out")],
    [("S1", "g"), ("S2", "g")],
    [("+10V", "g"), ("AVI", "in"), ("ACM", "-")],
    "Kompakt vektör sürücü. Röle RA-RC (NO) / RB-RC (NC), MO1 çıkış (MCM), MI1–MI5 dijital giriş (DCM ortak, "
    "fabrika NPN), AVI analog giriş, AFM analog çıkış, S1 S2 güvenli tork kesme. RS-485 RJ45 soketten.",
    {"Güç": "", "Besleme": "1x230V / 3x460V"}, ["Delta", "ME300", "VFD", "inverter", "sürücü"])
# MS300: MI1–MI7, +24V, DCM, DFM, MO1 MO2 MCM, RA RB RC, +10V AVI ACI ACM AFM, S1 S2, SG+ SG- SGND.
add("dev.vfd.delta.ms300", "vfd.delta.ms300", "Delta", "MS300", "DELTA MS300",
    [("R/L1", "l"), ("S/L2", "l"), ("T/L3", "l"), ("PE", "pe")],
    [("U/T1", "l"), ("V/T2", "l"), ("W/T3", "l"), ("PE2", "pe")],
    [("RA", "no"), ("RB", "nc"), ("RC", "c"), ("MO1", "out"), ("MO2", "out"), ("MCM", "c"), ("DFM", "out"),
     ("+24V", "+"), ("DCM", "-"), ("MI1", "in"), ("MI2", "in"), ("MI3", "in"), ("MI4", "in"), ("MI5", "in"), ("MI6", "in"),
     ("MI7", "in"), ("AFM", "out"), ("SGND", "com")],
    [("SG+", "com"), ("SG-", "com"), ("S1", "g"), ("S2", "g")],
    [("+10V", "g"), ("AVI", "in"), ("ACI", "in"), ("ACM", "-")],
    "Kompakt vektör sürücü. Röle RA-RC (NO) / RB-RC (NC), MO1 MO2 çıkış (MCM), DFM darbe çıkışı, MI1–MI7 dijital "
    "giriş (MI7 darbe girişi, DCM ortak), AVI ACI analog giriş, AFM analog çıkış, RS-485 SG+ SG-, S1 S2 güvenli tork kesme.",
    {"Güç": "", "Besleme": "1x230V / 3x460V"}, ["Delta", "MS300", "VFD", "inverter", "sürücü"])


def main():
    with open(SYM_OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump({"formatVersion": 1, "library": "MYG IEC 60617 sürücü (EPLAN)", "version": VERSION,
                   "title": "Sürücüler (EPLAN düzeni)", "symbols": SYMBOLS}, f, ensure_ascii=False, indent=2)
        f.write("\n")
    with open(DEV_OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump({"formatVersion": 1, "library": "MYG sürücü", "version": VERSION, "devices": DEVICES}, f,
                  ensure_ascii=False, indent=2)
        f.write("\n")
    print(f"{len(SYMBOLS)} sembol, {len(DEVICES)} cihaz")


if __name__ == "__main__":
    main()
