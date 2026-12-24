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
CELL = 64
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


old = json.loads((DST / "kindler_anchors.json").read_text())
new = {}

# Kepala: dipotong di tengah, lalu dicari letak sumbu dan matanya.
sheet = []
for i, name in enumerate(HEADS):
    px = read(SRC / f"head_{name.lower()}_diam.png")
    solid = px[..., 3] > 0
    rows, wide = np.flatnonzero(solid.any(1)), solid.sum(1)
    top = next(y for y in rows if wide[y] >= 12)  # tepi atas lilinnya; di atasnya hanya sumbu
    cols = np.flatnonzero(solid[top + 2])
    mid = (cols[0] + cols[-1] + 1) // 2
    px, base = px[:, mid - 16:mid + 16], int(rows[-1])
    wick = np.flatnonzero(px[rows[0], :, 3] > 0)
    new[f"head_{name}"] = {"cell": [i * 32, 0, 32, 32], "WickTip": [int(wick.mean()), int(rows[0])], "base_row": base,
                           "height": base - int(top), "width": len(cols), "EyeAnchor": [18, min(int(top) + 9, base - 4)]}
    sheet.append(px)
write(DST / "head_wick_states_4x32.png", np.hstack(sheet))

new.update({k: v for k, v in old.items() if k.startswith(("weapon_", "scarf_"))})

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
        for (hx, hy, turn), (wx, wy, angle) in zip(points["head"], points["hand"]):
            entry = {"cell": [n * CELL, 0, CELL, CELL], "HeadAnchor": [round(32 + hx * 32), round(64 - hy * 32)],
                     "HandAnchor": [round(32 + wx * 32), round(63 - wy * 32)]}
            if sheet_name == "strike":
                entry["weapon_angle"] = round(angle)
            if sheet_name == "dash":
                # Tangan model tersembunyi di balik kepala. Senjatanya diseret di belakang, supaya wajahnya tidak tertutup.
                entry["HandAnchor"], entry["weapon_angle"] = [entry["HeadAnchor"][0] - 12, entry["HeadAnchor"][1] + 5], 172
            if sheet_name in PUDDLE:
                entry["head_angle"] = round(turn - 88)
                if n in PUDDLE[sheet_name]:
                    entry["puddle"] = True
            n += 1
            new[f"body_{sheet_name}_f{n}"] = entry
new.update({k: v for k, v in old.items() if k.startswith("eyes_")})
(DST / "kindler_anchors.json").write_text("{\n" + ",\n".join(f" {json.dumps(k)}: {json.dumps(v)}" for k, v in new.items()) + "\n}\n")
print("KINDLER", len(new), {k: v for k, v in new.items() if k.startswith("head_")})
