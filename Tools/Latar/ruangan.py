"""Latar sepuluh ruangan The Wickwell, empat lapisan paralaks setiap ruangan, ditambah benda yang bergerak.

python3 ruangan.py Assets/World/Latar [nomor ruangan ...]
Lapisan 1 paling jauh dan menutup seluruh layar. Lapisan 2 sampai 4 makin dekat, dengan sela yang tembus pandang.
Setiap ruangan dibedakan lewat bentuk, terang-gelap, dan rona dinginnya. Oranye tidak dipakai di sini.
"""
import math
import sys
from pathlib import Path

import numpy as np

from kuas import Kanvas, noise, ramp

DST = Path(sys.argv[1])
ONLY = [int(a) for a in sys.argv[2:]]
W = 1280
VIEW = 11.25
SPEED = (0.12, 0.3, 0.5, 0.72)  # sama dengan yang dipasang di Unity

# Tinggi ruangan dalam unit, dan warna dari gelap ke terang.
ROOMS = {
    1: (18, ramp("05080A", "0A1416", "132426", "20383A", "355052", "4F6C6C")),
    2: (24, ramp("07070E", "10111D", "1C1E30", "2C3048", "434A66", "626B86")),
    3: (16, ramp("05080E", "0D1520", "18263A", "283C56", "405A78", "64809C")),
    4: (21, ramp("04090D", "08161D", "0F2832", "1B3E4A", "305B68", "4F7D88")),
    5: (24, ramp("0A070D", "17111D", "281F31", "3C3149", "574A66", "786A86")),
    6: (23, ramp("06080F", "0F1422", "1B2338", "2B3753", "435075", "66789E")),
    7: (46, ramp("07080A", "101317", "1C2127", "2B323A", "434C56", "636E79")),
    8: (50, ramp("04040A", "0A0B16", "13152A", "1F2340", "32385C", "4A527C")),
    9: (16, ramp("060609", "0F0F15", "1B1B24", "2A2B36", "40424F", "5C5F6E")),
    10: (14, ramp("060A12", "0E1726", "1B2C44", "2F4968", "4D6E92", "7C9CBC")),
}


def height(room, layer):
    return round(32 * (VIEW + (ROOMS[room][0] - VIEW) * SPEED[layer - 1])) + 24


def kanvas(room, layer):
    h = height(room, layer)
    return Kanvas(W, h), h


def save(k, room, layer):
    k.save(DST / f"r{room}_{layer}.png", ROOMS[room][1])


def rng(seed):
    return np.random.default_rng(seed)


def sky(room, fn, cloud=60, amount=0.12):
    """Lapisan paling jauh: gradasi dan kabut. fn(x, t) dengan t tinggi 0..1."""
    k, h = kanvas(room, 1)
    n = noise(W, h, cloud, room) * 0.6 + noise(W, h, cloud / 3, room + 50) * 0.4
    k.rect(0, 0, W, h, lambda x, y: fn(x, y / h) + (n[::-1][np.clip(y.astype(int), 0, h - 1), x.astype(int) % W] - 0.5) * amount * 2)
    return k, h


def arch_hole(cx, y0, w, h):
    """Lubang berbentuk lengkung."""
    hole = Kanvas(W, 2000)
    hole.rect(cx - w, y0, cx + w, y0 + h - w, 1)
    hole.disc(cx, y0 + h - w, w, 1)
    return hole


def punch(k, cx, y0, w, h):
    """Melubangi dinding dengan lengkung, dan memberi bibir terang."""
    k.disc(cx, y0 + h - w, w + 5, 0.34)
    k.rect(cx - w - 5, y0, cx + w + 5, y0 + h - w, 0.34)
    hole = Kanvas(W, k.h)
    hole.rect(cx - w, y0, cx + w, y0 + h - w, 1)
    hole.disc(cx, y0 + h - w, w, 1)
    k.cut(hole)


def tally(k, x, y, count, v=0.36):
    """Goresan hitungan di batu: empat garis, lalu satu melintang."""
    for i in range(count):
        g, s = divmod(i, 5)
        gx = x + g * 30
        if s < 4:
            k.limb((gx + s * 5, y, 0.8), (gx + s * 5 + 1, y + 13, 0.6), v, 0)
        else:
            k.limb((gx - 3, y + 3, 0.8), (gx + 19, y + 10, 0.6), v, 0)


# 1. The Drip: gua akar, dengan tetesan lilin beku.
def room1():
    k, h = sky(1, lambda x, t: 0.16 + 0.26 * np.exp(-((t - 0.45) / 0.28) ** 2))
    save(k, 1, 1)

    def root(k, x, y, length, r, v, seed, down=True):
        g = rng(seed)
        a = -math.pi / 2 if down else math.pi / 2
        px, py = x, y
        for i in range(int(length / 14)):
            a += g.uniform(-0.45, 0.45)
            a += ((-math.pi / 2 if down else math.pi / 2) - a) * 0.3
            nx, ny, nr = px + math.cos(a) * 14, py + math.sin(a) * 14, max(1, r * (1 - (i + 1) * 14 / length))
            k.limb((px, py, r * (1 - i * 14 / length)), (nx, ny, nr), v)
            if g.random() < 0.3 and nr > 2.5:
                root(k, nx, ny, length * 0.4, nr * 0.6, v, int(g.integers(1e6)), down)
            px, py = nx, ny

    k, h = kanvas(1, 2)
    g = rng(1)
    for i in range(11):
        x = i * W / 11 + g.uniform(-30, 30)
        k.poly([(x - 60, h), (x + 60, h), (x + 18, h - g.uniform(60, 130)), (x - 10, h - g.uniform(90, 190))], 0.30)
        root(k, x, h - 40, g.uniform(120, 260), g.uniform(7, 13), 0.31, i)
    for i in range(9):
        x = i * W / 9 + g.uniform(-40, 40)
        t = g.uniform(50, 130)
        k.poly([(x - 70, 0), (x + 70, 0), (x + 12, t), (x - 14, t * 0.9)], 0.27)
    k.drips(0, W, h - 6, 120, 0.36, seed=2, step=15)
    k.rim(0.05)
    k.haze(lambda t: (0.36, 0.45 * (1 - t)))
    save(k, 1, 2)

    k, h = kanvas(1, 3)
    for i in range(6):  # tiang lilin dari lantai ke langit
        x = i * W / 6 + g.uniform(-50, 50)
        r = g.uniform(16, 30)
        n = int(h / 20) + 1
        for j in range(n):
            y = j * 20
            pinch = 0.45 + 0.55 * abs(y / h - 0.5) * 2
            k.limb((x + 5 * math.sin(j * 0.7 + i), y, r * pinch), (x + 5 * math.sin((j + 1) * 0.7 + i), y + 20, r * (0.45 + 0.55 * abs((y + 20) / h - 0.5) * 2)), 0.20, 0.05)
        k.drips(x - r, x + r, h * 0.62, 70, 0.27, seed=i, step=8)
    for i in range(7):
        root(k, i * W / 7 + 90, h, g.uniform(130, 230), 11, 0.18, 40 + i)
    tally(k, 610, 150, 2)
    tally(k, 1190, 140, 2)
    k.rim(0.06)
    k.grain(0.03)
    save(k, 1, 3)

    k, h = kanvas(1, 4)
    for i in range(8):
        root(k, i * W / 8 + g.uniform(-40, 40), h + 8, g.uniform(90, 200), 14, 0.07, 70 + i)
        x = i * W / 8 + 60 + g.uniform(-40, 40)
        t = g.uniform(30, 80)
        k.poly([(x - 60, 0), (x + 60, 0), (x + 30, t * 0.7), (x, t), (x - 34, t * 0.6)], 0.08)
    k.rim(0.05)
    save(k, 1, 4)


# 2. Effigy Stair: tangga spiral raksasa penuh warga yang membeku.
def room2():
    k, h = sky(2, lambda x, t: 0.12 + 0.32 * t ** 1.4)
    save(k, 2, 1)

    def spiral(k, cx, r, pitch, v, size, seed, dark):
        """Tangga yang membelit sebuah poros. Bagian depannya terang, bagian belakangnya gelap."""
        g = rng(seed)
        core = r * 0.42
        steps = 34
        for back in (True, False):
            if not back:
                k.rect(cx - core, 0, cx + core, k.h, lambda x, y: v - 0.03 + 0.05 * (cx - x) / core - ((y % 30) < 1.5) * 0.05)
            for i in range(int(k.h / pitch * steps) + steps):
                a = i / steps * 2 * math.pi
                if (math.sin(a) > 0) != back:
                    continue
                x, y = cx + math.cos(a) * r, i * pitch / steps - pitch * 0.3
                w = r * 2 * math.pi / steps * max(abs(math.sin(a)), 0.25) * 0.75
                tone = v - 0.10 if back else v + 0.08
                k.rect(x - w, y - 9 * size, x + w, y - 3 * size, tone - 0.07)
                k.rect(x - w, y - 3 * size, x + w, y, tone + 0.04)
                if not back and i % 3 == 0 and g.random() < 0.8:
                    k.figure(x, y, 25 * size * g.uniform(0.85, 1.1), dark, ("up", "stand", "reach", "up")[int(g.integers(4))], 1 if g.random() < 0.5 else -1)

    k, h = kanvas(2, 2)
    spiral(k, 320, 130, 190, 0.31, 0.9, 5, 0.18)
    spiral(k, 960, 110, 170, 0.29, 0.8, 6, 0.18)
    k.rim(0.04)
    k.haze(lambda t: (0.33, 0.5 * (1 - t)))
    save(k, 2, 2)

    k, h = kanvas(2, 3)
    spiral(k, 640, 230, 330, 0.17, 1.7, 7, 0.06)
    for x in (120, 1160):
        k.rect(x - 34, 0, x + 34, h, lambda px, y: 0.14 + ((y % 44) > 40) * 0.05 - ((y % 44) < 2) * 0.04)
        k.rect(x - 44, h - 60, x + 44, h - 40, 0.2)
    tally(k, 98, 190, 7)
    tally(k, 1138, 170, 7)
    k.rim(0.06)
    k.grain(0.025)
    save(k, 2, 3)

    k, h = kanvas(2, 4)
    g = rng(9)
    for i in range(9):
        x = i * W / 9 + g.uniform(-40, 40)
        k.figure(x, -14, 62 * g.uniform(0.9, 1.15), 0.05, ("up", "reach", "stand", "up")[i % 4], 1 if i % 2 else -1)
    for x in (300, 830):
        k.chain(x, h - 170, h, 0.09, 12)
    k.rim(0.07)
    save(k, 2, 4)


# 3. Cold Brazier: kubah batu dengan jendela besar yang pecah.
def room3():
    k, h = sky(3, lambda x, t: 0.30 + 0.24 * t)
    k.disc(420, h * 0.74, 34, 0.86)
    k.disc(420, h * 0.74, 28, 0.5)
    save(k, 3, 1)

    k, h = kanvas(3, 2)  # atap kota di luar jendela
    g = rng(3)
    x = 0
    while x < W:
        w = g.uniform(40, 90)
        t = g.uniform(60, 180)
        k.rect(x, 0, x + w, t, 0.24)
        k.poly([(x - 6, t), (x + w + 6, t), (x + w / 2, t + g.uniform(20, 60))], 0.22)
        x += w * 0.9
    k.rim(0.08)
    k.haze(lambda t: (0.42, 0.5 * (1 - t)))
    save(k, 3, 2)

    k, h = kanvas(3, 3)
    k.bricks(0, 0, W, h, 0.19, row=18, seed=3, contrast=0.04, gap=0.06)
    for i in range(3):
        cx = W * (i + 0.5) / 3
        for dx, w, t in ((-108, 34, 0.62), (0, 46, 0.8), (108, 34, 0.62)):
            punch(k, cx + dx, 74, w, h * t)
        for dx, w, t in ((-108, 34, 0.62), (0, 46, 0.8), (108, 34, 0.62)):  # kerangka dan sisa kaca
            top = 74 + h * t
            k.rect(cx + dx - 1.5, 74, cx + dx + 1.5, top - 6, 0.13)
            for y in range(110, int(top - w), 44):
                k.rect(cx + dx - w, y, cx + dx + w, y + 2.5, 0.13)
            for j in range(7):
                sx, sy = cx + dx + g.uniform(-w, w), g.uniform(80, top - w)
                k.poly([(sx, sy), (sx + g.uniform(8, 20), sy + g.uniform(-6, 12)), (sx + g.uniform(-6, 8), sy + g.uniform(10, 26))], 0.46)
        x = W * i / 3  # rusuk kubah
        k.limb((x, 0, 15), (x, h * 0.5, 13), 0.27)
        for side in (-1, 1):
            k.path([(x, h * 0.5, 13), (x + side * 50, h * 0.78, 11), (x + side * 150, h + 10, 9)], 0.27)
    tally(k, 196, 92, 12)
    k.rim(0.05)
    k.haze(lambda t: (0.12, 0.6 * (1 - t) ** 2))
    save(k, 3, 3)

    k, h = kanvas(3, 4)
    for x in (40, 660):
        k.rect(x - 26, 0, x + 26, h, lambda px, y: 0.08 + 0.05 * (x - px) / 26)
        k.rect(x - 38, 0, x + 38, 34, 0.12)
        k.rect(x - 36, h - 40, x + 36, h, 0.12)
        k.drips(x - 36, x + 36, h - 40, 60, 0.15, seed=int(x), step=7)
    k.rim(0.06)
    save(k, 3, 4)


# 4. Tallow Canal: lengkungan jembatan bertingkat di atas air gelap.
def room4():
    k, h = sky(4, lambda x, t: 0.36 - 0.20 * np.abs(t - 0.4))
    save(k, 4, 1)

    def bridge(k, y, thick, span, rise, v, pier, seed=0):
        n = round(W / span)
        step = W / n
        k.rect(0, y, W, y + thick, lambda x, yy: v + ((yy - y) > thick - 3) * 0.10 - (np.mod(x, 24) < 1.5) * 0.05)
        for i in range(n):
            cx = i * step
            k.rect(cx - pier, 0, cx + pier, y, v - 0.02)
            for s in range(18):  # lengkung
                a0, a1 = math.pi * s / 18, math.pi * (s + 1) / 18
                r = step / 2 - pier * 0.4
                mx = cx + step / 2
                k.poly([(mx + math.cos(a0) * r, y - rise + math.sin(a0) * rise), (mx + math.cos(a1) * r, y - rise + math.sin(a1) * rise), (mx + math.cos(a1) * r, y + 1), (mx + math.cos(a0) * r, y + 1)], v)

    k, h = kanvas(4, 2)
    bridge(k, h * 0.74, 16, 213, 70, 0.30, 12)
    bridge(k, h * 0.42, 14, 160, 46, 0.32, 9)
    g = rng(4)
    for i in range(26):
        k.figure(g.uniform(0, W), h * 0.74 + 16, 15, 0.22, "stand")
    k.rim(0.05)
    k.haze(lambda t: (0.38, 0.55 * (1 - t)))
    save(k, 4, 2)

    k, h = kanvas(4, 3)
    bridge(k, h * 0.60, 26, 427, 118, 0.17, 26)
    k.drips(0, W, h * 0.60, 46, 0.23, seed=4, step=13)
    for x in (213, 640, 1067):
        k.chain(x + 60, h * 0.60 - 90, h * 0.60, 0.13, 10)
        k.poly([(x + 48, h * 0.60 - 92), (x + 72, h * 0.60 - 92), (x + 66, h * 0.60 - 112), (x + 54, h * 0.60 - 112)], 0.12)
    tally(k, 404, 96, 18)
    k.rim(0.06)
    k.grain(0.025)
    k.haze(lambda t: (0.10, 0.6 * (1 - t) ** 2))
    save(k, 4, 3)

    k, h = kanvas(4, 4)
    for x in (90, 730):
        for dx in (0, 26, 60):
            k.limb((x + dx, 0, 7), (x + dx + 3, 90 + (dx * 7) % 50, 6), 0.09)
        k.rect(x - 14, 70, x + 80, 78, 0.11)
    k.drips(0, W, h + 2, 40, 0.07, seed=8, step=12)
    k.rim(0.05)
    save(k, 4, 4)


# 5. Moth Loft: hutan cetakan gantung berbentuk tubuh.
def mold(k, x, y, s, v, empty=False):
    """Cetakan setinggi badan, tergantung dari atas. Dadanya berongga menurut bentuk Kindler."""
    k.poly([(x - 13 * s, y), (x + 13 * s, y), (x + 17 * s, y + 26 * s), (x + 15 * s, y + 46 * s), (x + 13 * s, y + 66 * s), (x - 13 * s, y + 66 * s), (x - 15 * s, y + 46 * s), (x - 17 * s, y + 26 * s)], lambda px, py: v + 0.06 * (x - px) / (15 * s))
    k.kindler(x, y + 6 * s, 36 * s, v - 0.10 if not empty else v + 0.16)
    k.limb((x, y + 66 * s, 2.4 * s), (x, y + 72 * s, 1.6 * s), v + 0.05)


def room5():
    k, h = sky(5, lambda x, t: 0.14 + 0.30 * t)
    save(k, 5, 1)
    g = rng(5)
    for layer, count, s, v in ((2, 15, 0.8, 0.30), (3, 8, 1.5, 0.18)):
        k, h = kanvas(5, layer)
        for i in range(count):
            x = i * W / count + g.uniform(-18, 18)
            y = g.uniform(0.30, 0.72) * h
            k.chain(x, y + 70 * s, h + 10, v - 0.02, 7 * s)
            mold(k, x, y, s, v, layer == 3 and i == 4)
        for i in range(5):
            y = h - 26 - i % 2 * 10
            k.limb((i * W / 5, y, 7 * s), ((i + 1) * W / 5, h - 26 - (i + 1) % 2 * 10, 7 * s), v - 0.05)
        if layer == 3:
            for x in (330, 1010):
                k.rect(x - 22, 0, x + 22, h, lambda px, y: 0.13 + ((y % 60) > 55) * 0.05)
            tally(k, 312, 200, 24)
            tally(k, 992, 170, 24)
            k.grain(0.02)
        k.rim(0.06)
        if layer == 2:
            k.haze(lambda t: (0.32, 0.5 * (1 - t)))
        save(k, 5, layer)
    k, h = kanvas(5, 4)
    for x in (180, 520, 1100):
        y = h - g.uniform(130, 210)
        k.chain(x, y + 70 * 2.2, h, 0.08, 15)
        mold(k, x, y, 2.2, 0.08)
    for i in range(24):  # sarang benang ngengat di bawah
        x = g.uniform(0, W)
        k.limb((x, 0, 9), (x + g.uniform(-16, 16), g.uniform(16, 46), 3), 0.07)
    k.rim(0.05)
    save(k, 5, 4)


# 6. Candlemakers' Row: rumah bertingkat dan jemuran beku.
def room6():
    k, h = sky(6, lambda x, t: 0.16 + 0.22 * t)
    save(k, 6, 1)
    g = rng(6)

    def house(k, x, w, t, v, detail, shut=0.05):
        k.rect(x, 0, x + w, t, lambda px, y: v + 0.03 * (x + w / 2 - px) / w - ((y % 46) < 2) * 0.03)
        for y in range(46, int(t), 46):  # lantai yang menjorok
            k.rect(x - 4, y - 4, x + w + 4, y, v + 0.07)
        for bx in np.arange(x, x + w + 1, w / 3):
            k.rect(bx - 1.5, 0, bx + 1.5, t, v - 0.05)
        k.poly([(x - 12, t), (x + w + 12, t), (x + w * 0.62, t + w * 0.75), (x + w * 0.38, t + w * 0.75)], v - 0.03, 0.08)
        k.rect(x + w * 0.7, t, x + w * 0.7 + 11, t + w * 0.62, v - 0.02)
        for y in range(16, int(t) - 20, 46):
            for i in range(3):
                wx = x + w * (i + 0.5) / 3
                k.rect(wx - 6, y, wx + 6, y + 18, shut)
                if detail:
                    k.rect(wx - 0.7, y, wx + 0.7, y + 18, v + 0.02)
                    k.rect(wx - 8, y - 3, wx + 8, y, v + 0.09)

    k, h = kanvas(6, 2)
    x = 0
    while x < W - 40:
        w = min(g.uniform(66, 104), W - x)
        house(k, x, w, h * g.uniform(0.36, 0.68), 0.29, False, 0.2)
        x += w + 5
    k.rim(0.04)
    k.haze(lambda t: (0.34, 0.5 * (1 - t)))
    save(k, 6, 2)

    k, h = kanvas(6, 3)
    spots = []
    for i, (x, w, t) in enumerate(((20, 150, 0.60), (230, 128, 0.74), (430, 170, 0.52), (660, 140, 0.80), (860, 160, 0.58), (1080, 140, 0.70))):
        house(k, x, w, h * t, 0.17, True)
        spots.append((x, w, h * t))
        k.drips(x - 10, x + w + 10, h * t, 26, 0.25, seed=i, step=9)
    for i in range(len(spots) - 1):  # jemuran kaku di antara rumah
        a, b = spots[i], spots[i + 1]
        ax, ay, bx, by = a[0] + a[1], a[2] * 0.7, b[0], b[2] * 0.66
        k.limb((ax, ay, 1), (bx, by, 1), 0.24)
        for j in range(1, 4):
            cx, cy = ax + (bx - ax) * j / 4, ay + (by - ay) * j / 4
            k.poly([(cx - 9, cy), (cx + 9, cy), (cx + 12, cy - 24 - j * 3), (cx + 3, cy - 21), (cx - 5, cy - 27)], 0.22)
    tally(k, 1016, 90, 31)
    k.rim(0.06)
    k.grain(0.02)
    save(k, 6, 3)

    k, h = kanvas(6, 4)
    for x in (170, 610, 1010):  # tiang lampu mati dan kursi kosong
        k.limb((x, 0, 4), (x, 130, 3), 0.08)
        k.path([(x, 130, 3), (x + 14, 142, 2.4), (x + 26, 134, 2)], 0.08)
        k.poly([(x + 18, 112), (x + 34, 112), (x + 37, 132), (x + 15, 132)], 0.09)
        c = x + 90
        k.rect(c, 0, c + 4, 26, 0.08)
        k.rect(c + 20, 0, c + 24, 60, 0.08)
        k.rect(c, 24, c + 24, 29, 0.10)
    k.rim(0.07)
    save(k, 6, 4)


# 7. Ashfall Shaft: roda gigi, rantai besar, dan cahaya dingin dari atas.
def room7():
    k, h = sky(7, lambda x, t: 0.06 + 0.50 * t ** 2.2 + 0.10 * t * np.maximum(0, np.sin(x / W * 2 * math.pi * 5 + t * 3)) ** 6)
    save(k, 7, 1)
    g = rng(7)
    k, h = kanvas(7, 2)
    for i in range(10):
        k.gear(g.uniform(0, W), g.uniform(0, h), g.uniform(50, 110), int(g.integers(12, 20)), 0.27, g.uniform(0, 1))
    for i in range(6):
        x = i * W / 6 + 40
        k.rect(x - 7, 0, x + 7, h, lambda px, y: 0.24 + ((y % 90) > 84) * 0.08)
    k.rim(0.05)
    k.haze(lambda t: (0.14 + 0.4 * t, 0.4))
    save(k, 7, 2)
    k, h = kanvas(7, 3)
    for x in (80, 500, 720, 1140):
        k.rect(x - 30, 0, x + 30, h, lambda px, y, x=x: 0.15 + 0.04 * (x - px) / 30 + ((y % 110) > 100) * 0.06 - ((y % 110) < 3) * 0.05)
        for y in range(50, h, 110):
            for dx in (-22, 22):
                k.disc(x + dx, y, 3, 0.25)
    for y in range(120, h, 260):
        k.limb((80, y, 8), (500, y + 60, 8), 0.14)
        k.limb((720, y + 90, 8), (1140, y + 30, 8), 0.14)
    for x in (290, 930):
        k.chain(x, 0, h, 0.20, 26)
    tally(k, 56, 210, 40)
    tally(k, 700, 330, 40)
    k.rim(0.06)
    k.grain(0.03)
    save(k, 7, 3)
    k, h = kanvas(7, 4)
    for x, y in ((60, h * 0.25), (690, h * 0.55), (100, h * 0.86)):
        k.gear(x, y, 96, 16, 0.07, 0.2, 0.3)
    k.chain(640 + 330, 0, h, 0.08, 34)
    k.rim(0.05)
    save(k, 7, 4)


# 8. The Long Dark: tangga patah dan ribuan lilin mati, padam lapis demi lapis.
def room8():
    k, h = sky(8, lambda x, t: 0.20 + 0.34 * t + 0.10 * np.exp(-((np.mod(x, 640) - 320) / 60.0) ** 2) * t)
    save(k, 8, 1)
    g = rng(8)
    k, h = kanvas(8, 2)
    for i in range(16):  # tiang ramping seperti lilin raksasa
        x = i * W / 16 + g.uniform(-16, 16)
        t = h * g.uniform(0.45, 0.98)
        r = g.uniform(8, 20)
        k.rect(x - r, 0, x + r, t, lambda px, y, x=x, r=r: 0.32 + 0.06 * (x - px) / r)
        k.drips(x - r, x + r, t, 60, 0.38, seed=i, step=5)
        k.limb((x, t, 1.6), (x + 2, t + 12, 1), 0.2)
    k.rim(0.05)
    k.haze(lambda t: (0.2, 0.6 * (1 - t)))
    save(k, 8, 2)
    k, h = kanvas(8, 3)
    for i in range(7):
        x0, y0 = i * W / 7, (i * 0.37 % 1) * h
        for s in range(9):
            if s in (4, 5) and i % 2:
                continue  # patah
            x, y = x0 + s * 19, y0 + s * 13
            k.rect(x - 10, y - 13, x + 11, y, 0.15)
            k.rect(x - 10, y - 2.5, x + 11, y, 0.27)
            if s % 3 == 0:
                k.limb((x, y, 3.4), (x, y + 9 + s, 3), 0.23)
        k.limb((x0 - 12, y0 - 6, 8), (x0 - 12, y0 - 120, 5), 0.12)
    tally(k, 90, 260, 55)
    tally(k, 760, 520, 55)
    k.rim(0.07)
    save(k, 8, 3)
    k, h = kanvas(8, 4)
    for i in range(6):
        x = i * W / 6 + g.uniform(-30, 30)
        k.poly([(x - 34, h), (x + 34, h), (x + 7, h - g.uniform(80, 260)), (x - 9, h - g.uniform(60, 180))], 0.05)
        k.poly([(x + 60, 0), (x + 130, 0), (x + 100, g.uniform(60, 200))], 0.05)
    k.rim(0.05)
    save(k, 8, 4)


# 9. Hall of Kindlers: relung dengan ratusan lilin mati.
def room9():
    k, h = sky(9, lambda x, t: 0.12 + 0.12 * t, amount=0.05)
    k.bricks(0, 0, W, h, 0.14, row=22, seed=9, contrast=0.03, gap=0.05)
    k.haze(lambda t: (0.05, 0.5 * (1 - t)))
    save(k, 9, 1)
    g = rng(10)

    def candles(k, x0, x1, y, v, tall):
        x = x0
        while x < x1:
            t, r = g.uniform(4, tall), g.uniform(1.6, 3.4)
            k.rect(x - r, y, x + r, y + t, lambda px, yy, x=x, r=r: v + 0.07 * (x - px) / r)
            k.limb((x, y + t, 0.7), (x + 0.6, y + t + 3, 0.5), v - 0.12, 0)
            x += r * 2 + g.uniform(0.5, 4)

    k, h = kanvas(9, 2)
    for i in range(8):
        cx = W * (i + 0.5) / 8
        k.rect(cx - 52, 50, cx + 52, h * 0.62, 0.09)
        k.disc(cx, h * 0.62, 52, 0.09)
        for y in (62, 118, 174):
            k.rect(cx - 50, y - 5, cx + 50, y, 0.24)
            candles(k, cx - 46, cx + 46, y, 0.31, 26)
    k.rim(0.05)
    save(k, 9, 2)
    k, h = kanvas(9, 3)
    k.bricks(0, 0, W, h, 0.17, row=20, seed=19, contrast=0.035, gap=0.05)
    for i in range(4):
        cx = W * (i + 0.5) / 4
        punch(k, cx, 40, 74, h * 0.76)
        k.rect(cx - 88, 30, cx + 88, 42, 0.31)
        if i < 3:  # patung para Kindler. Relung terakhir kosong.
            k.kindler(cx, 42, 104, 0.26, 1 if i % 2 else -1)
        candles(k, cx - 84, cx - 44, 42, 0.36, 24)
        candles(k, cx + 44, cx + 84, 42, 0.36, 24)
        k.rect(cx - 40, 8, cx + 40, 26, 0.26)  # papan nama yang dicoret
        k.limb((cx - 34, 12, 1.2), (cx + 34, 22, 1.2), 0.10, 0)
        k.limb((cx - 30, 22, 1), (cx + 30, 13, 1), 0.10, 0)
    k.rim(0.05)
    save(k, 9, 3)
    k, h = kanvas(9, 4)
    for x in (0, 640):
        k.rect(x - 24, 0, x + 24, h, lambda px, y, x=x: 0.08 + 0.04 * (x - px) / 24)
        k.rect(x - 36, 0, x + 36, 26, 0.12)
        k.rect(x - 34, h - 34, x + 34, h, 0.12)
    candles(k, 60, 240, 0, 0.13, 44)
    candles(k, 700, 900, 0, 0.13, 44)
    k.rim(0.05)
    save(k, 9, 4)


# 10. Beacon Crest: langit terbuka, matahari mati, dan seluruh kota di bawah.
def room10():
    k, h = sky(10, lambda x, t: 0.52 - 0.40 * t, cloud=90, amount=0.10)
    cx, cy = 640, h * 0.66
    yy = lambda x, y: np.hypot(x - cx, y - cy)
    k.stamp(cx - 200, cy - 200, cx + 200, cy + 200, lambda x, y: ((yy(x, y) < 74) & (yy(x, y) > 0), 0.10 + 0.55 * np.exp(-((yy(x, y) - 70) / 5.0) ** 2)))
    k.stamp(cx - 200, cy - 200, cx + 200, cy + 200, lambda x, y: ((yy(x, y) >= 74) & (yy(x, y) < 78), 0.62))
    save(k, 10, 1)
    g = rng(11)
    k, h = kanvas(10, 2)
    for i in range(7):  # awan tipis
        x, y = g.uniform(0, W), g.uniform(0.35, 0.8) * h
        for j in range(5):
            k.disc(x + j * 34, y + g.uniform(-5, 5), g.uniform(16, 34), 0.30, squash=0.18)
    x = 0
    while x < W:  # kota jauh di bawah
        w, t = g.uniform(8, 26), g.uniform(24, 84)
        k.rect(x, 0, x + w, t, 0.24)
        k.poly([(x - 2, t), (x + w + 2, t), (x + w / 2, t + g.uniform(8, 26))], 0.22)
        x += w
    k.rim(0.07)
    k.haze(lambda t: (0.46, 0.55 * (1 - t)))
    save(k, 10, 2)
    k, h = kanvas(10, 3)
    x = 0
    while x < W:
        w, t = g.uniform(30, 64), g.uniform(16, 78)
        k.rect(x, 0, x + w, t, 0.14)
        k.poly([(x - 5, t), (x + w + 5, t), (x + w / 2, t + g.uniform(18, 48))], 0.12, 0.10)
        x += w * 1.05
    k.rim(0.06)
    save(k, 10, 3)
    k, h = kanvas(10, 4)
    for i in range(4):  # menara pagar batu yang patah
        x = i * W / 4 + 60
        t = (150, 96, 190, 120)[i]
        k.bricks(x - 26, 0, x + 26, t, 0.12, row=15, seed=i, contrast=0.03, gap=0.04)
        k.poly([(x - 30, t), (x + 30, t), (x + 18, t + 22), (x + 4, t + 8), (x - 12, t + 28)], 0.12)
    k.rect(0, 0, W, 40, lambda x, y: 0.10 + (y > 36) * 0.08)
    k.rim(0.07)
    save(k, 10, 4)


# Benda yang bergerak.
def movers():
    cold = ROOMS[1][1]
    k = Kanvas(6, 14, False)
    k.disc(3, 3.4, 2.4, 0.75)
    k.limb((3, 4, 2), (3, 12, 0.4), 0.7)
    k.save(DST / "tetes.png", cold)
    k = Kanvas(20, 8, False)
    for x, y in ((3, 3), (16, 4), (8, 6), (12, 5)):
        k.disc(x, y, 1, 0.8)
    k.rect(4, 0, 16, 1.5, 0.7)
    k.save(DST / "tetes_pecah.png", cold)
    k = Kanvas(2, 2, False)
    k.rect(0, 0, 2, 2, 0.8)
    k.save(DST / "abu.png", ROOMS[2][1])

    k = Kanvas(256, 256, False)  # kincir air
    k.gear(128, 128, 92, 12, 0.22, 0, 0.2)
    for i in range(12):
        a = i * math.pi / 6
        k.limb((128 + math.cos(a) * 20, 128 + math.sin(a) * 20, 4), (128 + math.cos(a) * 112, 128 + math.sin(a) * 112, 4), 0.24)
        px, py = 128 + math.cos(a) * 108, 128 + math.sin(a) * 108
        k.limb((px - math.sin(a) * 14, py + math.cos(a) * 14, 5), (px + math.sin(a) * 14, py - math.cos(a) * 14, 5), 0.30)
    k.rim(0.06)
    k.save(DST / "kincir.png", ROOMS[4][1])
    for name, r, teeth in (("roda_besar", 124, 18), ("roda_kecil", 70, 12)):
        k = Kanvas(r * 2 + 24, r * 2 + 24, False)
        k.gear(r + 12, r + 12, r, teeth, 0.24, 0, 0.3)
        k.rim(0.06)
        k.save(DST / f"{name}.png", ROOMS[7][1])
    k = Kanvas(72, 220, False)
    k.chain(36, 158, 220, 0.2, 11)
    mold(k, 36, 40, 1.7, 0.24)
    k.rim(0.06)
    k.save(DST / "cetakan_ayun.png", ROOMS[5][1])
    k = Kanvas(72, 220, False)
    k.chain(36, 158, 220, 0.2, 11)
    mold(k, 36, 40, 1.7, 0.24, True)
    k.rim(0.06)
    k.save(DST / "cetakan_kosong.png", ROOMS[5][1])

    k = Kanvas(4 * 192, 128, False)  # ngengat raksasa: empat kepak sayap, terlihat dari samping
    for f, lift in enumerate((52, 20, -26, 14)):
        x, y = f * 192 + 96, 62
        k.limb((x - 30, y - 6, 7), (x + 26, y + 4, 10), 0.13)
        k.disc(x + 36, y + 7, 8, 0.13)
        for s, v in ((0.8, 0.10), (1, 0.16)):
            k.poly([(x + 18, y + 4), (x + 30 * s, y + lift * s), (x - 24 * s, y + lift * 1.05 * s), (x - 66 * s, y + lift * 0.6 * s), (x - 48 * s, y + lift * 0.1), (x - 20, y - 2)], v, 0.07)
        k.path([(x + 40, y + 12, 1.4), (x + 56, y + 24, 1), (x + 66, y + 24, 1)], 0.14)
    k.rim(0.04)
    k.save(DST / "ngengat_4x192.png", ROOMS[5][1])

    k = Kanvas(4 * 16, 40, False)  # asap sumbu
    for f in range(4):
        for j in range(9):
            y = 3 + j * 4
            k.disc(f * 16 + 8 + math.sin(j * 0.9 + f * math.pi / 2) * (0.6 + j * 0.45), y, max(0.6, 1.8 - j * 0.12), 0.75 - j * 0.05)
    k.save(DST / "asap_4x16.png", ROOMS[9][1])

    # Lukisan di kubah Cold Brazier: para Kindler memanjat, satu per satu makin kecil apinya.
    k = Kanvas(640, 160, False)
    for i in range(9):
        x = 40 + i * 70
        k.kindler(x, 14 + i * 7, 52, 0.62)
        k.disc(x, 14 + i * 7 + 78, 9 - i * 0.85, 0.92, 0, 1.5)
        k.rect(x - 34, 6 + i * 7, x + 34, 11 + i * 7, 0.5)
    k.save(DST / "lukisan.png", ROOMS[3][1])

    # Air: permukaan yang berkilau dan badannya yang gelap. Bersambung kiri-kanan.
    k = Kanvas(256, 96)
    n = noise(256, 96, 22, 77)
    k.rect(0, 0, 256, 96, lambda x, y: 0.10 + 0.16 * (y / 96) ** 2 + (n[::-1][y.astype(int), x.astype(int) % 256] > 0.62) * 0.10 * (y / 96))
    k.rect(0, 92, 256, 94, 0.62)
    k.rect(0, 88, 256, 89, lambda x, y: 0.38 + 0.12 * np.sin(x / 256 * 2 * math.pi * 6))
    k.save(DST / "air.png", ROOMS[4][1])
    k = Kanvas(256, 64)
    k.drips(0, 256, 40, 1, 0.5, seed=3, step=9)
    k.rect(0, 0, 256, 40, 0.10)
    k.rim(0.3, 0, 1)
    k.save(DST / "gelap_tepi.png", ramp("030308", "0A0B16", "1F2340", "4A527C"))

    # Relung kosong di ujung Hall of Kindlers, seukuran Kindler.
    k = Kanvas(112, 160, False)
    k.rect(8, 0, 104, 100, 0.42)
    k.disc(56, 100, 48, 0.42)
    k.rect(18, 8, 94, 100, 0.06)
    k.disc(56, 100, 38, 0.06)
    k.rect(0, 0, 112, 8, 0.55)
    k.rim(0.08)
    k.save(DST / "relung_kosong.png", ROOMS[9][1])

    k = Kanvas(80, 100, False)  # gumpalan lilin yang menutup jalan di Candlemakers' Row
    k.poly([(6, 0), (74, 0), (70, 40), (64, 74), (54, 94), (28, 96), (16, 72), (9, 36)], 0.5, 0.12)
    k.drips(12, 68, 84, 60, 0.66, seed=5, step=9)
    k.rim(0.12)
    k.save(DST / "gumpal_lilin.png", ramp("1E2732", "3A4654", "5B6978", "7D8B9A", "9CA9B6"))

    k = Kanvas(10, 18, False)
    k.rect(0, 0, 10, 18, 0.9)
    k.rect(4, 0, 6, 18, 0.2)
    k.rect(0, 8, 10, 10, 0.2)
    k.save(DST / "jendela.png", ramp("5A2E10", "A85A18", "F5A02A", "FFD27A"))


PAINT = [room1, room2, room3, room4, room5, room6, room7, room8, room9, room10]
for number, paint in enumerate(PAINT, 1):
    if not ONLY or number in ONLY:
        paint()
if not ONLY or 0 in ONLY:
    movers()
