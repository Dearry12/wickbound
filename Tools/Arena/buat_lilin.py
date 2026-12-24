"""Menggambar lilin, dudukan, cahaya, dan bingkai HUD untuk UI "One Flame". 64 PPU (dua kali lebih rinci dari dunia).

Cara pakai: python3 Tools/Arena/buat_lilin.py Assets/UI (butuh numpy, misalnya Python bawaan Blender).
Ditulis dengan bantuan AI (Claude).
"""
import math
import struct
import sys
import zlib
from pathlib import Path

import numpy as np

DST = Path(sys.argv[1])
WARM = ["3A1710", "8E3516", "C9601E", "EE8E2C", "F9B550", "FFDD94", "FFF3C4"]
COLD = ["15121A", "2A2834", "3C3D4C", "525666", "6B7080", "858B99", "9AA1AD"]
IRON = ["0F0C12", "1E1A24", "2F2937", "463E50", "62586B"]


def rgba(code, a=255):
    return [int(code[i:i + 2], 16) for i in (0, 2, 4)] + [a]


def save(name, px):
    h, w = px.shape[:2]
    chunk = lambda k, d: struct.pack(">I", len(d)) + k + d + struct.pack(">I", zlib.crc32(k + d))
    raw = b"".join(b"\0" + row.tobytes() for row in px.astype(np.uint8))
    (DST / name).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                             + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


# ---------- Badan lilin. Bagian atasnya meleleh, bagian tengahnya polos supaya bisa dipanjangkan. ----------
def candle(w, h, ramp, seed):
    rnd = np.random.default_rng(seed)
    px = np.zeros((h, w, 4), np.uint8)
    left, right = 3, w - 4
    drips = {x: 0 for x in range(w)}
    x = left - 2
    while x < right + 2:  # lelehan menggantung di pinggir atas
        size, length = int(rnd.integers(3, 7)), int(rnd.integers(5, 26))
        for i in range(size):
            if x + i < w:
                drips[x + i] = max(3, int(length * math.sin((i + 0.5) / size * math.pi) ** 0.5))
        x += size
    for x in range(w):
        t = (x - left) / (right - left)
        inside = left <= x <= right
        for y in range(h):
            drip = y - 2 <= drips[x] and y >= 2 and 0 < x < w - 1
            if not inside and not drip:
                continue
            light = 0.95 - abs(t - 0.32) * 1.15 + (0.2 if drip else 0) - 0.12 * (y > h - 7)
            if inside and not drip and y - 2 <= drips[x] + 3:
                light -= 0.22  # bayangan di bawah lelehan
            if y < 6:
                light = 1.0 if y > 2 else 0.8
            step = min(6, max(1, int(light * 6.2 + (0.35 if (x + y) % 2 else 0))))
            px[y, x] = rgba(ramp[step])
    solid = px[..., 3] > 0
    edge = np.zeros_like(solid)
    edge[1:] |= solid[:-1]; edge[:-1] |= solid[1:]; edge[:, 1:] |= solid[:, :-1]; edge[:, :-1] |= solid[:, 1:]
    px[edge & ~solid] = rgba(ramp[0])
    return px


for name, w in (("menu", 40), ("hud", 30)):
    save(f"lilin_{name}_dingin.png", candle(w, 72, COLD, 5))
    save(f"lilin_{name}_hangat.png", candle(w, 72, WARM, 5))

# ---------- Sumbu pendek di atas lilin. ----------
wick = np.zeros((12, 6, 4), np.uint8)
for y in range(12):
    x = 2 + (1 if y < 5 else 0)
    wick[y, x - 1:x + 2] = rgba(IRON[0])
    wick[y, x:x + 1] = rgba(IRON[4] if y > 3 else "C9601E")
save("lilin_sumbu.png", wick)

# ---------- Dudukan besi. ----------
w, h = 76, 20
dish = np.zeros((h, w, 4), np.uint8)
for y in range(h):
    half = 34 - max(0, y - 6) * 2.4 if y >= 2 else 36
    for x in range(w):
        d = abs(x + 0.5 - w / 2)
        if d > half:
            continue
        code = IRON[4] if y < 2 else IRON[3] if y < 4 else IRON[2] if d < half - 8 and x < w / 2 else IRON[1]
        if d > half - 1.6 or y == h - 1:
            code = IRON[0]
        dish[y, x] = rgba(code)
save("lilin_dudukan.png", dish)

# ---------- Cahaya di sekitar api: bertingkat dan berbintik, bukan gradasi halus. ----------
n = 192
yy, xx = np.mgrid[0:n, 0:n] + 0.5
r = np.hypot(xx - n / 2, yy - n / 2) / (n / 2)
bayer = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0
level = np.clip(1 - r, 0, 1) ** 2.3 * 9 + np.tile(bayer, (n // 4, n // 4)) - 0.5
glow = np.zeros((n, n, 4), np.uint8)
glow[..., :3] = rgba("F59A23")[:3]
glow[..., 3] = np.clip(np.floor(level), 0, 9) * 10
save("lilin_cahaya.png", glow)

# ---------- Tempat ikon di HUD: cap lilin, biasa dan yang siap dipakai. ----------
for name, ramp, inner in (("biasa", IRON, "17131C"), ("siap", ["2A1410", "8E3516", "C9601E", "F59A23", "FBD58A"], "241519")):
    n = 48
    slot = np.zeros((n, n, 4), np.uint8)
    for y in range(n):
        for x in range(n):
            dx, dy = x + 0.5 - n / 2, y + 0.5 - n / 2
            a = math.atan2(dy, dx)
            d = math.hypot(dx, dy) - 1.1 * math.sin(a * 5 + 1) - 0.7 * math.sin(a * 9)
            if d > 22.5:
                continue
            code = ramp[0] if d > 21 else (ramp[3] if dy + dx < 0 else ramp[2]) if d > 18.5 else ramp[1] if d > 17.3 else inner
            slot[y, x] = rgba(code, 235 if d <= 17.3 else 255)
    save(f"hud_tempat_{name}.png", slot)

# ---------- Bar boss: sumbu pilin yang utuh, dan yang sudah menjadi abu. ----------
for name, ramp in (("utuh", ["1A1216", "4A3A44", "7C6470", "A89098"]), ("abu", ["0F0C12", "1C1820", "2A2530", "37313D"])):
    rope = np.zeros((14, 32, 4), np.uint8)
    for x in range(32):
        for y in range(14):
            d = abs(y - 6.5)
            thick = 6.6 if name == "utuh" else 4.2
            if d > thick:
                continue
            twist = (x + y) % 16
            code = ramp[0] if d > thick - 1.2 or twist in (0, 8) else ramp[3] if twist % 8 in (2, 3) and y < 7 else ramp[2] if y < 8 else ramp[1]
            rope[y, x] = rgba(code)
    save(f"hud_boss_sumbu_{name}.png", rope)

# ---------- Peta menara di menu jeda: The Wickwell di bawah, Spire di puncak. ----------
tower = np.zeros((220, 56, 4), np.uint8)
for y in range(220):
    up = 219 - y
    half = 25 - up * 0.045 if up < 150 else 17 - (up - 150) * 0.12 if up < 186 else max(0, 12 - (up - 186) * 0.4)
    half += 2 if up % 38 < 3 and up < 180 else 0
    for x in range(56):
        d = abs(x + 0.5 - 28)
        if d > half:
            continue
        code = IRON[0] if d > half - 1.5 else IRON[3] if d > half - 3 and x < 28 else IRON[1] if d < 9 and up < 186 else IRON[2]
        if up % 38 == 0 and up < 180:
            code = IRON[3]
        tower[y, x] = rgba(code)
save("peta_menara.png", tower)
save("titik_putih.png", np.full((4, 4, 4), 255, np.uint8))
