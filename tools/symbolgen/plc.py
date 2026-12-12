#!/usr/bin/env python3
"""MYG Electrical PLC kütüphanesi (EPLAN düzeni) üreticisi.

Çıktı:
  src/MYG.Electrical.Symbols/Library/11-plc-eplan.json  (kara kutu semboller)
  src/MYG.Electrical.Symbols/Devices/plc.json            (PLC / modül cihazları)

Düzen (firma EPLAN projelerindeki gibi): A4 yatay sayfaya tek kutu, boydan boya. Üst kenarda 8 giriş, alt kenarda
8 çıkış (25 mm aralık), solda besleme ve haberleşme uçları, sağda ortak uçlar; içinde dik model yazısı. Pin kodu
pinin yanında küçük; kanalın işlevi (PANO ACİL STOP...) cihaz yerleşiminde pin işlev yazısı olarak girilir, kutunun
içinde büyük yazılır. 8'den fazla kanallı cihaz sayfa başına bir parça olur (1. parça ana, diğerleri ek parça).

Klemens adları üretici kılavuzlarından alındı; doğrulanamayanlar cihaz açıklamasında belirtildi.
Yerleşik kimlikler proje dosyalarında saklanır: yayımlanan kimlik DEĞİŞTİRİLMEZ.

Kullanım:  python3 tools/symbolgen/plc.py
"""
import json
import os

HERE = os.path.dirname(__file__)
SYM_OUT = os.path.join(HERE, "..", "..", "src", "MYG.Electrical.Symbols", "Library", "11-plc-eplan.json")
DEV_OUT = os.path.join(HERE, "..", "..", "src", "MYG.Electrical.Symbols", "Devices", "plc.json")
VERSION = "1.0.0"

W = 265          # kutu genişliği (A4 yatay: 25 mm'den yerleştirilince 290'da biter)
H = 45           # kutu yüksekliği
CH0 = 60         # ilk kanal
PITCH = 25       # kanal aralığı
LEFT0 = 15       # sol bölge ilk pin
LEFT_PITCH = 10
RIGHT0 = 250     # sağ bölge ilk pin
PIN_TEXT = 1.8
PER_PAGE = 8

FN = {
    "in": "input", "out": "output", "+": "supplyPositive", "-": "supplyNegative", "pe": "protectiveEarth",
    "com": "communication", "c": "contactCommon", "g": "general", "l": "power", "n": "neutral",
}


def num(v):
    v = float(v)
    return int(round(v)) if abs(v - round(v)) < 1e-9 else v


def pin(pid, x, y, direction, fn, description=None):
    assert abs(x / 5 - round(x / 5)) < 1e-9 and abs(y / 5 - round(y / 5)) < 1e-9, (pid, x, y)
    p = {"id": pid, "x": num(x), "y": num(y), "direction": direction}
    if fn != "general":
        p["function"] = fn
    if description:
        p["description"] = description
    # Pin kodu kutunun içinde, pinin sağında (EPLAN gibi)
    p["labelX"] = num(x + 1)
    p["labelY"] = num(y + 2.5 if direction == "up" else y - 2.5)
    p["labelHeight"] = PIN_TEXT
    p["labelAlign"] = "left"
    return p


def box_symbol(sid, name, category, model, top_left=(), inputs=(), top_right=(), bottom_left=(), outputs=(),
               bottom_right=(), role="standalone", description="", keywords=()):
    """top_left/top_right/bottom_left/bottom_right: (id, fn) listesi; inputs/outputs: (id, adres) listesi."""
    assert len(top_left) <= 4 and len(bottom_left) <= 4, sid
    assert len(top_right) <= 2 and len(bottom_right) <= 2, sid
    assert len(inputs) <= PER_PAGE and len(outputs) <= PER_PAGE, sid
    prims = [{"kind": "rect", "x": 0, "y": 0, "width": W, "height": H},
             {"kind": "text", "x": 6, "y": num(H / 2), "text": model, "height": 4.5, "rotation": 270}]
    pins = []
    for k, (pid, fn) in enumerate(top_left):
        pins.append(pin(pid, LEFT0 + LEFT_PITCH * k, 0, "up", FN[fn]))
    for k, (pid, fn) in enumerate(bottom_left):
        pins.append(pin(pid, LEFT0 + LEFT_PITCH * k, H, "down", FN[fn]))
    for i, (pid, addr) in enumerate(inputs):
        pins.append(pin(pid, CH0 + PITCH * i, 0, "up", "input", addr))
    for i, (pid, addr) in enumerate(outputs):
        pins.append(pin(pid, CH0 + PITCH * i, H, "down", "output", addr))
    for k, (pid, fn) in enumerate(top_right):
        pins.append(pin(pid, RIGHT0 + LEFT_PITCH * k, 0, "up", FN[fn]))
    for k, (pid, fn) in enumerate(bottom_right):
        pins.append(pin(pid, RIGHT0 + LEFT_PITCH * k, H, "down", FN[fn]))
    ids = [p["id"] for p in pins]
    assert len(ids) == len(set(ids)), (sid, ids)
    for p in pins:
        prims.append({"kind": "circle", "centerX": p["x"], "centerY": p["y"], "radius": 0.7})
    d = {"id": sid, "name": name, "category": category}
    if description:
        d["description"] = description
    if keywords:
        d["keywords"] = list(keywords)
    d["referencePrefix"] = "A"
    if role != "standalone":
        d["role"] = role
    d["referencePosition"] = "left"
    d["primitives"] = prims
    d["pins"] = pins
    return d


def chunks(seq, n=PER_PAGE):
    seq = list(seq)
    return [seq[i:i + n] for i in range(0, max(len(seq), 1), n)] or [[]]


def plc(sid, name, category, model, inputs=(), outputs=(), top_left=(), bottom_left=(), right_parts=None, description="",
        keywords=()):
    """Çok parçalı PLC/modül: kanallar 8'lik sayfalara bölünür. right_parts[k] = (top_right, bottom_right) k. parça için.
    1. parçada sol uçlar (besleme, haberleşme) bulunur. Dönen: sembol listesi."""
    ins = chunks(inputs)
    outs = chunks(outputs)
    n = max(len(ins), len(outs))
    ins += [[]] * (n - len(ins))
    outs += [[]] * (n - len(outs))
    symbols = []
    for k in range(n):
        tr, br = (right_parts[k] if right_parts and k < len(right_parts) else ((), ()))
        part_sid = sid if k == 0 else f"{sid}.{k + 1}"
        span = lambda xs: f"{xs[0][0]}–{xs[-1][0]}" if xs else ""
        ranges = ", ".join(s for s in (span(ins[k]), span(outs[k])) if s)
        part_name = name if n == 1 else f"{name} ({k + 1}/{n}: {ranges})"
        role = "standalone" if n == 1 else ("main" if k == 0 else "contact")
        desc = description if k == 0 else f"{name} cihazının {k + 1}. sayfa parçası ({ranges}). Etiketi ana parçayla aynı olmalı."
        symbols.append(box_symbol(part_sid, part_name, category, model,
                                  top_left=top_left if k == 0 else (), inputs=ins[k], top_right=tr,
                                  bottom_left=bottom_left if k == 0 else (), outputs=outs[k], bottom_right=br,
                                  role=role, description=desc, keywords=keywords if k == 0 else ()))
    return symbols


def io(names, addresses=None):
    """Kanal listesi: (pin kimliği, adres). Adres verilmezse kimlik adrestir; adres None ise yazılmaz
    (genişleme modülü: gerçek adres modülün sırasına göre değişir)."""
    addresses = addresses if addresses is not None else names
    return list(zip(names, addresses))


def rel(names):
    """Genişleme modülü kanalları: adres açıklaması yok."""
    return io(names, [None] * len(names))


def word16(prefix, count):
    return [f"{prefix}{i // 16}.{i % 16}" for i in range(count)]


def byte8(prefix, count):
    return [f"{prefix}{i // 8}.{i % 8}" for i in range(count)]


def octal(prefix, count):
    return [f"{prefix}{(i // 8) * 10 + i % 8}" for i in range(count)]


def decimal(prefix, count):
    return [f"{prefix}{i}" for i in range(count)]


# =====================================================================================================
SYMBOLS = []
DEVICES = []

C = "PLC ve Otomasyon"


def device(did, name, category, symbols, manufacturer="", model="", order="", description="", keywords=(), props=None):
    main = symbols[0]["id"]
    d = {"id": did, "name": name, "category": category}
    if manufacturer:
        d["manufacturer"] = manufacturer
    if model:
        d["model"] = model
    if order:
        d["orderNumber"] = order
    if description:
        d["description"] = description
    if keywords:
        d["keywords"] = list(keywords)
    d["symbol"] = main
    if len(symbols) > 1:
        d["parts"] = [s["id"] for s in symbols[1:]]
    if props:
        d["properties"] = props
    SYMBOLS.extend(symbols)
    DEVICES.append(d)


# ---------------------------------------------------------------- genel (markasız)
G = C + "/PLC (EPLAN düzeni)/Genel"
device("dev.plc.gen.cpu8", "Genel PLC CPU 8 DI / 8 DO", G,
       plc("plc.gen.cpu8", "Genel PLC CPU 8 DI / 8 DO", G, "PLC CPU",
           inputs=io(decimal("X", 8)), outputs=io(decimal("Y", 8)),
           top_left=[("+24V", "+"), ("0V", "-"), ("PE", "pe")], bottom_left=[("ETH", "com"), ("A", "com"), ("B", "com")],
           right_parts=[([("S/S", "c")], [("COM", "c")])],
           description="Markasız PLC CPU (EPLAN düzeni): 8 giriş üstte, 8 çıkış altta. Pin işlevlerini yerleştirdikten sonra yazın.",
           keywords=["PLC", "CPU", "genel"]),
       keywords=["PLC", "CPU"], props={"Besleme": "24VDC"})
device("dev.plc.gen.cpu16", "Genel PLC CPU 16 DI / 16 DO (2 sayfa)", G,
       plc("plc.gen.cpu16", "Genel PLC CPU 16 DI / 16 DO", G, "PLC CPU",
           inputs=io(octal("X", 16)), outputs=io(octal("Y", 16)),
           top_left=[("+24V", "+"), ("0V", "-"), ("PE", "pe")], bottom_left=[("ETH", "com"), ("A", "com"), ("B", "com")],
           right_parts=[([("S/S", "c")], [("COM0", "c")]), ([("S/S1", "c")], [("COM1", "c")])],
           keywords=["PLC", "CPU", "genel", "16"]),
       keywords=["PLC", "CPU"], props={"Besleme": "24VDC"})
device("dev.plc.gen.di8", "Genel dijital giriş modülü 8 DI", G,
       plc("plc.gen.di8", "Genel dijital giriş modülü 8 DI", G, "DI 8",
           inputs=io(decimal("X", 8)), top_left=[("+24V", "+"), ("0V", "-")], right_parts=[([("S/S", "c")], ())],
           keywords=["DI", "giriş modülü", "genel"]),
       keywords=["DI", "giriş modülü"])
device("dev.plc.gen.do8", "Genel dijital çıkış modülü 8 DO", G,
       plc("plc.gen.do8", "Genel dijital çıkış modülü 8 DO", G, "DO 8",
           outputs=io(decimal("Y", 8)), top_left=[("+24V", "+"), ("0V", "-")], right_parts=[((), [("COM", "c")])],
           keywords=["DO", "çıkış modülü", "genel"]),
       keywords=["DO", "çıkış modülü"])
device("dev.plc.gen.dio8", "Genel G/Ç modülü 8 DI / 8 DO", G,
       plc("plc.gen.dio8", "Genel G/Ç modülü 8 DI / 8 DO", G, "DI 8 / DO 8",
           inputs=io(decimal("X", 8)), outputs=io(decimal("Y", 8)), top_left=[("+24V", "+"), ("0V", "-")],
           right_parts=[([("S/S", "c")], [("COM", "c")])], keywords=["DIO", "G/Ç modülü", "genel"]),
       keywords=["G/Ç modülü"])
device("dev.plc.gen.di16", "Genel dijital giriş modülü 16 DI (2 sayfa)", G,
       plc("plc.gen.di16", "Genel dijital giriş modülü 16 DI", G, "DI 16",
           inputs=io(decimal("X", 16)), top_left=[("+24V", "+"), ("0V", "-")],
           right_parts=[([("S/S", "c")], ()), ([("S/S1", "c")], ())], keywords=["DI", "16", "genel"]),
       keywords=["DI", "giriş modülü"])
device("dev.plc.gen.do16", "Genel dijital çıkış modülü 16 DO (2 sayfa)", G,
       plc("plc.gen.do16", "Genel dijital çıkış modülü 16 DO", G, "DO 16",
           outputs=io(decimal("Y", 16)), top_left=[("+24V", "+"), ("0V", "-")],
           right_parts=[((), [("COM0", "c")]), ((), [("COM1", "c")])], keywords=["DO", "16", "genel"]),
       keywords=["DO", "çıkış modülü"])
device("dev.plc.gen.ai4", "Genel analog giriş modülü 4 AI", G,
       plc("plc.gen.ai4", "Genel analog giriş modülü 4 AI", G, "AI 4",
           inputs=io(["AI0", "AI1", "AI2", "AI3"]), top_left=[("+24V", "+"), ("0V", "-")], right_parts=[([("AG", "-")], ())],
           keywords=["AI", "analog giriş", "4-20mA", "0-10V"]),
       keywords=["analog giriş"], props={"Giriş": "4-20mA / 0-10V"})
device("dev.plc.gen.ao2", "Genel analog çıkış modülü 2 AO", G,
       plc("plc.gen.ao2", "Genel analog çıkış modülü 2 AO", G, "AO 2",
           outputs=io(["AO0", "AO1"]), top_left=[("+24V", "+"), ("0V", "-")], right_parts=[((), [("AG", "-")])],
           keywords=["AO", "analog çıkış", "0-10V"]),
       keywords=["analog çıkış"], props={"Çıkış": "4-20mA / 0-10V"})

# ---------------------------------------------------------------- Delta AS200 (AS228)
# AS228T/P/R-A: 16 DI X0.0–X0.15 (S/S), 12 DO Y0.0–Y0.11; klemens düzeni: Y0.0–Y0.3 C0, Y0.4–Y0.7 C1, Y0.8–Y0.11 C2.
DA = C + "/PLC (EPLAN düzeni)/Delta AS"
AS_COMM = [("ETH", "com"), ("D+", "com"), ("D-", "com"), ("SG", "com")]
for suffix, out_type in (("T", "transistör NPN (sink) 0,5 A"), ("P", "transistör PNP (source) 0,5 A"), ("R", "röle 2 A")):
    model = f"AS228{suffix}-A"
    device(f"dev.plc.delta.as228{suffix.lower()}", f"Delta {model} CPU 16 DI / 12 DO", DA,
           plc(f"plc.delta.as228{suffix.lower()}", f"Delta {model}", DA, f"DELTA {model}",
               inputs=io(word16("X", 16)), outputs=io(word16("Y", 12)),
               top_left=[("+24V", "+"), ("0V", "-"), ("PE", "pe")], bottom_left=AS_COMM,
               right_parts=[([("S/S", "c")], [("C0", "c"), ("C1", "c")]), ([("S/S1", "c")], [("C2", "c")])],
               description=f"AS200 CPU, 16 giriş X0.0–X0.15, 12 çıkış Y0.0–Y0.11 ({out_type}). Ortak uçlar: "
                           "Y0.0–Y0.3 C0, Y0.4–Y0.7 C1, Y0.8–Y0.11 C2 (klemens bloğu düzeninden). RS-485 x2, Ethernet, CANopen.",
               keywords=["Delta", "AS200", "AS228", "PLC", "CPU"]),
           manufacturer="DELTA", model=model, order=model,
           props={"Giriş": "16 DI 24VDC sink/source", "Çıkış": f"12 DO {out_type}", "Besleme": "24VDC"},
           keywords=["Delta", "AS228", "PLC"])

# ---------------------------------------------------------------- Delta DVP-SE / SA2 / SA (8 DI / 4 DO)
DD = C + "/PLC (EPLAN düzeni)/Delta DVP"


def dvp(sid, model, outputs_right, bottom_left, desc, family, out_type):
    device(f"dev.plc.delta.{sid}", f"Delta {model} 8 DI / 4 DO", DD,
           plc(f"plc.delta.{sid}", f"Delta {model}", DD, f"DELTA {model}",
               inputs=io(octal("X", 8)), outputs=io(octal("Y", 4)),
               top_left=[("+24V", "+"), ("0V", "-"), ("PE", "pe")], bottom_left=bottom_left,
               right_parts=[([("S/S", "c")], outputs_right)], description=desc,
               keywords=["Delta", "DVP", family, "PLC"]),
           manufacturer="DELTA", model=model, order=model,
           props={"Giriş": "8 DI 24VDC sink/source", "Çıkış": f"4 DO {out_type}", "Besleme": "24VDC"},
           keywords=["Delta", "DVP", family])


SE_COMM = [("ETH", "com"), ("SG", "com"), ("COM3+", "com"), ("COM3-", "com")]
SA2_COMM = [("SG", "com"), ("COM3+", "com"), ("COM3-", "com")]
dvp("dvp12se11r", "DVP12SE11R", [("C0", "c")], SE_COMM,
    "DVP-SE: 8 giriş X0–X7 (S/S), 4 röle çıkış Y0–Y3 (C0), Ethernet, RS-485 (COM3: SG, COM3+, COM3-).", "SE", "röle")
dvp("dvp12se11t", "DVP12SE11T", [("UP", "+"), ("ZP", "-")], SE_COMM,
    "DVP-SE: 8 giriş X0–X7 (S/S), 4 transistör çıkış Y0–Y3 (UP/ZP harici 24VDC), Ethernet, RS-485 COM3.", "SE", "transistör NPN")
dvp("dvp12sa211r", "DVP12SA211R", [("C0", "c")], SA2_COMM,
    "DVP-SA2: 8 giriş X0–X7 (S/S), 4 röle çıkış Y0–Y3 (C0), RS-485 COM2/COM3.", "SA2", "röle")
dvp("dvp12sa211t", "DVP12SA211T", [("UP", "+"), ("ZP", "-")], SA2_COMM,
    "DVP-SA2: 8 giriş X0–X7 (S/S), 4 transistör çıkış Y0–Y3 (UP/ZP harici 24VDC), RS-485 COM2/COM3.", "SA2", "transistör NPN")
# DVP-SA (eski): röle çıkış ortakları C0 (Y0), C1 (Y1), C2 (Y2, Y3)
device("dev.plc.delta.dvp12sa11r", "Delta DVP12SA11R 8 DI / 4 DO", DD,
       plc("plc.delta.dvp12sa11r", "Delta DVP12SA11R", DD, "DELTA DVP12SA11R",
           inputs=io(octal("X", 8)), outputs=io(octal("Y", 4)),
           top_left=[("+24V", "+"), ("0V", "-"), ("PE", "pe")],
           bottom_left=[("SG", "com"), ("D+", "com"), ("D-", "com"), ("C2", "c")],
           right_parts=[([("S/S", "c")], [("C0", "c"), ("C1", "c")])],
           description="DVP-SA: 8 giriş X0–X7 (S/S), 4 röle çıkış: Y0 C0, Y1 C1, Y2–Y3 C2 (C2 sol altta).",
           keywords=["Delta", "DVP", "SA", "PLC"]),
       manufacturer="DELTA", model="DVP12SA11R", order="DVP12SA11R",
       props={"Giriş": "8 DI 24VDC", "Çıkış": "4 DO röle", "Besleme": "24VDC"}, keywords=["Delta", "DVP", "SA"])

# ---------------------------------------------------------------- Siemens S7-1200
DS = C + "/PLC (EPLAN düzeni)/Siemens S7-1200"


def s7(sid, model, order, di, dq, out_right, out_type, desc):
    ins = byte8("I", di)
    outs = byte8("Q", dq)
    parts = [([("1M", "c")], out_right)]
    if max(di, dq) > 8:
        parts.append(((), ()))
    device(f"dev.plc.siemens.{sid}", f"Siemens {model} {di} DI / {dq} DQ / 2 AI", DS,
           plc(f"plc.siemens.{sid}", f"Siemens {model}", DS, f"SIEMENS {model.split()[1]}",
               inputs=io(ins), outputs=io(outs),
               top_left=[("L+", "+"), ("M", "-"), ("PE", "pe")],
               bottom_left=[("PN", "com"), ("2M", "-"), ("AI0", "g"), ("AI1", "g")],
               right_parts=parts, description=desc, keywords=["Siemens", "S7-1200", model.split()[1], "PLC", "CPU"]),
           manufacturer="SIEMENS", model=model, order=order,
           props={"Giriş": f"{di} DI 24VDC", "Çıkış": f"{dq} DQ {out_type}", "Analog": "2 AI 0-10V", "Besleme": "24VDC"},
           keywords=["Siemens", "S7-1200"])


s7("1211c.dcdcdc", "CPU 1211C DC/DC/DC", "6ES7211-1AE40-0XB0", 6, 4, [("3L+", "+"), ("3M", "-")], "transistör 0,5 A",
   "6 DI I0.0–I0.5 (1M), 4 DQ Q0.0–Q0.3 (3L+/3M), 2 AI (2M), PROFINET.")
s7("1212c.dcdcdc", "CPU 1212C DC/DC/DC", "6ES7212-1AE40-0XB0", 8, 6, [("3L+", "+"), ("3M", "-")], "transistör 0,5 A",
   "8 DI I0.0–I0.7 (1M), 6 DQ Q0.0–Q0.5 (3L+/3M), 2 AI (2M), PROFINET.")
s7("1214c.dcdcdc", "CPU 1214C DC/DC/DC", "6ES7214-1AG40-0XB0", 14, 10, [("3L+", "+"), ("3M", "-")], "transistör 0,5 A",
   "14 DI I0.0–I1.5 (1M), 10 DQ Q0.0–Q1.1 (3L+/3M), 2 AI (2M), PROFINET. 2 sayfa.")
s7("1214c.dcdcrly", "CPU 1214C DC/DC/RLY", "6ES7214-1HG40-0XB0", 14, 10, [("1L", "c"), ("2L", "c")], "röle 2 A",
   "14 DI I0.0–I1.5 (1M), 10 röle DQ: Q0.0–Q0.4 1L, Q0.5–Q1.1 2L; 2 AI (2M), PROFINET. 2 sayfa.")

# ---------------------------------------------------------------- VEICHI
DV = C + "/PLC (EPLAN düzeni)/VEICHI"
device("dev.plc.veichi.vc5-1616mat", "VEICHI VC5-1616MAT CPU 16 DI / 16 DO", DV,
       plc("plc.veichi.vc5-1616mat", "VEICHI VC5-1616MAT", DV, "VEICHI VC5",
           inputs=io(octal("X", 16)), outputs=io(octal("Y", 16)),
           top_left=[("L", "l"), ("N", "n"), ("24V", "+"), ("COM", "-")], bottom_left=[("ETH", "com"), ("485+", "com"), ("485-", "com"), ("SG", "com")],
           right_parts=[([("S/S", "c"), ("PE", "pe")], [("COM0", "c"), ("COM1", "c")]), ((), [("COM2", "c")])],
           description="VC5 CPU: 16 giriş X0–X17 (S/S), 16 transistör çıkış Y0–Y17, AC220V besleme, 24V/COM sensör "
                       "beslemesi çıkışı, RS-485, Ethernet, EtherCAT, CANopen. Çıkış ortakları VC ailesi düzenine göre "
                       "(Y0–Y3 COM0, Y4–Y7 COM1, Y10–Y17 COM2); VC5 kılavuzundan doğrulayın.",
           keywords=["VEICHI", "VC5", "PLC", "CPU", "EtherCAT"]),
       manufacturer="VEICHI", model="VC5-1616MAT", order="VC5-1616MAT-8",
       props={"Giriş": "16 DI 24VDC", "Çıkış": "16 DO transistör", "Besleme": "220VAC"}, keywords=["VEICHI", "VC5"])
device("dev.plc.veichi.vc-0808ent", "VEICHI VC-0808ENT G/Ç modülü 8 DI / 8 DO", DV,
       plc("plc.veichi.vc-0808ent", "VEICHI VC-0808ENT", DV, "VEICHI VC-0808ENT",
           inputs=rel(octal("X", 8)), outputs=rel(octal("Y", 8)), right_parts=[([("S/S", "c")], [("COM0", "c")])],
           description="Genişleme modülü: 8 giriş X0–X7 (S/S), 8 transistör çıkış Y0–Y7 (COM0). Adresler CPU'dan devam eder.",
           keywords=["VEICHI", "VC", "genişleme", "0808ENT"]),
       manufacturer="VEICHI", model="VC-0808ENT", order="VC-0808ENT", keywords=["VEICHI", "VC"])
device("dev.plc.veichi.vc-0808enr", "VEICHI VC-0808ENR G/Ç modülü 8 DI / 8 DO röle", DV,
       plc("plc.veichi.vc-0808enr", "VEICHI VC-0808ENR", DV, "VEICHI VC-0808ENR",
           inputs=rel(octal("X", 8)), outputs=rel(octal("Y", 8)), right_parts=[([("S/S", "c")], [("COM0", "c")])],
           description="Genişleme modülü: 8 giriş X0–X7 (S/S), 8 röle çıkış Y0–Y7 (COM0).",
           keywords=["VEICHI", "VC", "genişleme", "0808ENR"]),
       manufacturer="VEICHI", model="VC-0808ENR", order="VC-0808ENR", keywords=["VEICHI", "VC"])
device("dev.plc.veichi.vc-0016ent", "VEICHI VC-0016ENT çıkış modülü 16 DO (2 sayfa)", DV,
       plc("plc.veichi.vc-0016ent", "VEICHI VC-0016ENT", DV, "VEICHI VC-0016ENT",
           outputs=rel(octal("Y", 16)), right_parts=[((), [("COM0", "c")]), ((), [("COM1", "c")])],
           description="Genişleme modülü: 16 transistör çıkış, Y0–Y7 COM0, Y10–Y17 COM1.",
           keywords=["VEICHI", "VC", "genişleme", "0016ENT"]),
       manufacturer="VEICHI", model="VC-0016ENT", order="VC-0016ENT", keywords=["VEICHI", "VC"])
device("dev.plc.veichi.vc-1600enn", "VEICHI VC-1600ENN giriş modülü 16 DI (2 sayfa)", DV,
       plc("plc.veichi.vc-1600enn", "VEICHI VC-1600ENN", DV, "VEICHI VC-1600ENN",
           inputs=rel(octal("X", 16)), right_parts=[([("S/S", "c")], ()), ((), ())],
           description="Genişleme modülü: 16 giriş X0–X7, X10–X17 (S/S).",
           keywords=["VEICHI", "VC", "genişleme", "1600ENN"]),
       manufacturer="VEICHI", model="VC-1600ENN", order="VC-1600ENN", keywords=["VEICHI", "VC"])
# Firma projesindeki (Düz Hat Sırlama) VH serisi: klemens adları EPLAN çiziminden
device("dev.plc.veichi.vh210-0808tn", "VEICHI VH210-0808TN CPU 8 DI / 8 DO", DV,
       plc("plc.veichi.vh210-0808tn", "VEICHI VH210-0808TN", DV, "VEICHI VH210",
           inputs=io(decimal("X", 8)), outputs=io(decimal("Y", 8)),
           top_left=[("A", "com"), ("B", "com"), ("+24V", "+"), ("0V", "-")],
           bottom_left=[("ETHERNET", "com"), ("GND", "com"), ("RX", "com"), ("TX", "com")],
           right_parts=[([("SS", "c")], [("PE", "pe"), ("COM", "c")])],
           description="VH210 CPU: 8 giriş X0–X7 (SS), 8 transistör çıkış Y0–Y7 (COM), RS-485 A/B, Ethernet.",
           keywords=["VEICHI", "VH210", "PLC", "CPU"]),
       manufacturer="VEICHI", model="VH210-0808TN", order="VH210-0808TN", keywords=["VEICHI", "VH210"])
device("dev.plc.veichi.vh-0808etn", "VEICHI VH-0808ETN G/Ç modülü 8 DI / 8 DO", DV,
       plc("plc.veichi.vh-0808etn", "VEICHI VH-0808ETN", DV, "VEICHI 0808ETN",
           inputs=rel([f"A{i + 1}" for i in range(8)]),
           outputs=rel([f"B{i + 1}" for i in range(8)]),
           right_parts=[([("A9", "+")], [("B9", "c")])],
           description="VH G/Ç modülü: girişler A1–A8, +24V A9; çıkışlar B1–B8, COM B9. PLC adresleri (X10, Y10…) "
                       "modülün sırasına göre: pin işlevine veya pin adına yazın.",
           keywords=["VEICHI", "VH", "0808ETN", "modül"]),
       manufacturer="VEICHI", model="VH-0808ETN", order="VH-0808ETN", keywords=["VEICHI", "VH"])


def main():
    ids = [s["id"] for s in SYMBOLS]
    assert len(ids) == len(set(ids)), "çift sembol kimliği"
    with open(SYM_OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump({"formatVersion": 1, "library": "MYG IEC 60617 PLC (EPLAN)", "version": VERSION,
                   "title": "PLC ve G/Ç modülleri (EPLAN düzeni)", "symbols": SYMBOLS}, f, ensure_ascii=False, indent=2)
        f.write("\n")
    with open(DEV_OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump({"formatVersion": 1, "library": "MYG PLC", "version": VERSION, "devices": DEVICES}, f,
                  ensure_ascii=False, indent=2)
        f.write("\n")
    print(f"{len(SYMBOLS)} sembol, {len(DEVICES)} cihaz")


if __name__ == "__main__":
    main()
