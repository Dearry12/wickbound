"""Kuas untuk menggambar latar: kanvas terang-gelap 0..1 yang di akhir diubah menjadi pixel art berbintik.

Semua lapisan 32 piksel per unit, sama dengan dunia. Sambungan kiri-kanannya rapi kalau wrap=True.
Ditulis dengan bantuan AI (Claude).
"""
import math
import struct
import zlib

import numpy as np

BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0 - 0.47


def rgb(code):
    return [int(code[i:i + 2], 16) for i in (0, 2, 4)]


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def noise(w, h, size, seed, wrap=True):
    """Derau halus yang bersambung kiri-kanan."""
    rng = np.random.default_rng(seed)
    gw, gh = max(1, round(w / size)), max(2, math.ceil(h / size) + 2)
    g = rng.random((gh, gw))
    x = np.arange(w) / w * gw
    y = np.arange(h) / size
    x0, y0 = x.astype(int), y.astype(int)
    fx, fy = smooth(x - x0)[None], smooth(y - y0)[:, None]
    a = g[y0][:, x0 % gw] * (1 - fx) + g[y0][:, (x0 + 1) % gw] * fx
    b = g[y0 + 1][:, x0 % gw] * (1 - fx) + g[y0 + 1][:, (x0 + 1) % gw] * fx
    return a * (1 - fy) + b * fy


class Kanvas:
    def __init__(self, w, h, wrap=True):
        self.w, self.h, self.wrap = w, h, wrap
        self.v = np.zeros((h, w))
        self.a = np.zeros((h, w), bool)

    # Setiap bentuk menghitung topengnya di kotak kecil, lalu ditempel. y dihitung dari bawah.
    def stamp(self, x0, y0, x1, y1, fn):
        x0, x1 = math.floor(x0) - 1, math.ceil(x1) + 1
        y0, y1 = max(0, math.floor(y0) - 1), min(self.h, math.ceil(y1) + 1)
        if y1 <= y0:
            return
        if not self.wrap:
            x0, x1 = max(0, x0), min(self.w, x1)
            if x1 <= x0:
                return
        yy, xx = np.mgrid[y0:y1, x0:x1] + 0.5
        mask, value = fn(xx, yy)
        value = np.broadcast_to(value, mask.shape)
        cols = np.arange(x0, x1) % self.w
        rows = self.h - 1 - np.arange(y0, y1)
        ri, ci = np.meshgrid(rows, cols, indexing="ij")
        self.v[ri[mask], ci[mask]] = value[mask]
        self.a[ri[mask], ci[mask]] = True

    def rect(self, x0, y0, x1, y1, v):
        self.stamp(x0, y0, x1, y1, lambda x, y: ((x >= x0) & (x < x1) & (y >= y0) & (y < y1), v if np.isscalar(v) else v(x, y)))

    def poly(self, pts, v, rim=0.0):
        """Poligon sembarang. rim menerangi sisi atasnya."""
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]

        def fn(x, y):
            inside = np.zeros(x.shape, bool)
            for i, (ax, ay) in enumerate(pts):
                bx, by = pts[i - 1]
                if ay == by:
                    continue
                inside ^= ((ay > y) != (by > y)) & (x < (bx - ax) * (y - ay) / (by - ay) + ax)
            val = np.full(x.shape, float(v)) if np.isscalar(v) else v(x, y)
            if rim:
                top = inside.copy()
                top[:-2] &= ~inside[2:]
                val = val + top * rim
            return inside, val
        self.stamp(min(xs), min(ys), max(xs), max(ys), fn)

    def disc(self, cx, cy, r, v, inner=0.0, squash=1.0):
        def fn(x, y):
            d = np.hypot(x - cx, (y - cy) / squash)
            return (d <= r) & (d >= inner), v if np.isscalar(v) else v(x, y)
        self.stamp(cx - r, cy - r * squash, cx + r, cy + r * squash, fn)

    def limb(self, a, b, v, round_=0.12):
        """Batang dari titik a ke b; tiap titik (x, y, jari-jari). Sisi kiri-atasnya lebih terang."""
        ax, ay, ar = a
        bx, by, br = b
        r = max(ar, br)

        def fn(x, y):
            dx, dy = bx - ax, by - ay
            L = dx * dx + dy * dy or 1
            t = np.clip(((x - ax) * dx + (y - ay) * dy) / L, 0, 1)
            px, py, pr = ax + dx * t, ay + dy * t, ar + (br - ar) * t
            ox, oy = x - px, y - py
            d = np.hypot(ox, oy)
            shade = (-ox * 0.8 + oy * 0.5) / np.maximum(pr, 0.5)
            return d <= pr, v + round_ * np.clip(shade, -1, 1)
        self.stamp(min(ax, bx) - r, min(ay, by) - r, max(ax, bx) + r, max(ay, by) + r, fn)

    def path(self, pts, v, round_=0.12):
        for a, b in zip(pts, pts[1:]):
            self.limb(a, b, v, round_)

    def bricks(self, x0, y0, x1, y1, v, row=16, seed=0, contrast=0.05, gap=0.07):
        """Dinding bata: tiap bata sedikit berbeda, celahnya lebih gelap."""
        rng = np.random.default_rng(seed)
        shift, tone, width = rng.random(400), rng.random((400, 64)), 1.9 * row

        def fn(x, y):
            r = ((y - y0) // row).astype(int)
            n = max(1, round(self.w / width)) if self.wrap else 32
            step = self.w / n if self.wrap else width
            u = x / step + shift[r % 400]
            c = np.floor(u).astype(int)
            fx, fy = (u - c) * step, (y - y0) - r * row
            edge = (fx < 1.6) | (fy < 1.6)
            val = v + (tone[r % 400, c % min(n, 64)] - 0.5) * 2 * contrast - edge * gap + ((fy > row - 2.4) & ~edge) * contrast * 0.8
            return (x >= x0) & (x < x1) & (y >= y0) & (y < y1), val
        self.stamp(x0, y0, x1, y1, fn)

    def cut(self, other):
        """Melubangi kanvas dengan bentuk dari kanvas lain."""
        self.a &= ~other.a

    def drips(self, x0, x1, y, longest, v, seed=0, step=5):
        """Lelehan lilin yang menggantung dari sebuah garis."""
        rng = np.random.default_rng(seed)
        x = x0
        while x < x1:
            r = rng.uniform(1.2, 3.4)
            n = longest * rng.random() ** 1.7 + 3
            self.limb((x, y, r + 1), (x + rng.uniform(-1, 1), y - n, r * 0.45), v)
            self.disc(x, y - n, r * 0.75, v + 0.05)
            x += rng.uniform(step * 0.5, step * 1.5)

    def figure(self, x, y, scale, v, pose="stand", flip=1):
        """Siluet warga: kepala, badan berjubah, lengan."""
        s = scale * flip
        def P(a, b, r):
            return (x + a * s, y + b * scale, r * scale)
        parts = {
            "stand": [((0, 1.62, .13), (0, 1.72, .12)), ((0, 1.45, .07), (0, 1.3, .19)), ((0, 1.3, .2), (0, .95, .17)), ((0, .95, .18), (.02, .06, .27))],
            "up": [((-.05, 1.62, .13), (-.09, 1.7, .12)), ((0, 1.45, .07), (0, 1.3, .19)), ((0, 1.3, .2), (0, .95, .17)), ((0, .95, .18), (.02, .06, .27))],
            "kneel": [((.2, 1.08, .12), (.22, 1.14, .12)), ((.14, .95, .07), (.06, .78, .18)), ((.06, .78, .19), (-.08, .42, .18)), ((-.08, .4, .18), (.24, .16, .14)), ((.24, .12, .12), (-.35, .08, .1))],
        }
        reach = [((.12, 1.36, .08), (.38, 1.6, .06)), ((.38, 1.6, .06), (.5, 1.96, .05))]
        for a, b in parts["up" if pose in ("up", "reach") else pose] + (reach if pose == "reach" else []):
            self.limb(P(*a), P(*b), v)

    def kindler(self, x, y, scale, v, flip=1):
        """Siluet Kindler: kepala lilin persegi dengan sumbu, badan kecil, syal."""
        s = scale * flip
        self.limb((x, y + .1 * scale, .16 * scale), (x, y + .55 * scale, .2 * scale), v)
        self.poly([(x - .27 * scale, y + .62 * scale), (x + .27 * scale, y + .62 * scale), (x + .25 * scale, y + 1.22 * scale), (x - .25 * scale, y + 1.25 * scale)], v + .02, .08)
        self.limb((x, y + 1.24 * scale, .03 * scale), (x + .02 * s, y + 1.38 * scale, .02 * scale), v)
        self.poly([(x - .1 * s, y + .62 * scale), (x - .55 * s, y + .5 * scale), (x - .62 * s, y + .3 * scale), (x - .1 * s, y + .45 * scale)], v - .02)

    def chain(self, x, y0, y1, v, link=9):
        y = y0
        i = 0
        while y < y1:
            if i % 2 == 0:
                self.disc(x, y, link * 0.42, v, link * 0.2, 1.5)
            else:
                self.rect(x - 1, y - link * 0.6, x + 1, y + link * 0.6, v + .03)
            y += link
            i += 1

    def gear(self, cx, cy, r, teeth, v, turn=0.0, hole=0.35):
        def fn(x, y):
            dx, dy = x - cx, y - cy
            d, a = np.hypot(dx, dy), np.arctan2(dy, dx) + turn
            wave = np.cos(a * teeth)
            rim = r * (1 + 0.075 * np.clip(wave * 3, -1, 1))
            spoke = np.abs(np.sin(a * 2.5)) < 0.2 * r / np.maximum(d, 1) * 0.6
            solid = (d <= rim) & ((d > r * 0.72) | (d < r * hole) | spoke) & (d > r * 0.1)
            light = v + 0.05 * (dy - dx) / r + (np.abs(d - r * 0.74) < 1.6) * 0.05 - (np.abs(d - rim) < 1.5) * 0.02
            return solid, light
        self.stamp(cx - r * 1.1, cy - r * 1.1, cx + r * 1.1, cy + r * 1.1, fn)

    def rim(self, amount=0.07, dx=1, dy=1):
        """Cahaya tipis di sisi kiri-atas semua bentuk."""
        up = np.zeros_like(self.a)
        up[dy:] = self.a[:-dy]
        left = np.roll(self.a, dx, 1)
        self.v += (self.a & ~(up & left)) * amount

    def haze(self, fn):
        """Kabut: fn(tinggi 0..1) mengembalikan (sasaran terang, kekuatan)."""
        y = 1 - (np.arange(self.h) + 0.5) / self.h
        for i, t in enumerate(y):
            target, k = fn(t)
            self.v[i] += (target - self.v[i]) * k

    def grain(self, amount=0.03, size=6, seed=1):
        n = noise(self.w, self.h, size, seed) * 0.6 + noise(self.w, self.h, size * 3, seed + 1) * 0.4
        self.v += (n - 0.5) * 2 * amount

    def save(self, path, ramp, soft=1.0):
        """Terang-gelap dibulatkan ke warna di ramp, dengan bintik di antara dua warna."""
        n = len(ramp) - 1
        tile = np.tile(BAYER, (self.h // 4 + 1, self.w // 4 + 1))[:self.h, :self.w]
        index = np.clip(np.round(np.clip(self.v, 0, 1) * n + tile * soft), 0, n).astype(int)
        out = np.zeros((self.h, self.w, 4), np.uint8)
        out[..., :3] = np.array([rgb(c) for c in ramp], np.uint8)[index]
        out[..., 3] = self.a * 255
        out[~self.a] = 0
        write_png(path, out)


def write_png(path, px):
    h, w = px.shape[:2]
    raw = b"".join(b"\0" + px[y].tobytes() for y in range(h))
    chunk = lambda k, d: struct.pack(">I", len(d)) + k + d + struct.pack(">I", zlib.crc32(k + d))
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def ramp(*codes, steps=9):
    """Tangga warna yang dihaluskan di antara beberapa warna kunci."""
    keys = [rgb(c) for c in codes]
    out = []
    for i in range(steps):
        t = i / (steps - 1) * (len(keys) - 1)
        k = min(int(t), len(keys) - 2)
        f = t - k
        out.append("%02X%02X%02X" % tuple(round(a + (b - a) * f) for a, b in zip(keys[k], keys[k + 1])))
    return out
