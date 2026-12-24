"""Lapisan pembuka: lima adegan yang digambar sebagai siluet. python3 intro.py Assets/World/Intro

32 piksel per unit, layar 640x360. Setiap lapisan dilebihkan sedikit supaya bisa bergeser.
"""
import math
import sys
from pathlib import Path

import numpy as np

from kuas import BAYER, Kanvas, noise, ramp, write_png

DST = Path(sys.argv[1])
DST.mkdir(parents=True, exist_ok=True)
DINGIN = ramp("070A10", "141C28", "263344", "3E5063", "5E7083", "8595A6", steps=13)
API = ramp("2A1208", "7A2E0C", "D9731A", "F5A623", "FFE3A0", steps=9)
W, H = 704, 400
CX = W / 2
DX = CX - 128  # tetesnya jatuh di sini, tepat di atas tempat Kindler terbentuk


def field(w, h, size, seed):
    n = noise(w, h, size, seed)[::-1]
    return lambda x, y: n[y.astype(int).clip(0, h - 1), x.astype(int).clip(0, w - 1)] - 0.5


def glow(name, r, color, squash=1.0):
    """Cahaya bulat yang memudar dengan bintik, bukan gradasi halus."""
    w, h = 2 * r, round(2 * r * squash)
    y, x = np.mgrid[0:h, 0:w]
    d = np.hypot((x + .5 - r) / r, (y + .5 - h / 2) / (h / 2))
    tile = np.tile(BAYER, (h // 4 + 1, w // 4 + 1))[:h, :w]
    level = np.clip(np.round((1 - d).clip(0, 1) ** 1.6 * 5 + tile), 0, 5)
    out = np.zeros((h, w, 4), np.uint8)
    out[..., :3] = color
    out[..., 3] = level * 30
    write_png(DST / (name + ".png"), out)


# ---------- a) Matahari padam, menara dibangun
k = Kanvas(W, H, False)
n1, n2 = field(W, H, 60, 4), field(W, H, 18, 5)
k.rect(0, 0, W, H, lambda x, y: 0.66 - np.hypot(x - CX, (y - 285) * 1.1) / 640 + n1(x, y) * .18 + n2(x, y) * .05)
k.save(DST / "langit.png", DINGIN)

k = Kanvas(150, 150, False)  # matahari menyala
k.disc(75, 75, 60, lambda x, y: 1.0 - np.hypot(x - 75, y - 75) / 60 * .45)
k.save(DST / "matahari.png", API)
k = Kanvas(150, 150, False)  # yang tersisa: cincin redup dengan inti hitam
k.disc(75, 75, 60, 0.0)
k.disc(75, 75, 62, lambda x, y: .55 + .2 * (y - 75) / 60, inner=57)
k.save(DST / "matahari_mati.png", DINGIN)
glow("cahaya_api", 150, (0xF5, 0xA6, 0x23))
glow("cahaya_dingin", 150, (0x5E, 0x70, 0x80))


def roofs(name, seed, low, high, tone, windows):
    """Kota di kaki menara: atap runcing, cerobong, dan jendela."""
    rng = np.random.default_rng(seed)
    k, lit = Kanvas(W, 150, False), Kanvas(W, 150, False)
    x = -10
    while x < W:
        w, h = rng.integers(26, 58), rng.integers(low, high)
        k.rect(x, 0, x + w, h, tone)
        k.poly([(x - 4, h), (x + w + 4, h), (x + w / 2, h + w * rng.uniform(.35, .8))], tone - .03)
        if rng.random() < .5:
            k.rect(x + w * .7, h, x + w * .7 + 6, h + w * .6, tone)
        for _ in range(windows):
            wx, wy = x + rng.uniform(6, w - 8), rng.uniform(8, max(10, h - 10))
            k.rect(wx, wy, wx + 4, wy + 7, .02)
            if rng.random() < .75:
                lit.rect(wx, wy, wx + 4, wy + 7, .7)
        x += w - 4
    k.rim(.10)
    k.haze(lambda t: (.0, .5 * (1 - t) ** 2))
    k.save(DST / f"{name}.png", DINGIN)
    if windows:
        lit.save(DST / f"{name}_jendela.png", API)


roofs("kota_jauh", 7, 30, 74, .30, 0)
roofs("kota_dekat", 8, 26, 60, .13, 2)

# Menara dalam enam ruas. Tiap ruas dan baris jendelanya digambar terpisah.
RUAS = [(62, 92, 74), (50, 74, 62), (42, 60, 52), (32, 48, 46), (22, 38, 40), (15, 26, 34)]  # jari-jari atas, bawah, tinggi
for i, (top, base, h) in enumerate(RUAS):
    w = 2 * base + 24
    k, lit = Kanvas(w, h + 8, False), Kanvas(w, h + 8, False)
    c = w / 2
    k.poly([(c - base, 0), (c + base, 0), (c + top, h), (c - top, h)], lambda x, y: .24 - .12 * (x - c) / base)
    k.rect(c - top - 6, h - 6, c + top + 6, h, .30)
    k.drips(c - top - 4, c + top + 4, h - 5, 14, .26, seed=i, step=9)
    n = max(2, int(top / 9))
    for j in range(n):
        x = c + (j - (n - 1) / 2) * (top * 1.6 / n)
        for q in (k, lit):
            q.rect(x - 2.5, h * .28, x + 2.5, h * .28 + 13, .03 if q is k else .75)
            q.disc(x, h * .28 + 13, 2.5, .03 if q is k else .85)
    for j in range(9):  # tangga spiral yang melilit
        t = j / 8
        k.rect(c - base + 2 * base * t - 5, h * .08 + h * .55 * t, c - base + 2 * base * t + 5, h * .08 + h * .55 * t + 3, .33)
    k.rim(.10)
    k.save(DST / f"menara_{i}.png", DINGIN)
    lit.save(DST / f"menara_{i}_jendela.png", API)

k = Kanvas(64, 40, False)  # mangkuk api di puncak
k.poly([(14, 0), (50, 0), (60, 26), (4, 26)], .22)
k.rect(2, 24, 62, 29, .36)
k.rim(.12)
k.save(DST / "tungku.png", DINGIN)

# ---------- b) Mendaki: dinding menara dari dekat dengan jalan melingkar
HB = 620
k = Kanvas(W, HB, False)
k.bricks(0, 0, W, HB, .34, row=20, seed=3, contrast=.04, gap=.08)
nb = field(W, HB, 90, 9)
k.v += np.fromfunction(lambda r, c: nb(c, HB - 1 - r), (HB, W)) * .12
for i in range(6):  # relung gelap
    x, y = 70 + (i * 251) % 560, 60 + i * 96
    k.rect(x, y, x + 44, y + 62, .06)
    k.disc(x + 22, y + 62, 22, .06)
k.save(DST / "dinding.png", DINGIN)


def ramps(name, up, tone, thick):
    k = Kanvas(W + 60, 220, False)
    pts = [(0, 20), (W + 60, 20 + up)] if up > 0 else [(0, 20 - up), (W + 60, 20)]
    (x0, y0), (x1, y1) = pts
    n = 48
    for i in range(n):
        x = x0 + (x1 - x0) * i / n
        y = y0 + (y1 - y0) * i / n
        k.rect(x, y - thick, x + (x1 - x0) / n + 1, y, tone)
        k.rect(x, y - 3, x + (x1 - x0) / n + 1, y, tone + .16)
        if i % 6 == 3:
            k.limb((x, y - thick, 6), (x, y - thick - 26, 2), tone - .02)
    k.drips(0, W + 60, 24, 0, tone, seed=2, step=2000)
    k.rim(.08)
    k.save(DST / f"{name}.png", DINGIN)


ramps("jalan_naik", 120, .14, 22)
ramps("jalan_turun", -120, .14, 22)
k = Kanvas(28, 48, False)  # satu Kindler kecil, siluet
k.kindler(14, 0, 28, .05)
k.rim(.22)
k.save(DST / "pendaki.png", DINGIN)

# ---------- c) The Snuffer menutup tungku
k = Kanvas(300, 250, False)
bell = [(20, 0), (280, 0), (262, 30), (236, 90), (218, 150), (188, 196), (150, 214), (112, 196), (82, 150), (64, 90), (38, 30)]
k.poly(bell, lambda x, y: .16 - .10 * (x - 150) / 130 + n2(x, y) * .06)
k.rect(14, 0, 286, 12, .28)
for y in (44, 104, 160):
    r = 118 - y * .42
    k.rect(150 - r, y, 150 + r, y + 4, .27)
k.disc(150, 222, 16, .24, 8)
k.drips(20, 280, 3, 12, .2, seed=4, step=16)
k.rim(.12)
k.save(DST / "tudung.png", DINGIN)
k = Kanvas(120, 330, False)  # tongkatnya, menghilang ke atas
k.limb((60, 0, 7), (60, 330, 7), .20)
for y in range(20, 330, 44):
    k.rect(50, y, 70, y + 6, .3)
k.rim(.1)
k.save(DST / "tongkat.png", DINGIN)
k = Kanvas(W, H, False)  # siapa yang memegangnya: hanya bahu dan kepala bertudung di kabut
k.poly([(CX - 330, 0), (CX - 250, 150), (CX - 170, 240), (CX - 70, 290), (CX - 46, 350), (CX, 384), (CX + 46, 350), (CX + 70, 290), (CX + 170, 240), (CX + 250, 150), (CX + 330, 0)],
       lambda x, y: .30 - .12 * (1 - y / H) + n1(x, y) * .08)
k.disc(CX, 326, 24, .10, squash=1.25)
k.rim(.07)
k.save(DST / "sosok.png", DINGIN)

# ---------- d) Warga membeku, menatap ke atas
k = Kanvas(W, H, False)
k.rect(0, 0, W, H, lambda x, y: .26 + .42 * (y / H) ** 1.3 + n1(x, y) * .12)
k.save(DST / "langit_beku.png", DINGIN)
rng = np.random.default_rng(12)
for name, count, scale, tone, base in (("warga_jauh", 17, 40, .20, 34), ("warga_dekat", 8, 88, .09, 0)):
    k = Kanvas(W, 210, False)
    for i in range(count):
        x = (i + .5) * W / count + rng.uniform(-9, 9)
        s = scale * rng.uniform(.72, 1.12)
        k.figure(x, base - 6, s, tone, ("up", "reach", "up", "up", "kneel")[rng.integers(5)], rng.choice([-1, 1]))
    if base:
        k.rect(0, 0, W, base, tone - .02)
    k.rim(.20 if base else .26)
    k.save(DST / f"{name}.png", DINGIN)

# ---------- e) Setetes lilin hitam jatuh ke The Drip
HE = 1120
k = Kanvas(W, HE, False)
ne = field(W, HE, 70, 21)
for side in (-1, 1):  # dinding sumur yang menyempit lalu melebar
    edge = [(CX + side * (236 + 30 * math.sin(y / 97 + side) + 50 * max(0, (y - 700) / 420)), y) for y in range(0, HE + 20, 20)]
    k.poly(edge + [(CX + side * 420, HE + 20), (CX + side * 420, 0)], lambda x, y: .24 + ne(x, y) * .16)
    for y in range(90, HE, 130):
        x = CX + side * (256 + 30 * math.sin(y / 97 + side) + 50 * max(0, (y - 700) / 420))
        k.drips(min(x, x + side * 90), max(x, x + side * 90), y, 44, .36, seed=y + side, step=10)
k.rim(.09)
k.save(DST / "sumur.png", DINGIN)
k = Kanvas(W, HE, False)
k.rect(0, 0, W, HE, lambda x, y: .10 + ne(x, y) * .08 + .10 * (y / HE))
k.save(DST / "sumur_belakang.png", DINGIN)
k = Kanvas(W, 150, False)  # langit-langit lilin hitam tempat tetes itu menggantung
k.rect(0, 96, W, 150, .10)
k.drips(0, W, 100, 74, .11, seed=5, step=11)
k.path([(DX, 100, 16), (DX, 60, 8), (DX, 30, 3)], .16)
k.rim(.12)
k.save(DST / "langit_lilin.png", DINGIN)
k = Kanvas(W, 90, False)  # tepi bawah: The Drip terlihat di antara lelehannya
k.rect(0, 60, W, 90, .05)
k.drips(0, W, 62, 58, .05, seed=6, step=7)
k.save(DST / "tirai_bawah.png", DINGIN)
k = Kanvas(16, 26, False)  # tetesnya, dengan sumbu kecil
k.path([(8, 7, 5.5), (8, 13, 3.5), (8, 19, 1.4)], .10, .2)
k.limb((8, 19, .8), (8, 24, .6), .5)
k.rim(.35)
k.save(DST / "tetes_hitam.png", DINGIN)


# ---------- Kejadian singkat di ruangan 4, 6, 8, dan 9
LATAR = DST.parent / "Latar"
k = Kanvas(56, 160, False)  # cetakan berbentuk badan Kindler, digantung di rantai
k.chain(28, 74, 160, .42, 10)
k.poly([(8, 0), (48, 0), (52, 60), (40, 76), (16, 76), (4, 60)], .20)
k.poly([(12, 4), (44, 4), (47, 58), (38, 71), (18, 71), (9, 58)], .06)
k.kindler(28, 8, 42, .34)
k.rim(.16)
k.save(LATAR / "cetakan_naik.png", DINGIN)
k = Kanvas(112, 84, False)  # jendela besar: satu keluarga, dan ruang di antara mereka
k.rect(0, 0, 112, 84, .12)
k.rect(6, 6, 106, 78, .50)
for x in (39, 72):
    k.rect(x, 6, x + 3, 78, .12)
k.rect(6, 52, 106, 55, .12)
for x, s in ((20, 26), (34, 21), (82, 24), (95, 17)):
    k.figure(x, 6, s, .10, "up" if x == 82 else "stand", 1 if x < 56 else -1)
k.save(LATAR / "jendela_keluarga.png", API)
k = Kanvas(44, 64, False)
k.kindler(22, 0, 44, .06)
k.rim(.30)
k.save(LATAR / "kindler_bayang.png", DINGIN)
k = Kanvas(8, 8, False)  # kotak polos untuk tirai dan batang "lewati"
k.rect(0, 0, 8, 8, 1.0)
k.save(DST / "piksel.png", ["FFFFFF", "FFFFFF"])
k = Kanvas(3, 3, False)  # satu bintik abu
k.rect(0, 0, 2, 2, 1.0)
k.save(LATAR / "abu_bintik.png", ["FFFFFF", "FFFFFF"])
