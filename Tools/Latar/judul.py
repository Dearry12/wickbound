"""Layar judul: kota The Wickwell yang membeku, Spire gelap di tengah, dan judul berhuruf lilin.

python3 judul.py Assets/World/Latar
Digambar 2 piksel per satuan layar, lebih halus daripada dunia, karena gambarnya besar dan hampir diam.
Kindler ada di kindler_judul.py. Ditulis dengan bantuan AI (Claude).
"""
import math
import sys
from pathlib import Path

import numpy as np

from kuas import Kanvas, noise, ramp, rgb, write_png

DST = Path(sys.argv[1])
DST.mkdir(parents=True, exist_ok=True)
WARNA = ramp("05070C", "0B1018", "141D28", "22303D", "384959", "566979", "7C8F9C", steps=13)
W, H = 1408, 800  # lebih besar dari layar, supaya lapisannya bisa bergerak dan cukup untuk layar 16:10


def at(x, y):
    """Titik di layar 1280x720 (y dari atas) menjadi titik di kanvas (y dari bawah)."""
    return x + 64, 760 - y


SX, SY = at(690, 300)  # pusat matahari padam, tepat di belakang puncak Spire

# 1. Langit: kabut paling terang di belakang Spire dan Kindler, gelap di kiri tempat menu.
k = Kanvas(W, H, False)
clouds = noise(W, H, 150, 4, False) * .6 + noise(W, H, 50, 5, False) * .4
yy, xx = np.mgrid[0:H, 0:W]
up = H - 1 - yy
d = np.hypot(xx - SX, up - SY)
glow = np.exp(-(np.hypot((xx - SX - 170) / 1.35, up - SY + 40) / 330) ** 2)
k.v = .11 + .56 * glow + (clouds - .5) * .20 * (.35 + glow)
k.v += np.exp(-((d - 104) / 5) ** 2) * .42 + np.exp(-((d - 104) / 26) ** 2) * .10
k.v = np.where(d < 98, k.v * .72, k.v)
k.a[:] = True
k.save(DST / "judul_1.png", WARNA)

# 2. The Spire, dan deretan atap yang paling jauh.
k = Kanvas(W, H, False)
rng = np.random.default_rng(8)
base = at(0, 560)[1]
for x in range(-20, W, 34):
    h = base + rng.uniform(-14, 34) + 26 * math.exp(-((x - SX) / 260) ** 2)
    w = rng.uniform(26, 46)
    k.poly([(x, 0), (x, h), (x + w / 2, h + rng.uniform(16, 52)), (x + w, h), (x + w, 0)], .30)
top = at(0, 214)[1]
steps = [(base - 40, 92), (base + 60, 78), (base + 66, 88), (base + 74, 66), (base + 150, 54), (base + 156, 64), (base + 164, 44),
         (base + 214, 34), (base + 220, 43), (base + 227, 26), (base + 268, 17), (base + 273, 23), (base + 279, 11), (top - 26, 5), (top + 8, 1)]
k.poly([(SX - r, y) for y, r in steps] + [(SX + r, y) for y, r in reversed(steps)], lambda x, y: .13 - .05 * (x - SX) / 90 + .03 * y / H)
for y0, r, n in ((base + 8, 70, 5), (base + 96, 50, 4), (base + 176, 32, 3), (base + 234, 16, 2)):
    for i in range(n):
        x = SX + (i - (n - 1) / 2) * r * 1.8 / n
        k.rect(x - 3, y0, x + 3, y0 + 26, .05)
        k.disc(x, y0 + 26, 3, .05)
for y, r in steps:
    if r > 20:
        for i in range(-4, 5):
            k.limb((SX + i * r / 4.4, y, 2), (SX + i * r / 4.4, y - 8 - (i * i * 7 % 15), .8), .20)
for side in (-1, 1):  # jembatan gantung yang putus menuju Spire
    k.path([(SX + side * (90 + i * 16), base + 40 - 26 * math.sin(i / 11 * math.pi) + i * 3, 2.4) for i in range(12 if side < 0 else 8)], .16)
k.rim(.12, 2, 2)
k.haze(lambda t: (.44, .72 * max(0, 1 - t / .62) ** 1.1))
k.save(DST / "judul_2.png", WARNA)


def house(k, x, y, w, h, v, seed):
    """Rumah beku: atap runcing, jendela gelap, dan lilin yang menggantung dari cucurannya."""
    rng = np.random.default_rng(seed)
    peak = h * rng.uniform(.38, .6)
    k.rect(x, 0, x + w, y + h, lambda a, b: v - .03 * (a - x) / w + (np.mod(b - y, 22) < 2) * -.02)
    k.poly([(x - 8, y + h), (x + w * .5, y + h + peak), (x + w + 8, y + h)], v + .05, .10)
    if rng.random() < .5:
        c = x + w * rng.uniform(.62, .8)
        k.rect(c, y + h, c + 11, y + h + peak * .9, v)
    n = max(1, int(w // 34))
    for floor in range(int(h // 58)):
        for i in range(n):
            a = x + (i + .5) * w / n
            b = y + h - 44 - floor * 56
            k.rect(a - 6, b, a + 6, b + 20, v - .10)
            k.disc(a, b + 20, 6, v - .10)
            k.rect(a - 9, b - 4, a + 9, b, v + .09)
    k.drips(x - 6, x + w + 6, y + h + 2, 34, v + .11, seed=seed, step=9)


# 3. Rumah-rumah di sekitar alun-alun, dengan warga yang membeku menatap ke atas.
k = Kanvas(W, H, False)
for i, (x, w, h) in enumerate(((-30, 110, 150), (92, 84, 96), (190, 120, 128), (322, 78, 70), (412, 96, 98), (520, 70, 44), (812, 74, 50), (900, 110, 92), (1022, 90, 128), (1124, 124, 100), (1260, 170, 170))):
    a, b = at(x, 640)
    house(k, a - 64 if x < 0 else a, b, w, h, .17, 40 + i)
a, b = at(0, 640)
k.poly([(0, 0), (0, b + 6), (W * .42, b - 10), (W * .62, b - 10), (W, b + 10), (W, 0)], .16, .10)
for i, (x, pose) in enumerate(((556, "up"), (604, "reach"), (640, "stand"), (716, "up"), (752, "kneel"), (790, "reach"), (848, "up"))):
    a, b = at(x, 648)
    k.figure(a, b, 34 + (i * 5 % 9), .07, pose, 1 if x < 690 else -1)
k.rim(.09, 2, 2)
k.haze(lambda t: (.34, .55 * max(0, 1 - abs(t - .22) / .3)))
k.save(DST / "judul_3.png", WARNA)

# 4. Tanah depan yang gelap, dan batu tempat Kindler duduk. Titik tepinya mengikuti pose di kindler_judul.py.
k = Kanvas(W, H, False)
wobble = np.random.default_rng(3).uniform(-7, 7, 60)
ground = [(x, at(0, 676)[1] + wobble[i] + 10 * math.sin(i * .7)) for i, x in enumerate(range(-20, W + 40, 48))]
k.poly([(-20, 0)] + ground + [(W + 40, 0)], .035)
seat = at(0, 592)[1]
rock = [(886, 0), (908, 60), (892, 90), (922, seat - 74), (908, seat - 34), (922, seat - 6), (936, seat), (1030, seat + 3), (1130, seat - 2), (1250, seat + 5), (W, seat + 12), (W, 0)]
k.poly([at(x, 0)[0:1] + (y,) if x < W else (x, y) for x, y in rock], lambda x, y: .09 + .30 * np.clip((y - seat + 46) / 50, 0, 1) ** 2 + .05 * (np.mod(y + 9 * np.sin(x / 23), 34) < 3))
for i in range(9):  # retakan
    x = 980 + i * 47
    k.path([(x, seat - 14 - i % 3 * 20, 1.2), (x + 12, seat - 44 - i % 3 * 20, 1), (x + 4, seat - 78 - i % 3 * 20, .8)], .03)
k.drips(980, W, seat + 4, 50, .30, seed=77, step=26)
k.rim(.16, 2, 2)
k.save(DST / "judul_4.png", WARNA)

# 5. Bingkai paling dekat: lelehan dan rantai di atas kanan. Bergerak paling jauh.
k = Kanvas(W, H, False)
k.poly([(W, H), (W - 190, H), (W - 120, H - 60), (W - 84, H - 190), (W - 58, H - 300), (W - 70, H - 420), (W - 40, H - 560), (W, H - 600)], .03)
k.drips(W - 300, W, H + 6, 130, .035, seed=21, step=16)
k.chain(W - 236, H - 190, H, .06, 17)
k.rim(.05, 2, 2)
k.save(DST / "judul_5.png", WARNA)

# ---------- Tulisan WICKBOUND ----------
# Tiap huruf adalah poligon di kotak setinggi 120. Lubangnya di daftar kedua.
T = 30
HURUF = {
    "W": (112, [[(0, 120), (30, 120), (38, 44), (48, 78), (64, 78), (74, 44), (82, 120), (112, 120), (96, 0), (68, 0), (56, 36), (44, 0), (16, 0)]], []),
    "I": (34, [[(1, 0), (1, 96), (33, 96), (33, 0)]], []),
    "C": (86, [[(16, 0), (0, 16), (0, 104), (16, 120), (72, 120), (86, 106), (86, 78), (56, 78), (56, 92), (30, 92), (30, 28), (56, 28), (56, 42), (86, 42), (86, 14), (72, 0)]], []),
    "K": (92, [[(0, 0), (0, 120), (30, 120), (30, 76), (58, 120), (91, 120), (56, 63), (92, 0), (58, 0), (36, 40), (30, 32), (30, 0)]], []),
    "B": (88, [[(0, 0), (0, 120), (68, 120), (84, 106), (84, 74), (74, 62), (88, 50), (88, 14), (74, 0)]], [[(29, 73), (29, 95), (55, 95), (55, 73)], [(29, 25), (29, 50), (58, 50), (58, 25)]]),
    "O": (90, [[(16, 0), (0, 16), (0, 104), (16, 120), (74, 120), (90, 104), (90, 16), (74, 0)]], [[(30, 28), (30, 92), (60, 92), (60, 28)]]),
    "U": (88, [[(16, 0), (0, 16), (0, 120), (30, 120), (30, 28), (58, 28), (58, 120), (88, 120), (88, 16), (72, 0)]], []),
    "N": (92, [[(0, 0), (0, 120), (28, 120), (62, 58), (62, 120), (92, 120), (92, 0), (64, 0), (30, 62), (30, 0)]], []),
    "D": (90, [[(0, 0), (0, 120), (66, 120), (90, 98), (90, 22), (66, 0)]], [[(30, 28), (30, 92), (52, 92), (60, 84), (60, 36), (52, 28)]]),
}
LW, LH, X0, Y0 = 900, 232, 24, 62


def grow(mask, r):
    out = mask.copy()
    for dx in range(-r, r + 1):
        for dy in range(-r, r + 1):
            if dx * dx + dy * dy <= r * r + 1:
                out |= np.roll(np.roll(mask, dx, 1), dy, 0)
    return out


letters, candle, drip = Kanvas(LW, LH, False), Kanvas(LW, LH, False), Kanvas(LW, LH, False)
x = X0
rng = np.random.default_rng(12)
for char in "WICKBOUND":
    width, solids, holes = HURUF[char]
    one = Kanvas(LW, LH, False)
    for s in solids:
        one.poly([(x + a, Y0 + b) for a, b in s], .5)
    for s in holes:
        hole = Kanvas(LW, LH, False)
        hole.poly([(x + a, Y0 + b) for a, b in s], .5)
        one.cut(hole)
    (candle if char == "I" else letters).a |= one.a
    if char == "I":
        wick = (x + 17, Y0 + 96)
    for _ in range(3 if char != "I" else 1):  # lelehan di kaki huruf
        px = x + rng.uniform(6, width - 6)
        n = rng.uniform(8, 26)
        if one.a[LH - 1 - (Y0 + 2), int(px)]:
            drip.limb((px, Y0 + 4, 5), (px, Y0 - n, 2.4), .5)
            drip.disc(px, Y0 - n, 3.4, .5)
    x += width + 9
print("LEBAR", x - 9 + 14, "SUMBU", wick)

body = letters.a | candle.a
candle.limb((wick[0], wick[1], 2.5), (wick[0] + 1, wick[1] + 15, 2), .5)
yy, xx = np.mgrid[0:LH, 0:LW]
up = LH - 1 - yy
grain = noise(LW, LH, 26, 2, False) * .5 + noise(LW, LH, 9, 3, False) * .5
tile = np.tile(np.array([[0, 2], [3, 1]]) / 4 - .4, (LH // 2 + 1, LW // 2 + 1))[:LH, :LW]


def colour(value, codes):
    table = np.array([rgb(c) for c in codes], np.uint8)
    return table[np.clip(np.floor(value * len(codes) + tile * .9), 0, len(codes) - 1).astype(int)]


out = np.zeros((LH, LW, 4), np.uint8)
def paint(mask, value):
    out[mask, :3] = value[mask] if isinstance(value, np.ndarray) else value
    out[mask, 3] = 255


wax = grow(body | drip.a, 4)
rim = grow(wax | candle.a, 4)
shadow = np.zeros_like(rim)
for i in range(1, 15):  # bayangan tebal ke kanan bawah
    shadow |= np.roll(np.roll(rim, i, 1), i, 0)
paint(shadow, rgb("04060A"))
paint(rim, rgb("0B0F16"))
edge = np.clip((up - Y0 + 20) / 150, 0, 1) * .75 + (grain - .5) * .3 + .22
paint(wax, colour(edge, ["B98A5A", "DDB47C", "F3D9A0", "FFF3C4"]))
stone = np.clip((up - Y0) / 120, 0, 1) * .62 + (grain - .5) * .55 + .18
lit = letters.a & ~np.roll(np.roll(letters.a, 3, 0), 3, 1)
dark = letters.a & ~np.roll(np.roll(letters.a, -4, 0), -3, 1)
paint(letters.a, colour(stone + lit * .3 - dark * .3, ["141C27", "1E2936", "2C3A49", "3F5062", "586B7D", "7A8D9C"]))
# Lilin yang dituang dari atas huruf.
hang = 101 - 15 * np.abs(np.sin(np.arange(LW) / 9.5 + np.sin(np.arange(LW) / 31) * 2)) - 7 * np.sin(np.arange(LW) / 23)
poured = letters.a & (up - Y0 > hang[None])
paint(letters.a & np.roll(poured, 3, 0) & ~poured, rgb("0F1620"))
paint(poured, colour(np.clip((up - Y0 - 74) / 46, 0, 1) * .7 + (grain - .5) * .3 + .2, ["C99A66", "E8C58C", "FBE3AE", "FFF3C4"]))
flesh = np.clip((up - Y0) / 96, 0, 1) * .75 + (grain - .5) * .15 + (np.roll(~candle.a, 5, 1) & candle.a) * .2 + .05
paint(candle.a, colour(flesh, ["8E3F1C", "C2602A", "E58A3C", "F8B45E", "FFDf98".upper()]))
paint(candle.a & (up >= wick[1] + 1), rgb("2A1C1A"))
write_png(DST / "judul_tulisan.png", out)


# ---------- Api di kepala Kindler dan di huruf I ----------
# Bentuk tetes yang bergoyang. Kernya putih, tepinya jingga tua.
FW, FH, FRAMES = 72, 112, 8
for frame in range(FRAMES):
    phase = frame / FRAMES * math.tau
    yy, xx = np.mgrid[0:FH, 0:FW]
    t = (FH - 1 - yy) / FH                       # 0 di pangkal, 1 di ujung
    sway = (np.sin(t * 5 - phase) * 7 + np.sin(t * 9 - 2 * phase) * 3) * t ** 1.3
    tall = 1 + .07 * math.sin(phase * 2)
    width = 25 * np.clip(t * 7, 0, 1) ** .6 * np.clip(1 - t / (.94 * tall), 0, 1) ** .72
    away = np.abs(xx - FW / 2 - sway) / np.maximum(width, .01)
    heat = 1 - away - t * .30
    out = np.zeros((FH, FW, 4), np.uint8)
    for level, code in ((0, "A8401A"), (.13, "D9661F"), (.27, "F28C28"), (.42, "FBB848"), (.56, "FFE08A"), (.70, "FFF7DA")):
        paint_here = (away < 1) & (heat > level - .30 * t)
        out[paint_here, :3] = rgb(code)
        out[paint_here, 3] = 255
    write_png(DST / f"judul_api_{frame + 1}.png", out)

# ---------- Bilah menu ----------
# Putih, diwarnai di Unity. Tepi kanannya seperti lilin yang meleleh; garis atasnya sedikit lebih terang.
bar = np.zeros((48, 64, 4), np.uint8)
yy, xx = np.mgrid[0:48, 0:64]
right = 50 + 5 * np.sin(yy / 5.2) + 4 * np.sin(yy / 2.7 + 1) - np.abs(yy - 20) * .10
bar[xx < right] = (255, 255, 255, 255)
write_png(DST.parent.parent / "UI" / "menu_bilah.png", bar)

# Pengeras suara yang dicoret, untuk pemberitahuan efek suara mati.
speaker = ["......#......", ".....##..#..#", "....###...##.", "#######...##.", "#######..#..#", "#######......", "....###......", ".....##......", "......#......"]
icon = np.zeros((9, 13, 4), np.uint8)
for y, line in enumerate(speaker):
    for x, c in enumerate(line):
        if c == "#":
            icon[y, x] = rgb("FBD58A" if x < 8 else "E5703A") + [255]
write_png(DST.parent.parent / "UI" / "ikon_suara_mati.png", icon)
