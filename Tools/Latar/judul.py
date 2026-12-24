"""Layar judul: dasar The Wickwell, dengan Spire gelap jauh di atas. python3 judul.py Assets/World/Latar"""
import math
import sys
from pathlib import Path

import numpy as np

from kuas import Kanvas, noise, ramp

DST = Path(sys.argv[1])
DST.mkdir(parents=True, exist_ok=True)
WARNA = ramp("05070C", "0C1119", "17202C", "26323F", "3D4D5C", "5E7080")
W, H = 704, 400  # sedikit lebih besar dari layar, supaya lapisannya bisa bergerak

# 1. Langit di mulut sumur: kabut dan cincin matahari yang padam.
k = Kanvas(W, H, False)
def sky(x, y):
    d = np.hypot((x - W / 2) / 1.0, (y - 330) / 0.9)
    ring = np.exp(-((d - 62) / 5.0) ** 2) * 0.3
    return 0.60 - np.clip(d / 360, 0, 1) ** 0.7 * 0.5 + ring + (noise(W, H, 46, 4)[::-1][y.astype(int).clip(0, H - 1), x.astype(int).clip(0, W - 1)] - 0.5) * 0.10
k.rect(0, 0, W, H, sky)
k.save(DST / "judul_1.png", WARNA)

# 2. The Spire: menara bertingkat yang menjulang ke matahari padam.
k = Kanvas(W, H, False)
cx = W / 2
levels = [(0, 74), (70, 66), (74, 74), (78, 60), (150, 52), (154, 60), (158, 46), (216, 39), (220, 46), (224, 33), (268, 27), (271, 33), (275, 22), (308, 16), (311, 20), (314, 11), (338, 6), (366, 0.5)]
def tower(x, y):
    side = (x - cx) / 74
    return 0.15 - 0.07 * side + 0.05 * (y / H)
k.poly([(cx - r, y) for y, r in levels] + [(cx + r, y) for y, r in reversed(levels)], tower)
for y0, r in ((18, 60), (96, 48), (170, 36), (234, 26), (280, 17)):
    n = max(2, int(r / 9))
    for i in range(n):
        x = cx + (i - (n - 1) / 2) * (r * 1.7 / n)
        k.rect(x - 2, y0, x + 2, y0 + 20, 0.04)
        k.disc(x, y0 + 20, 2.2, 0.04)
for y, r in levels:
    if r > 15:
        for i in range(-3, 4):
            k.limb((cx + i * r / 3.4, y, 1.4), (cx + i * r / 3.4, y - 6 - (i * i * 7 % 9), .6), 0.27)
k.rim(0.09)
k.haze(lambda t: (0.34, 0.5 * (1 - t) ** 1.4))
k.save(DST / "judul_2.png", WARNA)

# 3. Dinding sumur di kiri dan kanan, dengan tangga spiral dan warga yang membeku menatap ke atas.
k = Kanvas(W, H, False)
wall = noise(8, H, 40, 9)
for side in (-1, 1):
    edge = [(cx + side * (150 + 34 * math.sin(y / 60 + (side > 0)) + 60 * (y / H) ** 2), y) for y in range(0, H + 20, 20)]
    k.poly(edge + [(cx + side * 420, H + 20), (cx + side * 420, 0)], 0.15)
mask = k.a.copy()
b = Kanvas(W, H, False)
b.bricks(0, 0, W, H, 0.17, row=14, seed=3, contrast=0.035, gap=0.06)
k.v = np.where(mask, b.v, k.v)
for i in range(5):  # tangga menempel di dinding, naik berselang-seling
    side = -1 if i % 2 else 1
    y0 = 20 + i * 78
    for s in range(15):
        x = cx + side * (140 + s * 15)
        y = y0 + s * 5.2
        k.rect(x - 8, y - 5, x + 8, y, 0.27)
        k.rect(x - 8, y - 9, x + 8, y - 5, 0.10)
        if s % 4 == 2:
            k.figure(x, y, 19 + (s % 3) * 2, 0.07, ("up", "reach", "stand")[(s + i) % 3], -side)
    k.drips(cx + side * 140 - (100 if side < 0 else 0), cx + side * 140 + (100 if side > 0 else 0), y0 + 8, 14, 0.2, seed=i, step=11) if i < 0 else None
k.rim(0.06)
k.haze(lambda t: (0.30, 0.22 * (1 - t)))
k.save(DST / "judul_3.png", WARNA)

# 4. Bibir depan yang gelap: akar lilin beku di atas, rantai, dan bebatuan di bawah.
k = Kanvas(W, H, False)
for side in (-1, 1):
    k.poly([(cx + side * 360, H), (cx + side * 235, H), (cx + side * 262, H - 60), (cx + side * 285, H - 160), (cx + side * 300, H - 260), (cx + side * 290, 120), (cx + side * 262, 60), (cx + side * 240, 0), (cx + side * 360, 0)], 0.05)
    k.drips(cx + side * 300 - 55, cx + side * 300 + 55, H + 4, 90, 0.07, seed=20 + side, step=9)
    k.chain(cx + side * 214, H - 150, H, 0.09, 10)
k.drips(0, W, H + 2, 34, 0.06, seed=31, step=8)
k.rim(0.05)
k.save(DST / "judul_4.png", WARNA)

# 5. Pijakan batu tempat lilin-lilin menu berdiri. Ini kena cahaya api.
k = Kanvas(W, 112, False)
top = 92
k.bricks(0, 0, W, top - 8, 0.36, row=17, seed=12, contrast=0.07, gap=0.14)
k.rect(0, top - 9, W, top, lambda x, y: 0.62 - (np.mod(x + 11 * np.sin(np.floor(x / 57)), 57) < 2) * 0.3 + (y > top - 2) * 0.16)
k.drips(20, W - 20, top - 6, 22, 0.62, seed=44, step=23)
k.rim(0.08)
k.haze(lambda t: (0.02, 0.85 * (1 - t) ** 1.2))
k.save(DST / "judul_5.png", ramp("05070C", "131A24", "2A3542", "4C5A68", "7D8B98", "A7B2BC"))
