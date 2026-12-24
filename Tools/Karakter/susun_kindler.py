"""Menyusun hasil render Kindler menjadi lembar dan titik anchor yang dipakai Unity.

Cara pakai (setelah buat_karakter.py):
  Blender -b --factory-startup -P Tools/Karakter/susun_kindler.py -- <folder hasil render>
Lalu di Unity jalankan menu Wickbound > Impor Anchor Kindler. Ditulis dengan bantuan AI (Claude).
"""
import json
import sys
from pathlib import Path

import bpy
import numpy as np

SRC = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
DST = Path(__file__).resolve().parents[2] / "Assets" / "Kindler"
CELL = 128  # 2 unit pada 64 PPU
HALF = CELL // 2
SHEETS = {k: [k] for k in ("idle", "walk", "run", "jump", "fall", "land", "dash", "hurt", "form", "death")}
SHEETS["strike"] = ["strike1", "strike2", "strike3"]
PUDDLE = {"form": range(0, 5), "death": range(4, 10)}  # tubuhnya masih rebah: tanpa senjata, syal, dan api
HEADS = ("Blazing", "Steady", "Fading", "Wick0")


def read(path):
    img = bpy.data.images.load(str(path))
    w, h = img.size
    return np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1]  # baris 0 = atas


def write(path, px):
    h, w, _ = px.shape
    img = bpy.data.images.new("lembar", w, h, alpha=True)
    img.pixels = px[::-1].ravel()
    img.filepath_raw, img.file_format = str(path), "PNG"
    img.save()


def rgb(code):
    return [int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)] + [1]


def without_eyes(px, base):
    """Mata di teksturnya dihapus, karena mata yang berkedip ditempel di Unity. Letaknya menjadi EyeAnchor."""
    box = np.zeros(px.shape[:2], bool)
    box[base - 16:base - 5, 29:48] = True
    pale = box & (px[..., 2] > 0.43) & (px[..., 3] > 0)
    white = box & (px[..., 2] > 0.6) & (px[..., 3] > 0)
    row = int(round(np.flatnonzero(white.any(1)).mean()))
    for y, x in zip(*np.nonzero(pale)):
        if abs(y - row) <= 2:
            px[y, x] = px[row + 4, x]
    return px, [38, row]


def match_head(px):
    """Kepala korek Long Match dibuat lebih besar dan membara, supaya ujungnya terbaca."""
    tip = int(np.flatnonzero((px[..., 3] > 0).any(0))[-1]) - 6
    yy, xx = np.mgrid[0:px.shape[0], 0:px.shape[1]]
    d = np.hypot((xx - tip) / 9.5, (yy - 31.5) / 6.5)
    glow = np.hypot((xx - tip + 2) / 9.5, (yy - 29.5) / 6.5)
    px[d < 1.17] = rgb("0B0D11")
    for limit, code in ((1.0, "7E2C16"), (0.95, "B5451B"), (0.75, "F08A2A"), (0.5, "FBB64E"), (0.28, "FFF7D8")):
        px[(d < 1) & (glow < limit)] = rgb(code)
    px[(d < 1) & (glow >= 1)] = rgb("7E2C16")
    return px


old = json.loads((DST / "kindler_anchors.json").read_text())
new = {}

# Kepala: dipotong di tengah, lalu dicari letak sumbu dan matanya.
sheet = []
for i, name in enumerate(HEADS):
    px = read(SRC / f"head_{name.lower()}_diam.png")
    solid = px[..., 3] > 0
    rows, wide = np.flatnonzero(solid.any(1)), solid.sum(1)
    top = next(y for y in rows if wide[y] >= 24)  # tepi atas lilinnya; di atasnya hanya sumbu
    cols = np.flatnonzero(solid[top + 2])
    mid = (cols[0] + cols[-1] + 1) // 2
    px, base = px[:, mid - 32:mid + 32], int(rows[-1])
    wick = np.flatnonzero(px[rows[0], :, 3] > 0)
    px, eye = without_eyes(px.copy(), base)
    new[f"head_{name}"] = {"cell": [i * 64, 0, 64, 64], "WickTip": [int(wick.mean()), int(rows[0])], "base_row": base,
                           "height": base - int(top), "width": len(cols), "EyeAnchor": eye}
    sheet.append(px)
write(DST / "head_wick_states_4x32.png", np.hstack(sheet))

# Senjata: titik pegangnya di kolom 36 sel render, tepat di tengah tingginya.
arms = []
for i, name in enumerate(("Taper", "LongMatch", "TwinSpark", "WaxLadle")):
    px = read(SRC / f"weapon_{name}_diam.png").copy()
    arms.append(match_head(px) if name == "LongMatch" else px)
    new[f"weapon_{name}"] = {"cell": [i * 128, 0, 128, 64], "Grip": [36, 31], "length": int(np.flatnonzero((px[..., 3] > 0).any(0))[-1]) - 36}
write(DST / "weapons_4x32.png", np.hstack(arms))
new.update({k: v for k, v in old.items() if k.startswith("scarf_")})

# Badan: satu lembar per gerakan. Titiknya dari sendi kepala dan tangan model.
clips = {c["name"]: c for c in json.loads((SRC / "body.json").read_text())["clips"]}
for sheet_name, parts in SHEETS.items():
    for file in DST.glob(f"body_{sheet_name}_*x64.png"):
        file.unlink()
    cells = np.hstack([read(SRC / f"body_{p}.png") for p in parts])
    count = cells.shape[1] // CELL
    write(DST / f"body_{sheet_name}_{count}x64.png", cells)
    n = 0
    for part in parts:
        points = clips[part]["points"]
        for (hx, hy, turn), (wx, wy, angle), (ox, oy, _) in zip(points["head"], points["hand"], points["off"]):
            entry = {"cell": [n * CELL, 0, CELL, CELL], "HeadAnchor": [round(HALF + hx * HALF), round(CELL - hy * HALF)],
                     "HandAnchor": [round(HALF + wx * HALF), round(CELL - 1 - wy * HALF)],
                     "OffAnchor": [round(HALF + ox * HALF), round(CELL - 1 - oy * HALF)]}
            if sheet_name == "strike":
                entry["weapon_angle"] = round(angle)
            if sheet_name == "dash":
                # Tangan model tersembunyi di balik kepala. Senjatanya diseret di belakang, supaya wajahnya tidak tertutup.
                entry["HandAnchor"], entry["weapon_angle"] = [entry["HeadAnchor"][0] - 24, entry["HeadAnchor"][1] + 10], 172
            if sheet_name in PUDDLE:
                entry["head_angle"] = round(turn - 88)
                if n in PUDDLE[sheet_name]:
                    entry["puddle"] = True
            n += 1
            new[f"body_{sheet_name}_f{n}"] = entry
new.update({k: v for k, v in old.items() if k.startswith("eyes_")})
(DST / "kindler_anchors.json").write_text("{\n" + ",\n".join(f" {json.dumps(k)}: {json.dumps(v)}" for k, v in new.items()) + "\n}\n")
print("KINDLER", len(new), {k: v for k, v in new.items() if k.startswith("head_")})
