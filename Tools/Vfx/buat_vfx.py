"""VFX pixel art Wickbound. 64 pixel per unit, sama halusnya dengan karakter. Ukuran di setiap efek ditulis
dalam piksel dunia (32 per unit), lalu digambar K kali lebih rapat. 30 fps, warna dikunci ke palet game.
Jalankan: python3 buat_vfx.py <folder keluaran> [nama efek ...]
Tanpa nama, semua efek dibuat ulang. Hanya butuh numpy, misalnya Python bawaan Blender.
Setiap efek menjadi satu sheet mendatar. vfx.json menyimpan ukuran sel, pivot, fps, dan loop."""
import json, math, os, struct, sys, zlib
import numpy as np

OUT = sys.argv[1] if len(sys.argv) > 1 else "sheets"
ONLY = sys.argv[2:]
H = lambda s: tuple(int(s[i:i+2], 16) for i in (0, 2, 4))
FIRE = [H("5A2A22"), H("B5451B"), H("F59A23"), H("FFD68A"), H("FFF3C4")]   # gelap ke inti
SOOT = [H("3A3440"), H("4F4255"), H("6E6075")]
STONE = [H("3A4250"), H("55616F"), H("8C9AAA")]
COLD = [H("3A4250"), H("6B7A8C"), H("D9DEE3")]                          # putih pucat: hanya serangan musuh
TAU = math.tau
K = 2

def save_png(pixels, path):
    h, w = pixels.shape[:2]
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    raw = b"".join(b"\0" + row.tobytes() for row in pixels)
    with open(path, "wb") as out:
        out.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

def ease(t): t = min(max(t, 0), 1); return 1 - (1 - t) ** 3

class Noise:
    """Value noise yang halus, dengan sumbu ketiga untuk waktu."""
    def __init__(s, seed): s.g = np.random.default_rng(seed).random((32, 32, 32))
    def at(s, x, y, z=0.0):
        x, y, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(y, float), np.asarray(z, float))
        i, j, k = [np.floor(v).astype(int) for v in (x, y, z)]
        f = [v - np.floor(v) for v in (x, y, z)]
        f = [a * a * (3 - 2 * a) for a in f]
        r = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1):
                    w = (f[0] if a else 1 - f[0]) * (f[1] if b else 1 - f[1]) * (f[2] if c else 1 - f[2])
                    r = r + w * s.g[(i + a) % 32, (j + b) % 32, (k + c) % 32]
        return r
    def fbm(s, x, y, z=0.0): return s.at(x, y, z) * .6 + s.at(x * 2.1 + 7, y * 2.1 + 3, z * 1.7) * .4

class Frame:
    def __init__(s, w, h, px, py):
        s.w, s.h, s.px, s.py = w, h, px, py          # pivot dari kiri dan dari bawah
        s.a = np.zeros((h * K, w * K, 4), np.uint8)
        yy, xx = np.mgrid[0:h * K, 0:w * K]
        s.x = (xx + .5) / K - px; s.y = h - (yy + .5) / K - py
        s.r = np.hypot(s.x, s.y); s.t = np.arctan2(s.y, s.x)
    def paint(s, val, ramp, cuts):
        """val dibandingkan dengan cuts menaik; setiap tingkat memakai satu warna."""
        for c, col in zip(cuts, ramp):
            s.a[val > c] = (*col, 255)
    def dot(s, x, y, col, size=1):
        i = int(math.floor((x + s.px) * K)); j = int(math.floor((s.h - (y + s.py)) * K)); n = size + 1
        if i + n <= 0 or j + n <= 0: return
        s.a[max(j, 0):j + n, max(i, 0):i + n] = (*col, 255)
    def streak(s, x, y, vx, vy, n, cols):
        l = math.hypot(vx, vy) or 1
        for q in np.arange(n, -.1, -.5):
            s.dot(x - vx / l * q, y - vy / l * q, cols[min(len(cols) - 1, int(q * len(cols) // (n + 1)))])

class Sparks:
    """Percikan: cepat di awal, melambat, jatuh, lalu mendingin."""
    def __init__(s, seed, n, ang=(0, TAU), speed=(5, 11), life=(6, 13), grav=.35, drag=.8, start=0, r0=2, at=(0, 0), ramp=FIRE):
        g = np.random.default_rng(seed); s.p = []; s.start = start; s.ramp = ramp; s.grav, s.drag = grav, drag
        for i in range(n):
            a = ang[0] + (ang[1] - ang[0]) * min(max((i + g.uniform(-1.2, 2.2)) / n, 0), 1); v = speed[0] * .45 + (speed[1] - speed[0] * .45) * g.random() ** .8
            q0 = r0 * g.uniform(.8, 1.08)
            s.p.append((at[0] + math.cos(a) * q0, at[1] + math.sin(a) * q0, math.cos(a) * v, math.sin(a) * v, g.uniform(*life), g.random()))
    def draw(s, fr, k):
        k -= s.start
        if k < 0: return
        for x, y, vx, vy, life, q in s.p:
            if k >= life: continue
            for _ in range(int(k)):
                x += vx; y += vy; vx *= s.drag; vy = vy * s.drag - s.grav
            u = k / life; c = len(s.ramp) - 1 - int(u * len(s.ramp))
            n = int(min(math.hypot(vx, vy) * .8, 7) * (1 - u * .5))
            fr.streak(x, y, vx, vy, n, [s.ramp[max(c - d, 0)] for d in (0, 1, 2)])
            if q > .45 and u < .6: fr.dot(x, y, s.ramp[max(c, 0)], 2)

def crescent(f, k, N, a0, a1, R, thick, seed, squash=1.0, tilt=0.0, open_=2, cx=0, cy=0, ramp=FIRE, hot=1.0):
    """Sabit tebasan. Tepi luar paling panas, ekornya terkikis searah ayunan."""
    x, y = f.x - cx, f.y - cy
    c, s = math.cos(-tilt), math.sin(-tilt)
    x, y = x * c - y * s, (x * s + y * c) / squash
    r = np.hypot(x, y); sg = 1 if a1 > a0 else -1
    u = ((np.arctan2(y, x) - a0) * sg) % TAU / abs(a1 - a0)       # 0 awal ayunan, 1 ujung bilah
    head = [.72, 1.0][min(k, 1)] if open_ == 2 else ease((k + 1) / open_)
    life = max(0, (k - 1) / (N - 1))
    tail = ease(life * .75) * .86
    n = NZ[seed % 4].fbm(u * 7 + seed, r / 2.6, k * .4)
    v = np.clip((u - tail) / max(head - tail, .05), 0, 1)
    w = thick * np.sin(np.clip(v, 0, 1) ** 1.5 * math.pi * .93 + .04) ** .8 * (1 - life * .55)
    d = (R - r) / np.maximum(w, .01)                              # 0 tepi luar, 1 tepi dalam
    val = 1 - d * .8 - n * (.25 + life * 1.05) - life * .1 + .12 - np.clip(.3 - v, 0, .3) * life * 1.5
    val = np.where((d >= 0) & (d < 1) & (u <= head) & (u >= tail), val, -1)
    f.paint(val, ramp, [.04, .16, .34, .52 + (1 - hot) * .2, .68 + (1 - hot) * .3 + life * .5])

def fireball(f, k, r, seed, grow, heat, rise=0.0, spikes=0.0, ramp=FIRE, cuts=(.0, .1, .26, .46, .68), hole=0.0, freq=9.0):
    """Bola api bergolak. heat turun: inti padam. hole naik: tengahnya bolong lebih dulu."""
    n = NZ[seed % 4]; y = f.y - rise; rr = np.hypot(f.x, y); th = np.arctan2(y, f.x)
    warp = n.fbm(f.x / freq + seed, (y - k * 2.2) / freq, k * .3) - .5
    edge = r * (1 + spikes * (n.at(np.cos(th) * 3.2 + seed, np.sin(th) * 3.2, 1.5) - .45) * 1.6)
    q = rr / np.maximum(edge, .1)
    val = heat * (1 - q) + warp * grow * np.clip(1.6 - q, 0, 1) * (q < 1.25) - (q > 1.12) * 9
    if hole > 0: val = val - np.clip(1 - rr / (r * hole * (.45 + 1.1 * n.fbm(f.x / 11 + 5, y / 11, k * .15)) + .01), 0, 1) * 2.2
    f.paint(val, ramp, cuts)

def broken_ring(f, r, w, seed, cover, ramp=FIRE, lev=2, squash=1.0, ph=0.0):
    rr = np.hypot(f.x, f.y / squash); th = np.arctan2(f.y / squash, f.x)
    n = NZ[seed % 4].at(np.cos(th + ph) * 1.7 + seed, np.sin(th + ph) * 1.7, 2.2)
    cover = cover * .82; tp = np.clip((cover - n) / .16, 0, 1)
    off = (NZ[(seed + 1) % 4].at(np.cos(th) * 2.3, np.sin(th) * 2.3 + seed, 4.2) - .5) * r * .22
    rr = rr + off; m = (np.abs(rr - r) < w * tp * 1.25) & (tp > .08)
    f.a[m] = (*ramp[lev], 255)
    f.a[m & (rr > r) & (tp > .75)] = (*ramp[min(lev + 1, len(ramp) - 1)], 255)

def smoke(f, k, blobs, seed, life):
    """Asap jelaga: gumpalan kecil yang naik dan bolong."""
    for i, (x, y, r, t0) in enumerate(blobs):
        q = (k - t0) / life
        if q < 0 or q >= 1: continue
        cx, cy = x * (1 + .35 * ease(q)) + 5 * math.sin(i * 2 + q * 4), y + (12 + i % 3 * 7) * q
        R = r * (.6 + .5 * ease(q * 2))
        d = np.hypot((f.x - cx) * (1.0 + .5 * q), (f.y - cy) * (1 - .35 * q)) / R
        n = NZ[(seed + i) % 4].fbm(f.x / 5 + i * 3, (f.y - k * 1.4) / 5, k * .2)
        val = (1 - d) + (n - .5) * 1.25 - q * .85
        m = f.a[..., 3] == 0
        for c, col in zip((.02, .3, .55), (SOOT[0], SOOT[1], SOOT[2])):
            f.a[(val > c) & m] = (*col, 255)

def star(f, L, w, ramp=FIRE, diag=.45):
    """Kilat kontak berujung empat, hanya satu atau dua frame."""
    ax, ay = np.abs(f.x), np.abs(f.y)
    v = np.maximum(1 - ax / L - ay / w, 1 - ay / (L * .8) - ax / w)
    u, s = np.abs(f.x + f.y) * .707, np.abs(f.x - f.y) * .707
    v = np.maximum(v, np.maximum(1 - u / (L * diag) - s / w, 1 - s / (L * diag) - u / w))
    f.paint(v, ramp[2:], [0, .12, .3])

def splat(f, L, seed, ang=0.0, stretch=1.0, cy=0.0, ramp=FIRE, n=9, core=.34):
    """Kilat kontak bergerigi. stretch > 1 memanjang searah ang."""
    g = np.random.default_rng(seed); y0 = f.y - cy
    x = (f.x * math.cos(ang) + y0 * math.sin(ang)) / stretch; y = -f.x * math.sin(ang) + y0 * math.cos(ang)
    th = np.arctan2(y, x); rr = np.hypot(x, y); e = np.full(th.shape, core)
    for i in range(n):
        a = (i + g.uniform(-.35, .35)) * TAU / n; l = g.uniform(.5, 1); wd = g.uniform(.13, .26)
        d = np.abs((th - a + math.pi) % TAU - math.pi)
        e = np.maximum(e, core + (l - core) * np.clip(1 - d / wd, 0, 1) ** 1.6)
    f.paint(e * L - rr, ramp[-3:], [0, L * .07, L * .15])

NZ = [Noise(i + 11) for i in range(4)]
FX = {}
def fx(name, w, h, px, py, n, fps=30, loop=False, layer="belakang", note=""):
    def deco(fn): FX[name] = (w, h, px, py, n, fps, loop, layer, note, fn); return fn
    return deco

# ---- Tebasan. Pivot = tengah badan Kindler, menghadap kanan. ----
@fx("slash_1", 96, 96, 34, 46, 6, note="Strike 1, turun ke depan")
def _(f, k, N): crescent(f, k, N, 1.75, -.75, 46, 15, 1, squash=.8, tilt=-.1)

@fx("slash_2", 96, 96, 34, 46, 6, note="Strike 2, naik dari bawah")
def _(f, k, N): crescent(f, k, N, -1.35, 1.05, 48, 13, 6, squash=.62, tilt=.18)

@fx("slash_3", 144, 128, 52, 60, 9, note="Strike 3, mendorong musuh")
def _(f, k, N):
    crescent(f, k, N, 2.3, -.85, 60, 23, 3, squash=.78, tilt=-.12)
    if k >= 1: crescent(f, k - 1, N - 2, 1.5, -.7, 72, 5, 8, squash=.78, tilt=-.12, hot=.3)
    Sparks(5, 10, (-.7, .5), (6, 11), (4, 8), start=2, r0=64).draw(f, k)

@fx("slash_up", 112, 96, 56, 30, 6, note="Strike ke atas")
def _(f, k, N): crescent(f, k, N, -.1, 2.9, 48, 15, 2, squash=1.05)

@fx("slash_heavy", 192, 176, 76, 82, 10, note="Heavy Strike, setelah tombol dilepas")
def _(f, k, N):
    crescent(f, k, N, 2.3, -1.1, 78, 30, 5, squash=.82, tilt=-.1)
    if k >= 1: crescent(f, k - 1, N - 3, 2.0, -.9, 90, 7, 9, squash=.82, tilt=-.1, hot=.2)
    Sparks(9, 16, (-.8, .7), (6, 11), (5, 9), start=2, r0=84).draw(f, k)

def thrust(f, k, N, L, thick, seed, y0=0.0, x0=8.0, ramp=FIRE):
    """Tusukan lurus: ujungnya melesat dalam dua frame, lalu ekornya terkikis ke depan."""
    head = x0 + (L - x0) * [.75, 1.0][min(k, 1)]; life = max(0, (k - 1) / (N - 1))
    tail = x0 + (L - x0) * ease(life * .8) * .85
    u = np.clip((f.x - tail) / max(head - tail, 1), 0, 1); y = f.y - y0
    n = NZ[seed % 4].fbm(f.x / 9 - k * .7 + seed, y / 3, k * .4)
    w = thick * u ** .7 * np.clip((1 - u) * 5, 0, 1) ** .6 * (1 - life * .5)       # paling tebal dekat ujung
    val = 1 - np.abs(y) / np.maximum(w, .01) - n * (.2 + life * .9)
    f.paint(np.where((f.x >= tail) & (f.x <= head) & (w > .4), val, -1), ramp, [.02, .14, .32, .5, .66 + life * .3])

# ---- Senjata lain. Taper memakai slash_*. ----
@fx("twin_1", 80, 80, 28, 38, 5, note="Twin Sparks 1: goresan pendek")
def _(f, k, N): crescent(f, k, N, 1.3, -.7, 36, 8, 4, squash=.7, tilt=-.15)

@fx("twin_2", 80, 80, 28, 38, 5, note="Twin Sparks 2: tangan yang lain")
def _(f, k, N): crescent(f, k, N, -1.2, .8, 38, 8, 7, squash=.6, tilt=.2)

@fx("twin_3", 96, 96, 34, 46, 7, note="Twin Sparks 3: dua goresan bersilang")
def _(f, k, N):
    crescent(f, k, N - 1, 1.4, -.8, 44, 9, 2, squash=.72, tilt=-.2)
    if k >= 1: crescent(f, k - 1, N - 1, -1.4, .9, 42, 8, 5, squash=.72, tilt=.2, hot=.6)
    Sparks(21, 6, (-.6, .6), (4, 8), (3, 6), start=2, r0=44).draw(f, k)

@fx("match_1", 128, 48, 28, 22, 6, note="Long Match 1: tusukan")
def _(f, k, N): thrust(f, k, N, 84, 6, 1)

@fx("match_2", 128, 48, 28, 22, 6, note="Long Match 2: tusukan sedikit naik")
def _(f, k, N): thrust(f, k, N, 84, 6, 6, y0=4)

@fx("match_3", 160, 72, 32, 34, 8, note="Long Match 3: tusukan panjang")
def _(f, k, N):
    thrust(f, k, N, 94, 10, 3)
    if k >= 1: thrust(f, k - 1, N - 2, 90, 3, 8, y0=8); thrust(f, k - 1, N - 2, 90, 3, 5, y0=-8)
    Sparks(23, 8, (-.4, .4), (2, 5), (4, 7), start=1, r0=6, at=(84, 0)).draw(f, k)

def wax(f, k, seed, n, at, start=2):
    """Tetes lilin: lebih lambat dan lebih berat dari percikan."""
    Sparks(seed, n, (-.3, 1.2), (3, 6), (6, 11), grav=.6, drag=.9, start=start, r0=8, at=at, ramp=FIRE[1:4]).draw(f, k)

@fx("ladle_1", 128, 128, 44, 60, 8, note="Wax Ladle 1: ayunan lebar ke bawah")
def _(f, k, N): crescent(f, k, N, 2.1, -.95, 58, 22, 2, squash=.95, tilt=-.1); wax(f, k, 31, 6, (44, -8))

@fx("ladle_2", 128, 128, 44, 60, 8, note="Wax Ladle 2: ayunan lebar ke atas")
def _(f, k, N): crescent(f, k, N, -1.5, 1.5, 58, 21, 5, squash=.9, tilt=.12); wax(f, k, 32, 6, (44, 10))

@fx("ladle_3", 160, 144, 56, 66, 10, note="Wax Ladle 3: hantaman yang menyiram lilin")
def _(f, k, N):
    crescent(f, k, N, 2.5, -1.0, 70, 30, 7, squash=.9, tilt=-.1)
    wax(f, k, 33, 14, (56, -6), start=1)

# Heavy dan Strike ke atas: jangkauan gambarnya sama dengan hitbox senjatanya.
@fx("twin_heavy", 128, 128, 48, 62, 9, note="Twin Sparks Heavy: dua goresan besar bersilang")
def _(f, k, N):
    crescent(f, k, N - 1, 1.6, -.9, 66, 15, 2, squash=.78, tilt=-.2)
    if k >= 1: crescent(f, k - 1, N - 1, -1.6, 1.0, 63, 13, 5, squash=.78, tilt=.2, hot=.6)
    Sparks(24, 9, (-.6, .6), (2, 5), (4, 7), start=2, r0=60).draw(f, k)

@fx("match_heavy", 160, 96, 32, 46, 10, note="Long Match Heavy: tusukan paling tebal")
def _(f, k, N):
    thrust(f, k, N, 106, 17, 4)
    if k >= 1: thrust(f, k - 1, N - 2, 98, 4, 8, y0=14); thrust(f, k - 1, N - 2, 98, 4, 5, y0=-14)
    Sparks(25, 12, (-.5, .5), (2, 6), (5, 9), start=1, r0=6, at=(94, 0)).draw(f, k)

@fx("ladle_heavy", 224, 208, 88, 98, 11, note="Wax Ladle Heavy: hantaman terbesar, lilinnya tumpah")
def _(f, k, N):
    crescent(f, k, N, 2.5, -1.15, 92, 38, 6, squash=.86, tilt=-.1)
    wax(f, k, 35, 18, (72, -10), start=1)

@fx("twin_up", 96, 80, 48, 26, 5, note="Twin Sparks ke atas")
def _(f, k, N): crescent(f, k, N, .35, 2.7, 42, 9, 4)

@fx("match_up", 48, 128, 24, 28, 6, note="Long Match ke atas: tusukan tegak")
def _(f, k, N):
    f.x, f.y = f.y, -f.x
    thrust(f, k, N, 82, 6, 1)

@fx("ladle_up", 128, 112, 64, 32, 8, note="Wax Ladle ke atas")
def _(f, k, N): crescent(f, k, N, .45, 2.65, 67, 22, 2)

@fx("coat", 64, 64, 32, 32, 8, note="Lilin menempel di badan musuh")
def _(f, k, N):
    if k < 2: splat(f, [14, 20][k], 9 + k, ramp=FIRE[:4], n=8, core=.5)
    wax(f, k, 34, 9, (0, 4), start=1)

@fx("charge", 80, 80, 40, 40, 15, note="Heavy Strike ditahan 0,5 detik, lalu ulangi 3 frame terakhir")
def _(f, k, N):
    g = np.random.default_rng(4); u = min(k / 11, 1)
    for i in range(46):                                   # serat api tersedot ke bilah, makin rapat
        a = g.uniform(0, TAU); t0 = g.uniform(-4, 13) ; L = 5; q = (k - t0) / L
        if 0 <= q < 1:
            r = 33 * (1 - q) ** .8 + 5; a2 = a + q * 1.1
            f.streak(math.cos(a2) * r, math.sin(a2) * r, -math.cos(a2 - .7), -math.sin(a2 - .7), 3 + int(q * 6), [FIRE[min(4, 2 + int(q * 3))], FIRE[2], FIRE[1]])
    if k < 12: fireball(f, k, 3 + 8 * u, 2, .7, .7 + .6 * u, spikes=.3, freq=4)
    else:
        splat(f, [34, 24, 21][k - 12], 5 + k, n=10, core=.42)

def _(f, k, N):
    g = np.random.default_rng(4)
    for i in range(20):
        a = g.uniform(0, TAU); t0 = g.uniform(0, 9); L = 5
        q = (k - t0) / L
        if 0 <= q < 1:
            r = 27 * (1 - q * q) + 4; a2 = a + q * .9
            x, y = math.cos(a2) * r, math.sin(a2) * r
            f.streak(x, y, -math.cos(a2 + .5), -math.sin(a2 + .5), 2 + int(q * 4), [FIRE[min(4, 2 + int(q * 3))], FIRE[2], FIRE[1]])
    if k >= 12: star(f, [10, 26, 15][k - 12], [4, 6, 3][k - 12])

@fx("plunge", 80, 128, 40, 44, 6, note="Plunge Strike saat turun. Ujung tombak di bawah, ekor di atas")
def _(f, k, N):
    tip = -40; L = [44, 78, 82, 74, 60, 40][k]; d = f.y - tip
    n = NZ[1].fbm(f.x / 2.6, (f.y - k * 11) / 15, k * .35)
    u = d / L; w = np.where(d < 22, 13 * np.clip(d / 22, 0, 1) ** .8, 13 * np.clip(1 - (d - 22) / max(L - 22, 1), 0, 1) ** 1.2)
    val = np.where((d > 0) & (u < 1), 1 - np.abs(f.x) / np.maximum(w, .01), -1) - n * np.clip(d - 14, 0, 60) / 60 * (1.1 + k * .16) + .22 - np.clip(u, 0, 1) * .25
    f.paint(val, FIRE, [0, .13, .32, .52, .74])
    for sx, y0, l in ((-15, 4, 26), (16, 14, 32), (-20, 26, 18), (21, -2, 16)):   # garis angin ikut naik
        y = y0 + k * 7; ll = l * (1 - k / 7)
        for q in range(int(ll)): f.dot(sx, y + q, FIRE[2 if q < ll * .4 else 1])

def _(f, k, N):
    L = [40, 66, 62, 50, 34, 18][k]; d = f.y + 26
    n = NZ[1].fbm(f.x / 3, (f.y + k * 9) / 13, k * .3)
    u = d / L; w = 13 * np.clip(1 - u, 0, 1) ** .7 * np.clip(d / 9 + .1, 0, 1) ** .6
    val = np.where((d > 0) & (u < 1), 1 - np.abs(f.x) / np.maximum(w, .01), -1) - n * (.3 + k * .13) - np.clip(u, 0, 1) * .35 + .2
    f.paint(val, FIRE, [0, .13, .32, .52, .74 + k * .05])

@fx("plunge_hit", 128, 96, 64, 24, 9, note="Plunge Strike mengenai musuh, memantul ke atas")
def _(f, k, N):
    if k < 2: splat(f, [26, 40][k], 8, ang=0, stretch=1.35, n=9)
    if k >= 1:                                            # mahkota api melebar dan naik: arah pantulan
        q = ease(k / 7); n = NZ[2].fbm(f.x / 5, (f.y - k * 5) / 7, k * .3)
        for sg in (-1, 1):
            cx = sg * (14 + 34 * q); hgt = 30 * (1 - k / 9) + 6
            yy = (f.y + 6) / hgt; xx = f.x - cx - sg * yy * 12
            f.paint(np.where((yy > 0) & (yy < 1), 1 - np.abs(xx) / np.maximum(10 * (1 - yy), .1), -1) - n * (.3 + k * .11) + .15, FIRE, [0, .15, .34, .56, .8])
    Sparks(7, 16, (.7, math.pi - .7), (8, 15), (5, 9), start=1, r0=8).draw(f, k)

def _(f, k, N):
    if k < 2: star(f, [20, 34][k], [6, 5][k])
    broken_ring(f, [0, 12, 26, 36, 43, 48, 51, 53, 54][k], max(3.6 - k * .45, .8), 3, .62 - k * .035, squash=.36, lev=max(3 - k // 3, 1))
    Sparks(7, 14, (.25, math.pi - .25), (5, 11), (5, 9), start=1).draw(f, k)

# ---- Kena ----
@fx("hit", 80, 64, 34, 32, 6, note="Strike biasa kena musuh. Semburan searah pukulan")
def _(f, k, N):
    if k < 3: splat(f, [17, 24, 15][k], 4 + k, stretch=[1.2, 1.5, 1.7][k], n=8, core=[.45, .32, .16][k])
    if 1 <= k: Sparks(3, 12, (-.75, .75), (6, 12), (3, 6), start=1, r0=8).draw(f, k)

def _(f, k, N):
    if k < 2: star(f, [16, 24][k], [6, 4][k])
    Sparks(3, 9, (-.8, .8), (5, 11), (3, 7), start=1, r0=3).draw(f, k)
    Sparks(8, 4, (2.2, 4.1), (3, 6), (3, 5), start=1, r0=3).draw(f, k)

@fx("crust_break", 112, 96, 56, 42, 12, note="Kerak jelaga atau Soot Knot pecah")
def _(f, k, N):
    g = np.random.default_rng(2)
    if k >= 1: smoke(f, k, [(-16, -4, 16, 1), (15, 2, 19, 1), (0, 12, 14, 2), (6, -10, 12, 2)], 3, 9)
    if k < 6: fireball(f, k, [9, 17, 21, 23, 24, 25][k], 3, .95, [1.5, 1, .5, .2, .02, -.12][k], spikes=.8, freq=6, hole=max(0, k - 1) * .22)
    for i in range(15):                                   # keping kerak: bentuk dan ukuran berbeda, berputar
        a = g.uniform(-.2, math.pi + .2); v = g.uniform(4, 9); L = g.uniform(7, 12); sx, sy = g.uniform(1.2, 4.2), g.uniform(1, 2.4); rot = g.uniform(0, 3); sp = g.uniform(-.7, .7)
        x, y, vx, vy = math.cos(a) * 7, math.sin(a) * 7, math.cos(a) * v, math.sin(a) * v + 2
        if k >= L: continue
        for _ in range(k): x += vx; y += vy; vx *= .86; vy = vy * .9 - .8; y = max(y, -34)
        c, d = math.cos(rot + sp * k), math.sin(rot + sp * k); X, Y = f.x - x, f.y - y
        e = np.abs(X * c + Y * d) / sx + np.abs(-X * d + Y * c) / sy
        f.a[e < 1.25] = (*SOOT[0], 255); f.a[(e < .8) & (Y > -.6)] = (*SOOT[2], 255)
        if k < 5: f.dot(x, y - sy, FIRE[max(1, 3 - k // 2)])

def _(f, k, N):
    g = np.random.default_rng(2)
    smoke(f, k, [(-14, -2, 17, 1), (14, 1, 16, 1), (0, 10, 17, 2)], 3, 10)
    for i in range(13):
        a = g.uniform(-.3, math.pi + .3); v = g.uniform(3, 8); L = g.uniform(7, 13); s = int(g.integers(2, 6))
        x, y, vx, vy = math.cos(a) * 6, math.sin(a) * 6, math.cos(a) * v, math.sin(a) * v + 2
        if k >= L: continue
        for _ in range(k): x += vx; y += vy; vx *= .88; vy = vy * .9 - .75; y = max(y, -32)
        s = max(1, s - k // 5)
        f.dot(x, y, SOOT[1], s); f.dot(x, y, SOOT[2], max(1, s - 2))
        if k < 6: f.dot(x + s // 2, y - s // 2, FIRE[max(0, 3 - k // 2)])
    if k < 3: fireball(f, k, [9, 17, 20][k], 3, .9, [1.5, 1, .45][k], spikes=.9, freq=6)

# ---- Ignition Burst. Jangkauan area 2,5 unit = 80 pixel. ----
def burst(f, k, N, R, seed, hot):
    grow = [.42, .78, .95, 1.03, 1.07, 1.1, 1.12, 1.13, 1.14, 1.15, 1.15, 1.15, 1.15, 1.15, 1.15, 1.15, 1.15]
    if k >= 3: smoke(f, k, [(-R * .55, R * .05, R * .62, 3), (R * .5, R * .2, R * .58, 4), (-R * .05, R * .5, R * .66, 4), (R * .15, -R * .4, R * .5, 5), (R * .85, -R * .25, R * .36, 5)], seed, 8)
    if k < 10:
        heat = [1.9, 1.6, 1.15, .85, .66, .5, .36, .24, .12, .0, -.1][min(k, 10)] + hot * .35 * (k < 6)
        fireball(f, k, R * grow[k], seed, [.4, .7, 1, 1.2, 1.3, 1.35, 1.35, 1.35, 1.3, 1.3, 1.3][min(k, 10)], heat, rise=k * 1.1,
                 spikes=[.5, .75, .5, .3, .2, .1, 0, 0, 0, 0, 0][min(k, 10)], hole=max(0, (k - 3) * .19), freq=R / 5.2)
    if 2 <= k < 6:
        wob = 1 + (NZ[seed % 4].at(np.cos(f.t) * 1.6 + 3, np.sin(f.t) * 1.6 + 3, 6) - .5) * .16
        q = NZ[seed % 4].at(np.cos(f.t) * 4 + 9, np.sin(f.t) * 4 + 9, 3)
        m = (np.abs(f.r * wob - R * (1.0 + .72 * ease((k - 1) / 4))) < [0, 1.8, 1.4, 1, .8, .6][k]) & (q > [0, 0, .3, .45, .56, .66][k])
        f.a[m] = (*FIRE[[0, 4, 3, 2, 1, 1][k]], 255)

@fx("burst", 192, 192, 96, 96, 13, note="Ignition Burst")
def _(f, k, N):
    burst(f, k, N, 46, 2, 0)
    if k < 1: splat(f, 62, 3, n=11)
    Sparks(21, 20, (0, TAU), (8, 15), (6, 11), start=2, r0=34).draw(f, k)

@fx("burst_hot", 256, 256, 128, 128, 14, note="Burst dari bara putih panas (Flash Dash)")
def _(f, k, N):
    burst(f, k, N, 56, 1, 1)
    if k < 2: star(f, [60, 112][k], [20, 11][k], diag=.62)
    Sparks(31, 28, (0, TAU), (11, 21), (8, 16), start=2, r0=42).draw(f, k)

@fx("burst_chain", 128, 128, 64, 64, 11, note="Ledakan lanjutan Chain Burst")
def _(f, k, N):
    burst(f, k, N, 29, 3, 0)
    if k < 1: splat(f, 40, 6)
    Sparks(41, 11, (0, TAU), (6, 12), (5, 10), start=1, r0=20).draw(f, k)

# ---- Gerak ----
@fx("flash_dash", 208, 96, 128, 48, 9, note="Dash tepat waktu ke kanan. Pivot di titik awal Dash, jejak tertinggal di kiri")
def _(f, k, N):
    if k < 2: star(f, [30, 46][k], [13, 8][k], diag=.4)
    g = np.random.default_rng(6)
    if k >= 1:
        for i in range(15):                               # garis kecepatan mendatar di belakang arah Dash
            y = g.uniform(-24, 24); l = g.uniform(60, 165) * (1 - abs(y) / 52); x1 = 60 - abs(y) * .9 - g.uniform(0, 16)
            cut = ((k - 1) / 7) ** 1.1; a, b = x1 - l + l * cut * .95, x1 - (k - 1) * 1.5
            th = (2.4 if abs(y) < 9 else 1.3) * (1 - (k - 1) / 9)
            t = (f.x - a) / max(b - a, .1); m = (t > 0) & (t < 1) & (np.abs(f.y - y) < th * np.clip(t, 0, 1) ** .7)
            f.a[m] = (*FIRE[max(1, (4 if abs(y) < 9 else 3) - (k - 1) // 2)], 255)
            f.a[m & (t < .35)] = (*FIRE[max(0, 2 - (k - 1) // 3)], 255)

def _(f, k, N):
    if k < 3: star(f, [30, 88, 60][k], [12, 6, 2.5][k], diag=.3)
    if k >= 1:
        q = ease((k - 1) / 9)
        broken_ring(f, 10 + 34 * q, 2.8 * (1 - q) + .7, 5, .7 - .3 * q, lev=max(1, 4 - k // 3))
        w = 92 * (1 - (k / N) ** 2)
        ln = np.clip(1 - np.abs(f.x) / w, 0, 1) ** .6 * max(2.6 - k * .3, 0)
        gap = NZ[2].at(f.x / 9, np.floor(f.y / 2), k * .5) < .15 + k * .085
        m = (np.abs(f.y) < ln) & ~gap
        f.a[m] = (*FIRE[max(1, 4 - k // 2)], 255)
    Sparks(51, 12, (0, TAU), (5, 12), (6, 11), grav=0, start=1, r0=8).draw(f, k)

@fx("ember_hop", 80, 176, 40, 12, 13, note="Plunge Strike ke bara, pivot di lantai")
def _(f, k, N):
    Hh = [26, 78, 112, 126, 134, 140, 145, 149, 153, 156, 158, 159, 160][k]; n = NZ[0].fbm(f.x / 5, (f.y - k * 15) / 15, k * .2)
    base = np.maximum(0, (k - 3) * 17 + (NZ[1].fbm(f.x / 4, k * .4, 0) - .5) * 60 * (k > 3))
    u = (f.y - base) / np.maximum(Hh - base, 1)
    w = (17 - k * .7) * np.clip(1 - u, 0, 1) ** .45 + 7 * np.exp(-np.abs(f.y - base) / 9) * (k < 5)
    val = np.where((u > 0) & (u < 1), 1 - np.abs(f.x + (n - .5) * 9) / np.maximum(w, .1), -1) - n * (.2 + k * .09) - np.clip(u, 0, 1) ** 2 * .4 + .18
    if k < 11: f.paint(val, FIRE, [0, .13, .3, .5, .68 + k * .05])
    broken_ring(f, 6 + 30 * ease(k / 7), max(2.6 - k * .3, .6), 6, .62 - k * .04, squash=.25, lev=max(1, 3 - k // 3))
    Sparks(61, 13, (.9, 2.25), (9, 19), (6, 12), start=1, r0=4).draw(f, k)

# ---- Bara dan skill ----
def flame(f, k, N, r, hgt, lean, hotter):
    ph = k / N * TAU
    y = f.y + 2; sway = np.sin(ph + y * .22) * np.clip(y / hgt, 0, 1) * 2.2 + lean * np.clip(y / hgt, 0, 2)
    u = np.clip(y / hgt, 0, 1)
    w = r * np.sqrt(np.clip(1 - u, 0, 1)) * np.where(y < r, np.sqrt(np.clip(1 - ((r - y) / r) ** 2, 0, 1)), 1)
    val = np.where((y > 0) & (y < hgt), 1 - np.abs(f.x - sway) / np.maximum(w, .01), -1)
    lick = math.sin(ph) * .06
    f.paint(val - u * .25, FIRE[1:], [0, .16, .32 + lick, .5 - hotter * .04 + lick])
    core = np.hypot((f.x - math.sin(ph) * 1.2) / (r * .5), (y - r * .85) / (r * (.75 + lick)))
    f.a[core < 1] = (*FIRE[4], 255)

@fx("ember_hot", 32, 40, 16, 8, 6, fps=12, loop=True, note="Bara putih panas di lantai")
def _(f, k, N):
    flame(f, k, N, 7, 20, 0, 1)
    for i in range(3):
        q = ((k / N) + i / 3) % 1
        f.dot([-7, 6, -2][i] + math.sin(q * TAU) * 1.5, 6 + q * 22, FIRE[4 - int(q * 4)])

@fx("ember_throw", 48, 32, 34, 16, 6, fps=20, loop=True, note="Bara yang dilempar, ekor di kiri")
def _(f, k, N):
    ph = k / N * TAU; n = NZ[2].fbm((f.x + 40) / 7 + 3 * math.cos(ph), f.y / 3.5 + 3 * math.sin(ph), 0)
    u = np.clip(-f.x / 31, 0, 1); w = 7.5 * (1 - u) ** .8
    body = np.where(f.x < 0, 1 - np.abs(f.y + (n - .5) * 6 * u) / np.maximum(w, .01), 1 - f.r / (7.2 + 1.8 * np.sin(f.t * 3 + ph)))
    f.paint(body - n * u * 1.3, FIRE, [0, .1, .28, .5, .7])

@fx("ember_land", 80, 56, 40, 14, 9, note="Bara lemparan mendarat, lalu menjadi bara biasa")
def _(f, k, N):
    if k < 1: splat(f, 20, 2, stretch=1.5, cy=3)
    q = ease(k / 6); n = NZ[3].fbm(f.x / 4, (f.y - k * 4) / 5, k * .3)
    hgt = 5 + 17 * [.7, 1, .95, .8, .65, .5, .38, .25, .15][k]; ax = np.abs(f.x); cx = 6 + 22 * q
    prof = np.exp(-((ax - cx) / 9) ** 2) + .45 * np.exp(-(f.x / 7) ** 2)
    u = np.where(f.y > -4, 1 - (f.y + 4) / np.maximum(hgt * prof, .1), -1)
    f.paint(u - n * (.35 + k * .09) + .1, FIRE, [0, .15, .34, .56, .8])
    Sparks(71, 11, (.5, 2.65), (5, 10), (4, 8), start=0, r0=4).draw(f, k)

def _(f, k, N):
    if k < 1: star(f, 16, 5)
    broken_ring(f, 5 + 22 * ease(k / 6), max(2.2 - k * .3, .6), 2, .6 - k * .04, squash=.3, lev=max(1, 3 - k // 2))
    Sparks(71, 9, (.4, 2.7), (4, 8), (4, 8), start=0).draw(f, k)

@fx("wildfire", 416, 176, 208, 24, 16, note="Wildfire, gelombang api ke dua arah. Pivot di lantai")
def _(f, k, N):
    front = 182 * ease((k + 1) / 11); back = 182 * ease((k - 4) / 13)
    ax = np.abs(f.x); n = NZ[3].fbm(f.x / 8, (f.y - k * 9) / 13, k * .22)
    jag = NZ[0].fbm(f.y / 7 + 20 * (f.x > 0), k * .5, 1) - .5
    front = front + jag * 26 - np.maximum(f.y, 0) * .28; back = back + jag * 34 + np.maximum(f.y, 0) * .1 if k > 4 else back
    prof = np.clip((ax - back) / np.maximum(front - back, 1), 0, 1)
    tong = np.clip(np.abs(NZ[1].at(f.x / 11, k * .45, 2) - .5) * 2, .16, 1)
    hgt = (.55 + .75 * (1 - tong) ** 2) * (24 + 88 * np.exp(-((ax - 182 * ease((k + 1) / 11) + 26) / 30) ** 2)) * (1 - k / N * .55) * (.55 + n * .9)
    u = np.where((ax < front) & (ax > back) & (f.y > -3), 1 - (f.y + 3) / np.maximum(hgt, 1), -1)
    val = u * (1.15 - k * .025) - n * (.42 + k * .035) + prof * .16 - .08
    if k >= 5: smoke(f, k, [(s * d + s2, h2, r2, 5 + d / 28) for d, s2, h2, r2 in ((22, 0, 16, 24), (48, 6, 30, 17), (70, -8, 12, 27), (98, 3, 24, 19), (118, 9, 9, 25), (134, -4, 26, 15)) for s in (-1, 1)], 2, 7)
    f.paint(val, FIRE, [0, .13, .32, .54, .74 + k * .02])
    if k < 1:
        g = Frame(f.w, f.h, f.px, f.py); splat(g, 58, 14, stretch=1.3, cy=8, n=12, core=.4)
        m = (g.a[..., 3] > 0) & (f.y > -3); f.a[m] = g.a[m]
    Sparks(81, 32, (.1, math.pi - .1), (9, 24), (9, 18), start=1, r0=10).draw(f, k)

# ---- The Snuffer: dingin, tanpa jingga ----
@fx("snuffer_slam", 256, 104, 128, 16, 11, note="Tudung menghantam lantai. Putih pucat karena ini serangan musuh")
def _(f, k, N):
    ax = np.abs(f.x); n = NZ[1].fbm(f.x / 7, (f.y - k * 3) / 8, k * .25); front = 22 + 34 * ease((k + .6) / 7)
    half = 64                                             # setengah lebar tudung: debu tidak boleh melewati area yang melukai
    if k >= 1:                                            # gelombang debu rendah yang tersambung ke pusat
        hgt = (9 * (1 - k / 9) + 40 * np.exp(-((ax - front + 9) / 12) ** 2) * (1 - k / 13)) * (.25 + n * 1.5)
        jag = (NZ[2].fbm(f.y / 5 + 9 * (f.x > 0), k * .6, 0) - .5) * 16; ax = ax + jag
        back = max(0, (k - 3) * 8); u = np.where((ax < front + 6) & (ax > back) & (f.y > -5), 1 - (f.y + 5) / np.maximum(hgt, .1), -1)
        f.paint(u - n * (.2 + k * .075) + .06, STONE, [0, .2, .42])
    if k < 2:
        splat(f, [40, 52][k], 12, stretch=1.2, ramp=COLD, n=11, core=[.4, .2][k]); f.a[f.y < -5] = 0
    if k < 8:                                             # retakan lantai yang meredup
        g = np.random.default_rng(3)
        for sg in (-1, 1):
            x, y = sg * 4, -5.5
            for i in range(int(38 * min(1, (k + 1) / 2))):
                f.dot(x, y, COLD[2 if k < 2 else 1 if k < 5 else 0]); f.dot(x, y - 1, COLD[1 if k < 3 else 0])
                x += sg * 1.5; y += g.choice([-1, 0, 0, 1]); y = min(max(y, -13), -5)
    Sparks(91, 20, (.35, math.pi - .35), (6, 11), (5, 10), grav=.6, start=1, r0=12, ramp=STONE).draw(f, k)
    f.a[np.abs(f.x) > half] = 0

def _(f, k, N):
    ax = np.abs(f.x); c = 26 + 58 * ease((k + 1) / 8); n = NZ[1].fbm(f.x / 7, (f.y - k * 2) / 7, k * .22)
    hgt = 30 * [.7, 1, 1, .95, .9, .85, .78, .7, .62, .55, .47, .4, .3, .2][k]
    d = np.hypot((ax - c) / 24, (f.y - hgt * .3) / hgt)
    val = np.where(f.y > -6, (1 - d) + (n - .5) * 1.1 - k * .055, -1)
    f.paint(val, STONE, [.0, .24, .56])
    Sparks(91, 16, (.2, math.pi - .2), (6, 13), (6, 12), grav=.7, start=0, r0=30, ramp=STONE).draw(f, k)

# ---- Musuh dari abu dan arang: dingin, tanpa jingga. Pivot = tengah badan musuhnya. ----
ASH = [H("2A303A"), H("4C5767"), H("6B7A8C"), H("8C9AAA")]
POWDER = [H("3B3A40"), H("74737A"), H("B9B7BB")]

def dust(f, k, blobs, seed, life, ramp=ASH, flat=.6, freq=6):
    """Kepulan debu rendah. Tiap gumpal: x, y, jari-jari, mulai, dorongan x, dorongan y."""
    for i, (x, y, r, t0, dx, dy) in enumerate(blobs):
        q = (k - t0) / life
        if q < 0 or q >= 1: continue
        e = ease(q * 1.3); cx, cy, R = x + dx * e, y + dy * e, r * (.8 + .75 * e)
        d = np.hypot(f.x - cx, (f.y - cy) / flat) / R
        n = NZ[(seed + i) % 4].fbm(f.x / freq + i * 5, f.y / freq + seed, k * .18)
        f.paint((1 - d) * 1.15 + (n - .5) * 1.2 - q ** 1.4 * .9, ramp[:3], (.02, .3, .58))

def chips(f, k, seed, n, ang, speed, life, floor, size=(1.4, 4.2), ramp=ASH, at=(0, 0), grav=.75):
    """Keping arang yang berputar, jatuh, dan berhenti di lantai."""
    g = np.random.default_rng(seed)
    for _ in range(n):
        a = g.uniform(*ang); v = g.uniform(*speed); L = g.uniform(*life); sx, sy = g.uniform(*size), g.uniform(1, 2.3)
        rot, sp = g.uniform(0, 3), g.uniform(-.8, .8); x, y = at[0] + g.uniform(-12, 12), at[1] + g.uniform(-5, 6)
        vx, vy = math.cos(a) * v, math.sin(a) * v
        if k >= L: continue
        for _ in range(k):
            x += vx; y += vy; vx *= .87; vy = vy * .92 - grav
            if y < floor + 1: y, vy, vx, sp = floor + 1, -vy * .3, vx * .6, sp * .5
        shrink = 1 if k < L * .7 else .6
        c, d = math.cos(rot + sp * k), math.sin(rot + sp * k); X, Y = f.x - x, f.y - y
        e = (np.abs(X * c + Y * d) / sx + np.abs(-X * d + Y * c) / sy) / shrink
        f.a[e < 1.3] = (*ramp[0], 255); f.a[(e < .85) & (Y > -.5)] = (*ramp[min(2, len(ramp) - 1)], 255)

@fx("ash_lunge", 96, 48, 62, 18, 9, note="Ashling menolak lantai. Debu tersembur ke belakang")
def _(f, k, N):
    dust(f, k, [(-10, -11, 12, 0, -14, 3), (-16, -12, 9, 1, -24, 1), (-4, -12, 8, 0, -7, 5), (-20, -10, 7, 2, -18, 6)], 1, 8)
    Sparks(101, 9, (2.3, 3.1), (5, 11), (3, 7), grav=.5, at=(-10, -12), ramp=ASH).draw(f, k)
    f.a[f.y < -15] = 0

@fx("ash_land", 112, 48, 50, 18, 10, note="Ashling mendarat dan terseret. Debu ke depan dan belakang")
def _(f, k, N):
    dust(f, k, [(10, -12, 11, 0, 20, 3), (18, -12, 8, 1, 22, 2), (-8, -12, 10, 0, -16, 3), (2, -12, 9, 1, 5, 6)], 2, 9)
    Sparks(102, 10, (.15, 1.1), (4, 9), (3, 8), grav=.55, at=(14, -12), ramp=ASH).draw(f, k)
    f.a[f.y < -15] = 0

@fx("ash_crumble", 112, 72, 56, 18, 16, note="Ashling runtuh menjadi arang dan debu")
def _(f, k, N):
    dust(f, k, [(-12, -9, 13, 3, -9, 4), (11, -9, 14, 4, 10, 5), (0, -6, 15, 5, 0, 9), (-3, -11, 10, 7, -14, 2), (16, -11, 9, 7, 13, 2)], 3, 9)
    chips(f, k, 5, 15, (.5, math.pi - .5), (2.5, 6.5), (9, 16), -15)
    f.a[f.y < -15] = 0

@fx("ash_crust", 128, 96, 64, 32, 14, note="Kerak Crusted Ashling pecah: lempeng abu terlempar, tanpa api")
def _(f, k, N):
    if k >= 1: dust(f, k, [(-15, -6, 15, 1, -12, 5), (14, -4, 16, 1, 13, 6), (0, 8, 15, 2, 2, 11)], 4, 9, flat=.8)
    chips(f, k, 8, 17, (-.1, math.pi + .1), (4, 9.5), (8, 14), -29, size=(2.4, 6))
    if k < 2: splat(f, [22, 33][k], 9 + k, ramp=STONE, n=9, core=[.42, .2][k])
    Sparks(103, 12, (0, TAU), (7, 13), (3, 6), start=1, r0=12, ramp=STONE).draw(f, k)

@fx("moth_trail", 40, 40, 20, 20, 9, note="Serbuk sayap yang tertinggal saat Pale Moth menukik")
def _(f, k, N):
    g = np.random.default_rng(6)
    dust(f, k, [(0, 0, 8, 0, 0, 2)], 5, 6, ramp=POWDER, flat=.9, freq=4)
    for i in range(11):
        a, d, L = g.uniform(0, TAU), g.uniform(3, 13), g.uniform(4, 9)
        if k < L: f.dot(math.cos(a) * d * ease(k / 5), math.sin(a) * d * ease(k / 5) - k * .7, POWDER[2 if k < L * .5 else 1])

@fx("moth_fade", 96, 80, 48, 44, 16, note="Pale Moth hancur menjadi serbuk")
def _(f, k, N):
    g = np.random.default_rng(9)
    dust(f, k, [(-9, 2, 13, 1, -8, 4), (9, 3, 13, 1, 9, 5), (0, -3, 12, 3, 0, -5)], 6, 9, ramp=POWDER, flat=.9, freq=5)
    for i in range(30):
        a, d, L = g.uniform(0, TAU), g.uniform(10, 36), g.uniform(7, 16); e = ease(k / 10)
        if k < L: f.dot(math.cos(a) * d * e + 2 * math.sin(k * .7 + i), math.sin(a) * d * e * .7 - k * k * .09, POWDER[2 if k < L * .55 else 1], 2 if i % 4 == 0 and k < L * .4 else 1)

@fx("hood_sweep", 176, 64, 124, 26, 12, note="Tudung menyapu lantai. Mengikuti tudung, debu tertinggal di belakangnya")
def _(f, k, N):
    ax = 52 - f.x; n = NZ[2].fbm((f.x + k * 7) / 9, f.y / 6, k * .2)                # 0 di bibir depan, membesar ke belakang
    reach = 150 * ease((k + 1) / 5); fade = max(0, (k - 6) / 6)
    hgt = (8 + 30 * np.clip(ax / 80, 0, 1)) * (1 - np.clip(ax / reach, 0, 1)) * (.35 + n * 1.35) * (1 - fade * .6)
    u = np.where((ax > 0) & (ax < reach) & (f.y > -24), 1 - (f.y + 24) / np.maximum(hgt, .1), -1)
    f.paint(u - n * .25 - fade * .8 + .06, ASH[:3], [0, .24, .5])
    if k < 9: Sparks(104, 12, (1.7, 2.7), (5, 10), (4, 8), grav=.5, at=(46, -22), ramp=ASH, start=k // 3 * 2).draw(f, k)

@fx("ash_spit", 64, 64, 32, 22, 8, note="Cinder Spitter meludah. Pivot di tengah badannya, mulutnya di atas")
def _(f, k, N):
    dust(f, k, [(-5, 12, 8, 0, -8, 8), (5, 12, 8, 0, 8, 8), (0, 15, 8, 1, 0, 13)], 7, 7, flat=.9, freq=4)
    if k < 2: splat(f, [11, 15][k], 5 + k, cy=11, ramp=COLD, n=7, core=.3)

@fx("ash_burst", 72, 64, 36, 32, 10, note="Gumpalan abu pecah mengenai dinding, lantai, atau Kindler")
def _(f, k, N):
    dust(f, k, [(-5, 0, 11, 1, -11, 4), (6, 1, 11, 1, 11, 5), (0, 5, 10, 2, 0, 9)], 8, 8, flat=.9, freq=5)
    if k < 2: splat(f, [16, 21][k], 6 + k, ramp=COLD, n=8, core=[.45, .25][k])
    chips(f, k, 11, 8, (0, TAU), (3, 7), (5, 9), -26, size=(1.2, 2.6), at=(0, 0))

@fx("snuff_wave", 256, 256, 128, 128, 12, note="Semua api arena padam: gelombang dingin dari tudung")
def _(f, k, N):
    r = 22 + 96 * ease((k + 1) / 10); w = 15 * (1 - k / 14)
    n = NZ[1].fbm(np.cos(f.t) * 5 + 9, np.sin(f.t) * 5 + 9, f.r / 13 - k * .5)
    side = np.where(f.r > r, (f.r - r) / (w * .35), (r - f.r) / w)                  # tajam di depan, berkabut di belakang
    f.paint((1 - side) + (n - .5) * 1.5 - k * .06, COLD, [.08, .42, .8 + k * .03])
    if k < 2: splat(f, [30, 46][k], 15, ramp=COLD, n=13, core=.2)
    Sparks(105, 26, (0, TAU), (9, 15), (6, 11), grav=0, start=1, r0=26, ramp=COLD).draw(f, k)

# ---- Benturan setiap senjata. Taper memakai "hit". ----
@fx("hit_twin", 80, 80, 40, 40, 6, note="Twin Sparks kena: dua goresan tipis bersilang")
def _(f, k, N):
    for i, a in enumerate((.75, -.75)):
        q = k - i                                      # goresan kedua menyusul satu frame
        if not 0 <= q < 4: continue
        u = f.x * math.cos(a) + f.y * math.sin(a); s = np.abs(-f.x * math.sin(a) + f.y * math.cos(a))
        L = [22, 32, 30, 22][q]; w = [4.5, 4, 2.6, 1.4][q]
        f.paint(1 - np.abs(u) / L - s / w, FIRE[2:], [0, .15, .4])
    Sparks(141, 9, (0, TAU), (5, 9), (2, 5), grav=.1, r0=5).draw(f, k)

@fx("hit_match", 176, 64, 40, 32, 7, note="Long Match kena: tembus lurus ke belakang sasaran")
def _(f, k, N):
    if k < 2: star(f, [17, 11][k], [4, 3][k])
    thrust(f, k, N, 124, [8, 8, 7, 5, 4, 3, 2][k], 4, x0=-14)
    Sparks(142, 10, (-.22, .22), (8, 15), (3, 6), grav=.05, r0=8, at=(20, 0)).draw(f, k)

@fx("hit_ladle", 192, 160, 84, 76, 10, note="Wax Ladle kena: hantaman lebar dan lilin yang terciprat")
def _(f, k, N):
    if k < 3: splat(f, [34, 48, 40][k], 61 + k, n=9, core=[.5, .4, .24][k])
    if 1 <= k < 8: broken_ring(f, 26 + 36 * ease((k - 1) / 6), [6, 5, 4, 3, 2.5, 2, 1.5][k - 1], 3, .8 - k * .06, squash=.75)
    wax(f, k, 143, 16, (6, 0), start=0)

def main():
    os.makedirs(OUT, exist_ok=True); meta = {}
    if ONLY: meta = json.load(open(f"{OUT}/vfx.json"))["effects"]
    for name, (w, h, px, py, n, fps, loop, layer, note, fn) in FX.items():
        if ONLY and name not in ONLY: continue
        sheet = np.zeros((h * K, w * K * n, 4), np.uint8); big = w * K
        for k in range(n):
            f = Frame(w, h, px, py); fn(f, k, n); sheet[:, k * big:(k + 1) * big] = f.a
        while n > 1 and (sheet[:, (n - 1) * big:n * big, 3] > 0).sum() < 8 * K * K: n -= 1
        sheet = sheet[:, :n * big]
        rim = [k for k in range(n) for c in [sheet[:, k * big:(k + 1) * big, 3]] if (c[0].sum() + c[:, 0].sum() + c[:, -1].sum()) > 255 * 12 * K]
        if rim: print("menyentuh tepi:", name, rim)
        save_png(sheet, f"{OUT}/fx_{name}.png")
        meta[name] = dict(file=f"fx_{name}.png", cell=[w * K, h * K], frames=n, fps=fps, loop=loop, pivotPixels=[px * K, py * K],
                          pivot=[round(px / w, 5), round(py / h, 5)], seconds=round(n / fps, 3), note=note)
    json.dump(dict(pixelsPerUnit=32 * K, facing="right", effects=meta), open(f"{OUT}/vfx.json", "w"), indent=1, ensure_ascii=False)
    print(len(meta), "efek")
if __name__ == "__main__": main()
