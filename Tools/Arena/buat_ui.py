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

# ---------- Papan menu: jeda, pengaturan, daftar tombol, dan pertanyaan ----------
for name, W, H in (("menu_papan", 232, 148), ("menu_papan_pengaturan", 232, 216), ("menu_papan_tombol", 400, 312), ("menu_papan_tanya", 288, 124)):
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
    c.save(UI / f"{name}.png")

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
for line in (UI.parent / "Resources" / "huruf.txt").read_text().splitlines():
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


# Tombol berhuruf: lebarnya mengikuti tulisannya.
KEYS = {"e": "E", "j": "J", "k": "K", "l": "L", "i": "I", "w": "W", "s": "S", "spasi": "SPACE", "esc": "ESC", "r1": "R1", "r2": "R2",
        "rb": "RB", "rt": "RT", "r": "R", "zr": "ZR",
        "q": "Q", "u": "U", "l1": "L1", "l2": "L2", "lb": "LB", "lt": "LT", "zl": "ZL", "menu": "MENU", "options": "OPTIONS", "plus": "+", "start": "START"}
for name, text in KEYS.items():
    w = max(15, write(Canvas(1, 1), 0, 0, text, INK) - 1 + 8)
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

# Tombol bulat: huruf untuk Xbox dan Nintendo, bentuk untuk PlayStation.
ROUND = ["....ooooooo....", "..ooaaaaaaaoo..", ".oaaaaaaaaaaao.", ".oaaaaaaaaaaao.", "oaaaaaaaaaaaaao", "oaaaaaaaaaaaaao", "oaaaaaaaaaaaaao", "oaaaaaaaaaaaaao", "oaaaaaaaaaaaaao", "oaaaaaaaaaaaaao", "obaaaaaaaaaaabo", ".obaaaaaaaaabo.", ".obbaaaaaaabbo.", "..oobbbbbbboo..", "....ooooooo...."]
SHAPES = {"silang": ["1.....1", ".1...1.", "..1.1..", "...1...", "..1.1..", ".1...1.", "1.....1"], "bulat": ["..111..", ".1...1.", "1.....1", "1.....1", "1.....1", ".1...1.", "..111.."],
          "kotak": ["1111111", "1.....1", "1.....1", "1.....1", "1.....1", "1.....1", "1111111"], "segitiga": ["...1...", "...1...", "..1.1..", "..1.1..", ".1...1.", "1.....1", "1111111"]}
for name in list("abxy") + list(SHAPES):
    c = Canvas(15, 16)
    c.art(0, 0, ROUND, {"o": INK, "a": TEXT, "b": COLD})
    if name in SHAPES:
        c.art(4, 4, SHAPES[name], {"1": INK})
        c.save(UI / f"tombol_ps_{name}.png")
    else:
        write(c, 5, 4, name.upper(), INK)
        c.save(UI / f"tombol_huruf_{name}.png")

# Stik kiri dengan panah: ke samping untuk berjalan, ke atas atau bawah untuk Strike berarah.
STICK = ["....ooooooo....", "..oocccccccoo..", ".occcoooooccco.", ".occooooooocco.", "occoollllloocco", "occolllllllocco", "occolllllllocco", "occolllllllocco", "occoollllloocco", ".occooooooocco.", ".occcoooooccco.", "..oocccccccoo..", "....ooooooo...."]
for name in ("kiri", "atas", "bawah"):
    c = Canvas(25 if name == "kiri" else 15, 16 if name == "kiri" else 18)
    c.art(5 if name == "kiri" else 0, {"kiri": 1, "atas": 5, "bawah": 0}[name], STICK, {"o": INK, "c": COLD, "l": TEXT})
    for i in range(4):
        if name == "kiri":
            c.box(i, 7 - i, 1, 2 * i + 1, TEXT)
            c.box(24 - i, 7 - i, 1, 2 * i + 1, TEXT)
        else:
            c.box(7 - i, i if name == "atas" else 17 - i, 2 * i + 1, 1, TEXT)
    c.save(UI / f"stik_{name}.png")

# ---------- Ikon kemampuan di HUD ----------
SKILL = {"o": INK, "d": DEEP, "e": EMBER, "g": GOLD, "c": CORE}
ICONS = {
    "ember_throw": ["................", "...........oo...", "..........odo...", ".........odeo...", "........odeedo..", "........oeegeo..", ".......odegggeo.", ".o.....oeggcgeo.", "oeo.o..oegccgeo.", ".o.oeo.oegccgeo.", "..o.o...oegcgo..", ".oeo.....oooo...", "..o.............", "................"],
    "wildfire": ["................", ".......oo.......", "......odo.......", "......oedo..o...", "..o..odeedoodo..", ".odo.oeegeodeo..", ".oedooegggeeedo.", "odeedeeggggegeo.", "oegeeegccggeggeo", "oeggeggcccgggceo", "oegcgcccccgccgeo", ".oegcccccccccgo.", "..oegggcccgggo..", "...oooooooooo..."]}
for name, rows in ICONS.items():
    c = Canvas(16, 14)
    c.art(0, 0, rows, SKILL)
    c.save(UI / f"ikon_{name}.png")

    # Dua kali lebih besar, untuk momen saat kemampuannya didapat.
    big = Canvas(32, 28)
    big.art(0, 0, [ch for row in rows for ch in ["".join(x * 2 for x in row)] * 2], SKILL)
    big.save(UI / f"momen_{name}.png")

# ---------- Font untuk teks menu: kotak 8 x 10, dua baris terbawah untuk ekor g j p q y ----------
c = Canvas(8 * len(FONT), 10)
for i, rows in enumerate(FONT.values()):
    for j, row in enumerate(rows):
        for x, on in enumerate(row):
            if on == "1":
                c.dot(8 * i + x, j, "FFFFFF")
c.save(UI / "font_wickbound_8x10.png")

# ---------- Senjata: potongan dari lembar senjata yang dipegang Kindler, untuk menu dan momen ----------
def read_png(path):
    """Membaca PNG RGBA 8-bit menjadi baris piksel."""
    data, at, packed = path.read_bytes(), 8, b""
    while at < len(data):
        size, = struct.unpack(">I", data[at:at + 4])
        kind, body = data[at + 4:at + 8], data[at + 8:at + 8 + size]
        at += 12 + size
        if kind == b"IHDR":
            w, h = struct.unpack(">II", body[:8])
        if kind == b"IDAT":
            packed += body
    raw, line, rows = zlib.decompress(packed), bytearray(w * 4), []
    for y in range(h):
        kind, row = raw[y * (w * 4 + 1)], bytearray(raw[y * (w * 4 + 1) + 1:(y + 1) * (w * 4 + 1)])
        for i in range(w * 4):
            left, up, corner = (row[i - 4] if i > 3 else 0), line[i], (line[i - 4] if i > 3 else 0)
            guess = left + up - corner
            near = min((abs(guess - left), 0, left), (abs(guess - up), 1, up), (abs(guess - corner), 2, corner))[2]
            row[i] = (row[i] + [0, left, up, (left + up) // 2, near][kind]) & 255
        line = row
        rows.append([tuple(row[x * 4:x * 4 + 4]) for x in range(w)])
    return rows


sheet = read_png(Path("Assets/Kindler/weapons_4x32.png"))
for i, name in enumerate(["taper", "long_match", "twin_sparks", "wax_ladle"]):
    cell = [row[i * 128:(i + 1) * 128] for row in sheet]
    ys = [y for y, row in enumerate(cell) if any(p[3] for p in row)]
    xs = [x for x in range(128) if any(row[x][3] for row in cell)]
    cell = [row[min(xs):max(xs) + 1] for row in cell[min(ys):max(ys) + 1]]
    big = Canvas(len(cell[0]), len(cell))
    big.px = [[p for p in row] for row in cell]
    big.save(UI / f"momen_{name}.png")

# ---------- Pass the Flame: lilin yang belum menyala di sekitar Kindler, dan genangan dari Wax Ladle (64 PPU) ----------
WAX, SHADE, DARK = "8A8791", "625F6C", "3F3D49"
c = Canvas(24, 30)
c.box(6, 6, 12, 22, INK)
c.box(7, 5, 10, 22, WAX)
c.box(14, 5, 3, 22, SHADE)
c.box(7, 5, 10, 2, TEXT)
for x, length in ((4, 13), (5, 15), (18, 9), (19, 7)):  # lelehan di kedua sisi
    c.box(x, 8, 1, length, WAX if x < 10 else SHADE)
c.box(2, 26, 20, 3, INK)
c.box(3, 25, 18, 3, DARK)
c.box(11, 0, 2, 6, INK)
c.save(UI / "lilin_pilihan.png")

c = Canvas(224, 14)
for x in range(224):
    edge = min(x, 223 - x)
    top = 14 - min(9, 2 + edge // 5) + [0, 1, 1, 0, 0, 1, 0, 1][(x // 9) % 8]  # tepi menipis, permukaan bergelombang
    c.box(x, max(top, 0), 1, 14 - max(top, 0), "B8763A")
    c.box(x, max(top, 0), 1, 2, "F2C069")
    c.box(x, 12, 1, 2, "7C4526")
c.save(WORLD / "genangan_lilin.png")

# ---------- Wickline: cincin yang menandai semua jangkar. Fuse Ride: percikan dan sumbunya. ----------
c = Canvas(24, 24)
for y in range(24):
    for x in range(24):
        r = math.hypot(x - 11.5, y - 11.5)
        if 7 <= r < 11:
            c.dot(x, y, GOLD if 8 <= r < 10 else INK)
c.save(WORLD / "cincin_jangkar.png")

c = Canvas(4 * 12, 12)
for i, arms in enumerate((5, 3, 4, 2)):
    for d in range(-arms, arms + 1):
        color = CORE if abs(d) < 2 else GOLD if abs(d) < 4 else EMBER
        if i % 2 == 0:
            c.dot(12 * i + 6 + d, 6, color); c.dot(12 * i + 6, 6 + d, color)
        else:
            c.dot(12 * i + 6 + d, 6 + d, color); c.dot(12 * i + 6 + d, 6 - d, color)
    c.box(12 * i + 5, 5, 3, 3, CORE)
c.save(WORLD / "percikan_sumbu_4x12.png")
