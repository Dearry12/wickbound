"""Menggambar api, bingkai UI, dan ikon tombol Wickbound sebagai pixel art, piksel demi piksel.

Cara pakai: python3 -I Tools/Arena/buat_ui.py Assets/World Assets/UI
Ditulis dengan bantuan AI (Claude).
"""
import math
import random
import struct
import sys
import zlib
from pathlib import Path

WORLD, UI = Path(sys.argv[1]), Path(sys.argv[2])
CORE, GOLD, EMBER, DEEP = "FFF3C4", "FBD58A", "F59A23", "B5451B"
INK, DARK, CLOTH, LIGHT = "120E14", "251D29", "3A2E3F", "4F4255"
COLD, TEXT = "6B7A8C", "C9CED6"


def hexa(code, alpha=255):
    return tuple(int(code[i:i + 2], 16) for i in (0, 2, 4)) + (alpha,)


class Canvas:
    def __init__(self, w, h):
        self.w, self.h, self.px = w, h, [[(0, 0, 0, 0)] * w for _ in range(h)]

    def dot(self, x, y, code, alpha=255):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = hexa(code, alpha)

    def box(self, x, y, w, h, code, alpha=255):
        for j in range(y, y + h):
            for i in range(x, x + w):
                self.dot(i, j, code, alpha)

    def art(self, x, y, rows, colors):
        for j, row in enumerate(rows):
            for i, c in enumerate(row):
                if c in colors:
                    self.dot(x + i, y + j, colors[c])

    def clear(self, x, y, w, h):
        for j in range(y, y + h):
            for i in range(x, x + w):
                self.px[j][i] = (0, 0, 0, 0)

    def save(self, path):
        raw = b"".join(b"\0" + bytes(v for p in row for v in p) for row in self.px)

        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
        path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))
        print(path.name, self.w, self.h)


# ---------- Api: 6 frame yang berulang tanpa putus ----------
def fire(name, w, h, frames=6, seed=1, tongues=3):
    r = random.Random(seed)
    waves = [(r.uniform(0.5, 1.6) * math.tau / w, r.choice([1, 2, 2, 3]), r.uniform(0, math.tau), r.uniform(0.5, 1)) for _ in range(6)]
    c = Canvas(w * frames, h)
    for f in range(frames):
        for y in range(h):
            up = 1 - (y + 0.5) / h  # 0 di dasar, 1 di ujung
            for x in range(w):
                side = (x + 0.5) / w * 2 - 1
                sway = 0.22 * up * math.sin(math.tau * (up * 1.1 - f / frames))
                wave = sum(a * math.sin(k * x + math.tau * n * (up * 1.3 - f / frames) + p) for k, n, p, a in waves) / 4
                lick = 0.14 * math.cos(math.pi * tongues * (side - sway)) * up
                edge = (1 - up) ** 0.75 * min(1, 0.62 + up * 3) - abs(side - sway) + wave * (0.12 + 0.4 * up) + lick
                heat = edge - 0.04
                code = CORE if heat > 0.55 else GOLD if heat > 0.38 else EMBER if heat > 0.16 else DEEP if heat > 0 else None
                if code:
                    c.dot(f * w + x, y, code)
    c.save(WORLD / f"{name}.png")


fire("api_tungku_6x20", 20, 26, seed=3)
fire("api_suar_6x26", 26, 36, seed=5)
fire("api_besar_6x60", 60, 84, seed=9, tongues=5)

# Jurang: makin ke bawah makin gelap, dengan pola titik supaya tetap terasa pixel art.
c = Canvas(32, 96)
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
for y in range(96):
    for x in range(32):
        if (y / 70) * 16 > BAYER[y % 4][x % 4]:
            c.dot(x, y, "0B0D11")
c.save(WORLD / "jurang.png")

# ---------- Segel lilin: utuh, retak, kosong ----------
SEAL = ["....oooo....", "..ooaaaaoo..", ".oabbbbbbao.", ".obbccccbbo.", "oabccddccbao", "oabcdccdcbao", "oabcdccdcbeo", "oabccddccbeo", ".obbccccbeo.", ".oebbbbbeeo.", "..ooeeeeoo..", "....oooo...."]
c = Canvas(36, 12)
c.art(0, 0, SEAL, {"o": INK, "a": GOLD, "b": EMBER, "c": "D9781C", "d": DEEP, "e": DEEP})
c.art(12, 0, SEAL, {"o": INK, "a": CORE, "b": GOLD, "c": EMBER, "d": DEEP, "e": DEEP})
for x, y in ((6, 1), (6, 2), (5, 3), (5, 4), (6, 5), (7, 6), (6, 7), (5, 8), (5, 9), (6, 10), (4, 5), (3, 6), (8, 7), (9, 8)):
    c.dot(12 + x, y, INK)
c.art(24, 0, SEAL, {"o": INK, "a": CLOTH, "b": DARK, "c": DARK, "d": CLOTH, "e": INK})
c.save(UI / "hud_segel_3x12.png")

# ---------- Bar Wick: lilin rebah di tatakan besi. Lubangnya 66 x 4 di (9, 5) ----------
c = Canvas(84, 16)
c.box(8, 3, 68, 8, INK)
c.box(9, 4, 66, 1, GOLD)
c.box(9, 9, 66, 1, EMBER)
c.box(75, 4, 1, 6, EMBER)
c.box(9, 5, 66, 4, DARK)
for x, n in ((14, 3), (15, 2), (27, 2), (40, 4), (41, 3), (58, 2), (66, 3), (67, 1)):
    c.box(x, 10, 1, n, EMBER)
    c.dot(x, 10 + n, DEEP)
c.art(0, 0, ["..iiii..", ".illlli.", ".iccccii", "iiciicii", "icccccii", "icddddci", "icddddci", "icddddci", "icccccii", "iiciicii", ".iccccii", ".iddddi.", "..iiii.."], {"i": INK, "l": LIGHT, "c": CLOTH, "d": DARK})
c.art(76, 4, ["i....", "iii..", "iiiii", "iii..", "i...."], {"i": INK})
c.dot(80, 6, DEEP)
c.save(UI / "hud_wick_bingkai.png")

# ---------- Bar The Snuffer: besi dan rantai. Lubangnya 240 x 4 di (12, 6) ----------
c = Canvas(264, 16)
c.box(11, 3, 242, 10, INK)
c.box(12, 4, 240, 1, LIGHT)
c.box(12, 5, 240, 1, CLOTH)
c.box(12, 10, 240, 1, CLOTH)
c.box(12, 11, 240, 1, DARK)
c.box(12, 6, 240, 4, DARK)
for x in range(20, 250, 32):
    c.box(x, 4, 2, 1, COLD)
BELL = ["....ii....", "...illi...", "...icci...", "..iclcci..", "..iclcci..", ".iclcccdi.", ".iclcccdi.", ".iclcccdi.", "iclccccddi", "iclccccddi", "iiiiiiiiii", ".iccccddi.", "..iiiiii.."]
for x in (1, 253):
    c.art(x, 1, BELL, {"i": INK, "l": LIGHT, "c": CLOTH, "d": DARK})
c.save(UI / "hud_boss_bingkai.png")

# ---------- Papan menu jeda ----------
W, H = 232, 148
c = Canvas(W, H)
c.box(2, 2, W - 4, H - 4, INK)
c.box(4, 4, W - 8, H - 8, LIGHT)
c.box(5, 5, W - 10, H - 10, CLOTH)
c.box(6, 6, W - 12, H - 12, INK)
c.box(7, 7, W - 14, H - 14, "17131A")
for x, y in ((0, 0), (W - 12, 0), (0, H - 12), (W - 12, H - 12)):
    c.box(x, y, 12, 12, INK)
    c.box(x + 1, y + 1, 10, 10, CLOTH)
    c.box(x + 1, y + 1, 10, 1, LIGHT)
    c.box(x + 4, y + 4, 4, 4, INK)
    c.box(x + 5, y + 5, 2, 2, COLD)
r = random.Random(4)
x = 16
while x < W - 18:
    n = r.choice([2, 3, 4, 6, 9])
    c.box(x, 6, 2, n, CLOTH)
    c.dot(x, 6 + n, LIGHT)
    x += r.choice([4, 7, 11, 19])
c.save(UI / "menu_papan.png")

# Bingkai penggeser volume, lubang 78 x 2 di (3, 3).
c = Canvas(84, 8)
c.box(1, 1, 82, 6, INK)
c.box(2, 2, 80, 4, LIGHT)
c.box(3, 3, 78, 2, INK)
c.box(0, 2, 2, 4, CLOTH)
c.box(82, 2, 2, 4, CLOTH)
c.save(UI / "menu_volume_bingkai.png")

# ---------- Ikon tombol dan petunjuk ----------
FONT = {}
for line in Path(__file__).with_name("huruf.txt").read_text().splitlines():
    parts = line.split()
    if parts:
        FONT[parts[0]] = parts[1:]


def write(c, x, y, text, code):
    for ch in text:
        if ch == " ":
            x += 4
            continue
        for j, row in enumerate(FONT[ch]):
            for i, on in enumerate(row):
                if on == "1":
                    c.dot(x + i, y + j, code)
        x += len(FONT[ch][0]) + 1
    return x


def key(c, x, w, text):
    c.box(x + 1, 0, w - 2, 16, INK)
    c.box(x, 1, w, 14, INK)
    c.box(x + 1, 1, w - 2, 11, TEXT)
    c.box(x + 1, 12, w - 2, 2, COLD)
    width = write(Canvas(1, 1), 0, 0, text, INK) - 1
    write(c, x + (w - width) // 2, 3, text, INK)


for name, text, w in (("e", "E", 15), ("j", "J", 15), ("k", "K", 15), ("l", "L", 15), ("i", "I", 15), ("r1", "R1", 19), ("r2", "R2", 19), ("spasi", "SPASI", 37)):
    c = Canvas(w, 16)
    key(c, 0, w, text)
    c.save(UI / f"tombol_{name}.png")
c = Canvas(32, 16)
key(c, 0, 15, "A")
key(c, 17, 15, "D")
c.save(UI / "tombol_ad.png")

# Controller: empat tombol, satu yang menyala. Berlaku untuk semua merek.
PAD = {"atas": (5, 0), "kiri": (0, 5), "kanan": (10, 5), "bawah": (5, 10)}
for name in PAD:
    c = Canvas(15, 16)
    for other, (x, y) in PAD.items():
        for j, row in enumerate([".ooo.", "ooooo", "ooooo", "ooooo", ".ooo."]):
            for i, o in enumerate(row):
                if o == "o":
                    c.dot(x + i, y + j, CORE if other == name else LIGHT)
    c.save(UI / f"tombol_{name}.png")

# Stik kiri dengan panah ke dua arah.
c = Canvas(25, 16)
c.art(5, 1, ["....ooooooo....", "..oocccccccoo..", ".occcoooooccco.", ".occooooooocco.", "occoollllloocco", "occolllllllocco", "occolllllllocco", "occolllllllocco", "occoollllloocco", ".occooooooocco.", ".occcoooooccco.", "..oocccccccoo..", "....ooooooo...."], {"o": INK, "c": COLD, "l": TEXT})
for x, step in ((0, 1), (24, -1)):
    for i in range(4):
        c.box(x + step * i, 7 - i, 1, 2 * i + 1, TEXT)
c.save(UI / "stik_kiri.png")

LABELS = (("nyalakan", "NYALAKAN"), ("istirahat", "ISTIRAHAT"), ("gerak", "GERAK"), ("lompat", "LOMPAT"), ("dash", "DASH"), ("strike", "STRIKE"),
          ("dash_jelaga", "DASH DARI DEKAT JELAGA"), ("strike_bara", "STRIKE SELAGI BARA MENYALA"),
          ("ember_throw", "EMBER THROW: LEMPAR BARA"), ("wildfire", "WILDFIRE: BAKAR SEMUA WICK"))
for name, text in LABELS:
    width = write(Canvas(1, 1), 0, 0, text, TEXT)
    c = Canvas(width + 1, 9)
    for dx in (0, 1, 2):
        for dy in (0, 1, 2):
            write(c, dx, dy, text, INK)
    write(c, 1, 1, text, TEXT)
    c.save(UI / f"petunjuk_{name}.png")

# ---------- Ikon kemampuan di HUD ----------
SKILL = {"o": INK, "d": DEEP, "e": EMBER, "g": GOLD, "c": CORE}
ICONS = {
    "ember_throw": ["................", "...........oo...", "..........odo...", ".........odeo...", "........odeedo..", "........oeegeo..", ".......odegggeo.", ".o.....oeggcgeo.", "oeo.o..oegccgeo.", ".o.oeo.oegccgeo.", "..o.o...oegcgo..", ".oeo.....oooo...", "..o.............", "................"],
    "wildfire": ["................", ".......oo.......", "......odo.......", "......oedo..o...", "..o..odeedoodo..", ".odo.oeegeodeo..", ".oedooegggeeedo.", "odeedeeggggegeo.", "oegeeegccggeggeo", "oeggeggcccgggceo", "oegcgcccccgccgeo", ".oegcccccccccgo.", "..oegggcccgggo..", "...oooooooooo..."]}
for name, rows in ICONS.items():
    c = Canvas(16, 14)
    c.art(0, 0, rows, SKILL)
    c.save(UI / f"ikon_{name}.png")

# ---------- Teks ukiran: warna batu, bukan putih (bahaya) dan bukan jingga (api) ----------
CARVED = "95A2B1"
CARVINGS = (("1", ["YANG NAIK MEMBAWA TERANG."]), ("2", ["YANG NAIK TIDAK PERLU BEKAL PULANG."]), ("3", ["LILINNYA DILEBUR LAGI.", "TIDAK ADA YANG TERBUANG."]))
for name, lines in CARVINGS:
    widths = [write(Canvas(1, 1), 0, 0, line, CARVED) - 1 for line in lines]
    c = Canvas(max(widths) + 2 + max(widths) % 2, 11 * len(lines) - 1)
    for dx, dy, code in [(x, y, INK) for x in (0, 1, 2) for y in (0, 1, 2)] + [(1, 1, CARVED)]:
        for i, line in enumerate(lines):
            write(c, (max(widths) - widths[i]) // 2 + dx, 11 * i + dy, line, code)
    c.save(UI / f"ukiran_{name}.png")

# Ukiran 4 digores tangan The Snuffer: huruf besar yang miring, naik turun, dan goresannya kebablasan.
r = random.Random(11)
strokes, x = set(), 4
for ch in "AKU TIDAK MAU.":
    if ch == " ":
        x += 9
        continue
    rows, drop, lean = FONT[ch], r.randint(-2, 2), r.choice((-1, 0, 1))
    for j, row in enumerate(rows):
        for i, on in enumerate(row):
            if on == "1":
                for a in range(2):
                    for b in range(2):
                        strokes.add((x + 2 * i + a + lean * (6 - j) // 4, 6 + 2 * j + b + drop))
                if j in (0, 6) and r.random() < 0.45:
                    for k in range(r.randint(2, 4)):
                        strokes.add((x + 2 * i + lean * k // 2, 6 + 2 * j + drop + (k + 1 if j else -k)))
    x += 2 * len(rows[0]) + r.choice((1, 2, 3))
c = Canvas(x + 4 + x % 2, 28)
for i, j in strokes:
    c.box(i - 1, j - 1, 3, 3, INK)
for i, j in strokes:
    c.dot(i, j, CARVED if r.random() > 0.12 else COLD)
c.save(UI / "ukiran_4.png")
