"""Menggambar bagian Kindler yang bukan model 3D: mata, ekor syal, dan api di sumbunya. 64 PPU.

Cara pakai: python3 Tools/Karakter/gambar_kindler.py (butuh numpy, misalnya Python bawaan Blender), lalu susun_kindler.py.
Ditulis dengan bantuan AI (Claude).
"""
import json
import math
import struct
import zlib
from pathlib import Path

import numpy as np

DST = Path(__file__).resolve().parents[2] / "Assets" / "Kindler"
FIRE = ["7E2C16", "B5451B", "DE7122", "F59A23", "FBC36A", "FFE2A0", "FFF7D8"]
CLOTH = ["0B0D11", "292235", "362D45", "544767", "7A6A8F"]


def rgb(code):
    return [int(code[i:i + 2], 16) for i in (0, 2, 4)] + [255]


def save(name, px):
    h, w = px.shape[:2]
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    raw = b"".join(b"\0" + row.tobytes() for row in px)
    (DST / name).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                             + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


# ---------- Mata: 6 sel 24 x 8. Mata depan lebih lebar, karena wajahnya menoleh tiga perempat. ----------
EYES = {
    "normal": ["rrrrrrrrr...rrrrrrr", "rwwwwwwwr...rwwwwwr", "rwwwwwwwr...rwwwwwr", "rwwwwwwwr...rwwwwwr", "ryyyyyyyr...ryyyyyr", "rrrrrrrrr...rrrrrrr"],
    "blink_half": ["...................", "rrrrrrrrr...rrrrrrr", "rwwwwwwwr...rwwwwwr", "ryyyyyyyr...ryyyyyr", "rrrrrrrrr...rrrrrrr", "..................."],
    "blink_closed": ["...................", "...................", "rrrrrrrrr...rrrrrrr", ".rrrrrrr.....rrrrr.", "...................", "..................."],
    "hurt": ["rr.............rr..", ".rrww........wwrr..", "...rwwwr...rwwr....", "...rwwwr...rwwr....", ".rrww........wwrr..", "rr.............rr.."],
    "focus": ["rrr................", "rwwrrrr......rrrrrr", "rwwwwwwrr.rrrwwwwwr", ".rwwwwwwr.rwwwwwwr.", "..ryyyyyr.ryyyyrr..", "...rrrrrr.rrrrr...."],
    "dim": ["...................", "rrrrrrrrr...rrrrrrr", "roooooooR...roooooR", "rrrrrrrrr...rrrrrrr", "...................", "..................."],
}
INK = {"r": "8E3516", "R": "8E3516", "w": "FFF7D8", "y": "FBC36A", "o": "F9AF4C"}
eyes = np.zeros((8, 6 * 24, 4), np.uint8)
anchors = {}
for i, (name, rows) in enumerate(EYES.items()):
    for y, row in enumerate(rows):
        for x, mark in enumerate(row):
            if mark != ".":
                eyes[y + 1, i * 24 + 2 + x] = rgb(INK[mark])
    anchors["eyes_" + name] = {"cell": [i * 24, 0, 24, 8], "pivot": [11, 3]}
save("eyes_6x12x3.png", eyes)


# ---------- Ekor syal: 7 sel 32 x 18, pangkal di kanan (28, 8). ----------
def scarf(phase, wave, droop, length):
    cell = np.zeros((18, 32, 4), np.uint8)
    for x in range(length):
        t = x / length
        mid = 8 + droop * t * t + wave * math.sin(phase + t * 5) * t
        half = 3.6 * (1 - t * 0.45) + 0.5 * math.sin(x * 1.7)
        if t > 0.9 and x % 3 == 0:
            continue  # ujung yang robek
        for y in range(18):
            d = (y - mid) / half
            if abs(d) > 1.35:
                continue
            fold = math.sin(phase + t * 7 + 0.6)
            code = CLOTH[0] if abs(d) > 1 else CLOTH[4] if d < -0.6 else CLOTH[3] if d < 0.1 + fold * 0.3 else CLOTH[2] if d < 0.7 else CLOTH[1]
            if t > 0.8 and abs(d) <= 1:
                code = "F59A23" if t > 0.9 else "B5451B"  # ujungnya membara, sama dengan tepi mantelnya
            cell[y, 28 - x] = rgb(code)
    return cell


names = ["idle_1", "idle_2"] + [f"run_{i}" for i in range(1, 5)] + ["dash"]
cells = [scarf(0, 1.6, 5, 21), scarf(1.6, 1.6, 5, 21)] + [scarf(i * math.pi / 2, 2.6, 1, 25) for i in range(4)] + [scarf(0.4, 0.8, -1, 28)]
save("scarf_tail_anim_7x16x9.png", np.hstack(cells))
for i, name in enumerate(names):
    anchors["scarf_tail_" + name] = {"cell": [i * 32, 0, 32, 18], "Base": [28, 8]}


# ---------- Api: 4 frame tegak di baris atas, 4 frame condong ke belakang di baris bawah. ----------
def flame(w, h, phase, lean):
    yy, xx = np.mgrid[0:h, 0:w]
    y = h - yy - 0.5  # dari pangkal ke ujung
    u = y / (h - 1)
    sway = np.sin(phase + u * 4.2) * u * w * 0.11 - lean * u ** 1.4 * w * 0.3
    x = xx + 0.5 - w / 2 - sway + (lean * w * 0.12)
    r = w * (0.36 + 0.03 * math.sin(phase * 2))
    wide = np.where(u < 0.3, np.sqrt(np.clip(1 - ((0.3 - u) / 0.32) ** 2, 0, 1)), np.clip((1 - u) / 0.7, 0, 1) ** 0.85) * r
    side = 1 - np.abs(x) / np.maximum(wide, 0.01)
    # Lidah kecil yang lepas di dekat ujung.
    notch = (np.sin(phase + u * 13 + np.sign(x)) > 0.55) & (u > 0.5) & (side < 0.35)
    val = np.where(notch, -1, side) - u * 0.42 + 0.2
    out = np.zeros((h, w, 4), np.uint8)
    for cut, code in zip((0.0, 0.1, 0.22, 0.36, 0.52, 0.68, 0.84), FIRE):
        out[(val > cut) & (side > 0) & ~notch] = rgb(code)
    return out


for name, w, h in (("large_10x16", 20, 32), ("medium_8x12", 16, 24), ("small_5x8", 10, 16)):
    rows = [np.hstack([flame(w, h, i * math.pi / 2, lean) for i in range(4)]) for lean in (0, 1)]
    save(f"fx_fire_{name}.png", np.vstack(rows))

data = json.loads((DST / "kindler_anchors.json").read_text())
data = {k: v for k, v in data.items() if not k.startswith(("eyes_", "scarf_"))}
data.update(anchors)
(DST / "kindler_anchors.json").write_text("{\n" + ",\n".join(f" {json.dumps(k)}: {json.dumps(v)}" for k, v in data.items()) + "\n}\n")


# ---------- Melt: genangan lilin, 2 frame menyusut lalu 4 frame meluncur. Sel 96 x 32, kakinya di dasar. ----------
WAX = ["2A1410", "B5541F", "DE7F2A", "F5A53C", "FBC96F", "FFE9B0"]


def puddle(phase, half, height):
    cell = np.zeros((32, 96, 4), np.uint8)
    top = np.zeros(96)
    for x in range(96):
        t = (x - 50) / half  # -1 ekornya, 1 bagian depannya
        if abs(t) >= 1:
            continue
        body = math.sqrt(1 - t * t) if t > 0 else (1 - t * t) ** 1.6
        top[x] = max(3, height * body * (0.8 + 0.2 * t) + 1.4 * math.sin(phase + x * 0.33) * (1 - abs(t)))
    for x in range(96):
        for y in range(int(round(top[x]))):
            light = y / max(top[x], 1) + 0.15 * math.sin(phase + x * 0.2)
            code = WAX[1] if y < 2 else WAX[2] if light < 0.35 else WAX[3] if light < 0.62 else WAX[4] if light < 0.86 else WAX[5]
            cell[31 - y, x] = rgb(code)
    solid = cell[..., 3] > 0
    near = solid.copy()
    near[1:] |= solid[:-1]; near[:-1] |= solid[1:]; near[:, 1:] |= solid[:, :-1]; near[:, :-1] |= solid[:, 1:]
    cell[near & ~solid] = rgb(WAX[0])
    # Mata yang masih terbuka di dalam lilinnya.
    if height < 20:
        for x in (62, 63, 64, 68, 69, 70):
            cell[31 - int(height * 0.55), x] = rgb("FFF7D8")
            cell[30 - int(height * 0.55), x] = rgb("8E3516")
    return cell


save("melt_6x96.png", np.hstack([puddle(0, 24, 27), puddle(1, 32, 19)] + [puddle(i * math.pi / 2, 40, 14) for i in range(4)]))
