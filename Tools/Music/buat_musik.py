"""Musik Wickbound. Not disusun di sini, dimainkan dengan sampel FluidR3 GM (Frank Wen, lisensi MIT).
Butuh: fluidsynth, ffmpeg, numpy, scipy, mido. Jalankan: python3 buat_musik.py [nama ...]"""
import os, subprocess, sys, random, warnings; warnings.simplefilter('ignore')
from concurrent.futures import ThreadPoolExecutor
import numpy as np, mido
from scipy.io import wavfile
from scipy.signal import fftconvolve, butter, sosfilt
SF = "/usr/share/sounds/sf2/FluidR3_GM.sf2"; SR = 48000; TMP = "/tmp/mus"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "ogg")
GUITAR, PIANO, CELESTA, BOX, HARP, CELLO, BASS, TREM, PIZZ, TIMP, STR, CHOIR, HORN, TUBE, TAIKO, MARC = \
    24, 0, 8, 10, 46, 42, 43, 44, 45, 47, 49, 52, 60, 14, 116, 48
# Tema (nada relatif D4 = 62), panjang dalam ketukan 4/4.
TEMA = [[(62,1.5),(64,.5),(65,2)], [(64,1),(60,1),(57,2)], [(58,1.5),(60,.5),(62,2)], [(69,4)],
        [(67,1.5),(65,.5),(64,2)], [(65,1),(62,1),(58,2)], [(64,1),(65,1),(61,2)], [(62,4)]]
C = {"Dm":(38,(62,65,69)), "Am":(33,(60,64,69)), "Bb":(34,(58,62,65)), "F":(41,(60,65,69)), "C":(36,(60,64,67)),
     "Gm":(43,(58,62,67)), "A":(33,(61,64,69)), "D":(38,(62,66,69)), "G":(43,(59,62,67))}
AKOR_A = "Dm Am Bb F C Bb A Dm".split()
AKOR_B = "Gm Dm Bb F Gm Dm A A".split()

class Lagu:
    def __init__(s, bpm, bar, beat=4, key=0, seed=1):
        s.bpm, s.bar, s.beat, s.key, s.n = bpm, bar, beat, key, {}
        s.r = random.Random(seed); s.spb = 60 / bpm; s.len = bar * beat * s.spb
    def nada(s, stem, prog, t, p, d, v, geser=True, human=.012):
        """t dan d dalam ketukan."""
        t0 = max(0, t * s.spb + s.r.gauss(0, human)) if human else t * s.spb
        v = int(np.clip(v + s.r.gauss(0, 4), 8, 120))
        s.n.setdefault(stem, []).append((t0, d * s.spb, prog, p + (s.key if geser else 0), v))
    def tema(s, stem, prog, bar, potong, v, okt=0, legato=1.0):
        f = s.beat / 4
        for i in potong:
            t = (bar + i - potong[0]) * s.beat
            for p, d in TEMA[i]:
                s.nada(stem, prog, t, p + okt, d * f * legato, v + (5 if d >= 2 else 0)); t += d * f
    def pad(s, stem, prog, bar, akor, v, okt=0, panjang=1):
        for i, a in enumerate(akor):
            for p in C[a][1]: s.nada(stem, prog, (bar + i * panjang) * s.beat, p + okt, s.beat * panjang * 1.02, v)
    def bass(s, stem, prog, bar, akor, v, okt=0):
        for i, a in enumerate(akor): s.nada(stem, prog, (bar + i) * s.beat, C[a][0] + okt, s.beat * .97, v)
    def petik(s, stem, prog, bar, akor, v, pola, okt=0, isi=1.0):
        for i, a in enumerate(akor):
            ns = [C[a][0] + 12, *C[a][1], C[a][1][0] + 12]
            for t, k in pola:
                if s.r.random() < isi:
                    s.nada(stem, prog, (bar + i) * s.beat + t, ns[k] + okt, 2.2, v + (6 if t == 0 else 0))
    def ostinato(s, stem, prog, bar, akor, v, langkah=.5, okt=12, pola=(0, 0, 7, 0, 0, 12, 7, 0)):
        for i, a in enumerate(akor):
            for k in range(int(s.beat / langkah)):
                p = C[a][0] + okt + pola[k % len(pola)]
                s.nada(stem, prog, (bar + i) * s.beat + k * langkah, p, langkah * .6, v + (12 if k % 4 == 0 else 0), human=.006)
    def pukul(s, stem, prog, bar, jumlah, pola, nada=36, isi=1.0):
        for b in range(jumlah):
            for t, v in pola:
                if v > 70 or s.r.random() < isi:
                    s.nada(stem, prog, (bar + b) * s.beat + t, nada, 1.5, v, geser=False, human=.006)

def midi(events, path, ulang, panjang):
    m = mido.MidiFile(ticks_per_beat=960); tr = mido.MidiTrack(); m.tracks.append(tr)
    progs = sorted({e[2] for e in events}); ch = {p: (i if i < 9 else i + 1) for i, p in enumerate(progs)}
    # Nada yang sama tidak boleh dimatikan oleh ujung nada sebelumnya, jadi nada lama dipotong lebih dulu.
    ev = sorted((t + u * panjang, d, p, n, v) for u in range(ulang) for t, d, p, n, v in events); next_on = {}
    for i in range(len(ev) - 1, -1, -1):
        t, d, p, n, v = ev[i]; k = next_on.get((p, n))
        if k is not None: d = max(.02, min(d, k - t - .004))
        ev[i] = (t, d, p, n, v); next_on[p, n] = t
    msgs = [(0, 0, mido.Message("program_change", channel=c, program=p)) for p, c in ch.items()]
    msgs += [(0, 1, mido.Message("control_change", channel=c, control=10, value=v))
             for c, v in zip(ch.values(), [64, 50, 78, 42, 86, 58, 70, 64, 64])]
    for t, d, p, n, v in ev:
        msgs += [(t, 3, mido.Message("note_on", channel=ch[p], note=n, velocity=v)),
                 (t + d, 2, mido.Message("note_off", channel=ch[p], note=n))]
    last = 0
    for t, _, x in sorted(msgs, key=lambda q: (q[0], q[1])):
        k = round(t * 1920); tr.append(x.copy(time=k - last)); last = k   # 120 bpm, 960 tik
    m.save(path)

def ruang(detik=2.6, gelap=3200):
    r = np.random.default_rng(3); n = int(detik * SR); t = np.arange(n) / SR
    ir = r.normal(size=(n, 2)) * np.exp(-t * 6.9 / detik)[:, None] * np.minimum(1, t / .02)[:, None]
    ir = sosfilt(butter(2, [160, gelap], "band", fs=SR, output="sos"), ir, axis=0)
    return ir / np.sqrt((ir ** 2).sum(0))
IR = ruang()

def render(nama, L, stem, loop, lufs, basah=.32, ekor=5):
    f = f"{TMP}/{nama}_{stem}"; u = 2 if loop else 1
    midi(L.n[stem], f + ".mid", u, L.len)
    subprocess.run(["fluidsynth", "-ni", "-q", "-R", "0", "-C", "0", "-g", "0.5", "-r", str(SR), "-O", "float",
                    "-T", "wav", "-F", f + ".raw.wav", SF, f + ".mid"], check=True, capture_output=True)
    x = wavfile.read(f + ".raw.wav")[1].astype(np.float32); N = round(L.len * SR)
    tot = u * N + ekor * SR; x = np.pad(x[:tot], ((0, max(0, tot - len(x))), (0, 0)))
    w = np.stack([fftconvolve(x[:, c], IR[:, c])[:tot] for c in (0, 1)], 1)
    y = x * (1 - basah * .4) + w * basah
    y = sosfilt(butter(2, 32, "high", fs=SR, output="sos"), y, axis=0)
    if loop:                                     # putaran kedua sudah memuat gema putaran pertama
        k = int(.06 * SR); f1 = np.linspace(0, 1, k)[:, None]; sblm = y[N - k:N].copy()
        y = y[N:2 * N].copy(); y[-k:] = y[-k:] * (1 - f1) + sblm * f1   # sambungan tanpa bunyi klik
    else: y[-3 * SR:] *= np.linspace(1, 0, 3 * SR)[:, None] ** 1.5
    wavfile.write(f + ".wav", SR, y.astype(np.float32))
    e = subprocess.run(["ffmpeg", "-hide_banner", "-i", f + ".wav", "-af", "ebur128", "-f", "null", "-"], capture_output=True, text=True).stderr
    I = float(e.rsplit("I:", 1)[1].split("LUFS")[0]); y *= 10 ** ((lufs - I) / 20)
    p = np.abs(y).max()
    if p > .8: y = np.where(np.abs(y) > .6, np.sign(y) * (.6 + .25 * np.tanh((np.abs(y) - .6) / .25)), y)
    wavfile.write(f + ".wav", SR, y.astype(np.float32))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", f + ".wav", "-c:a", "libvorbis", "-q:a", "5",
                    f"{OUT}/{nama}_{stem}.ogg" if len(L.n) > 1 else f"{OUT}/{nama}.ogg"], check=True)
    return f"{nama}_{stem}: {len(y)/SR:.2f}s puncak {np.abs(y).max():.2f}"

P8 = [(0,0),(1,2),(1.5,3),(2.5,1),(3,4)]; P6 = [(0,0),(1,1),(1.5,2),(2,3)]
def judul():
    L = Lagu(66, 24, seed=2); A = AKOR_A + AKOR_B + AKOR_A
    L.pad("m", STR, 0, A, 34, -12); L.bass("m", CELLO, 8, A[8:], 40, 12)
    L.petik("m", GUITAR, 0, A, 52, P8, isi=.85)
    L.tema("m", GUITAR, 4, [0,1], 74, 12); L.tema("m", CELLO, 12, [4,5], 58, 0); L.tema("m", GUITAR, 16, [0,1,2,3], 76, 12)
    return L, True, {"m": -21}
def pembuka():
    # Lima adegan, masing-masing 9 detik (6 ketukan pada 40 bpm).
    L = Lagu(40, 5, beat=6, seed=3)
    for i, a in enumerate(["Dm","Bb","Gm","A","Dm"]):
        if i != 3: L.pad("m", STR, i, [a], 38 + 6 * (i < 3), -12)
        L.bass("m", BASS, i, [a], 46, 12)
    for t, p in [(1,74),(2,76),(2.6,77),(4,76)]: L.nada("m", GUITAR, t, p, 2, 72)
    for t, p in [(6,69),(7,70),(7.7,72),(8.4,74),(9.2,77),(10.2,81)]: L.nada("m", GUITAR, t, p, 2, 74); L.nada("m", CELLO, t, p-12, 1, 54)
    for t in (12, 13.5, 15, 16.5): L.nada("m", TUBE, t, 50, 4, 78); L.nada("m", TIMP, t, 38, 2, 74)
    L.pad("m", CHOIR, 2, ["Gm"], 50, 0)
    for t, p in [(19,81),(21,76),(23,73)]: L.nada("m", CELESTA, t, p, 3, 46)
    for t, p, v in [(25,62,60),(26,64,64),(26.7,65,70),(28,69,78)]: L.nada("m", GUITAR, t, p+12, 3, v)
    return L, False, {"m": -19}
def bawah():
    L = Lagu(84, 32, seed=4); A = (AKOR_A + AKOR_B) * 2
    L.pad("explore", STR, 0, A, 30, -12); L.bass("explore", CELLO, 0, A, 34, 12)
    L.petik("explore", GUITAR, 0, A, 50, P8, isi=.62)
    L.tema("explore", GUITAR, 8, [4,5], 68, 12); L.tema("explore", GUITAR, 16, [0,1], 70, 12); L.tema("explore", CELLO, 26, [2,3], 48)
    L.ostinato("combat", PIZZ, 0, A, 72); L.ostinato("combat", CELLO, 0, A, 58, okt=0)
    L.pukul("combat", TAIKO, 0, 32, [(0,96),(1.5,64),(2,82),(3,58),(3.5,70)], 40, .8)
    L.pad("combat", TREM, 16, A[16:], 40, 0); L.pukul("combat", TIMP, 7, 1, [(2,70),(2.5,76),(3,84),(3.5,92)], 38); L.pukul("combat", TIMP, 23, 1, [(2,70),(2.5,76),(3,84),(3.5,92)], 38)
    return L, True, {"explore": -24, "combat": -22}
def tengah():   # waltz untuk Moth Loft dan Candlemakers' Row
    L = Lagu(100, 48, beat=3, key=5, seed=5); A = (AKOR_A + AKOR_B + AKOR_A) * 2
    L.pad("explore", STR, 0, A, 28, -12)
    for i, a in enumerate(A):
        L.nada("explore", HARP, i*3, C[a][0]+12, 2.5, 52)
        for k in (1, 2):
            if L.r.random() < .75: L.nada("explore", HARP, i*3+k, C[a][1][k], 1.2, 38)
    L.tema("explore", BOX, 4, [0,1,2], 50, 12); L.tema("explore", CELESTA, 16, [0,1,2,3], 46, 12); L.tema("explore", CELLO, 28, [4,5], 50); L.tema("explore", BOX, 40, [4,5,6], 50, 12)
    L.ostinato("combat", PIZZ, 0, A, 74, pola=(0,7,12,7,12,7)); L.ostinato("combat", CELLO, 0, A, 58, okt=0, pola=(0,0,0,7,0,0))
    L.pukul("combat", TAIKO, 0, 48, [(0,98),(1,60),(1.5,66),(2,80)], 42, .8); L.pad("combat", TREM, 24, A[24:], 40)
    return L, True, {"explore": -24, "combat": -22}
def atas():
    L = Lagu(76, 32, key=-2, seed=6); A = (AKOR_B + AKOR_A) * 2
    L.pad("explore", CHOIR, 0, A, 32); L.pad("explore", STR, 0, A, 34, -12); L.bass("explore", BASS, 0, A, 44, 0)
    L.tema("explore", PIANO, 8, [0,1,2,3], 50, 12); L.tema("explore", CELLO, 18, [2,3], 54); L.tema("explore", PIANO, 24, [4,5,6], 48, 12)
    L.ostinato("combat", MARC, 0, A, 62, okt=12); L.ostinato("combat", PIZZ, 0, A, 66, okt=0)
    L.pukul("combat", TAIKO, 0, 32, [(0,102),(.75,62),(1.5,78),(2,92),(2.75,62),(3.5,76)], 38, .85)
    L.tema("combat", HORN, 16, [0,1,2,3], 56, -12); L.pukul("combat", TIMP, 15, 1, [(2,74),(2.5,80),(3,88),(3.5,96)], 36)
    return L, True, {"explore": -24, "combat": -21.5}
def kejar():
    L = Lagu(144, 48, key=0, seed=7); A = ["Dm","Dm","Bb","Bb","Gm","Gm","A","A"] * 6
    L.ostinato("m", MARC, 0, A, 66); L.ostinato("m", CELLO, 0, A, 64, okt=0)
    L.pukul("m", TAIKO, 0, 48, [(0,104),(1,66),(1.5,80),(2,94),(3,72),(3.5,84)], 38, .85)
    L.pad("m", TREM, 16, A[16:], 48)
    for b in (8, 24, 40): L.tema("m", HORN, b, [0,1,2,3], 66, 0)
    for b in (15, 31, 47): L.pukul("m", TIMP, b, 1, [(k/2, 66+4*k) for k in range(8)], 38)
    return L, True, {"m": -20}
def lorong():   # Hall of Kindlers: hampir sunyi
    L = Lagu(56, 16, key=-2, seed=8); A = AKOR_B + AKOR_A
    L.pad("m", CHOIR, 0, A, 30, -12); L.bass("m", CELLO, 0, A, 36, 0)
    for i in range(0, 16, 2): L.nada("m", PIANO, i*4+1, C[A[i]][1][i//2 % 3]+12, 5, 42)
    L.tema("m", GUITAR, 10, [2,3], 58, 12)
    return L, True, {"m": -26}
def boss():
    L = Lagu(126, 48, key=-2, seed=9); A = ["Dm","Dm","Bb","A","Dm","Gm","Bb","A"] * 6
    L.ostinato("fase1", MARC, 0, A, 66); L.ostinato("fase1", CELLO, 0, A, 62, okt=0)
    L.pukul("fase1", TAIKO, 0, 48, [(0,106),(1.5,72),(2,96),(2.5,64),(3.5,82)], 38, .85)
    for b in range(0, 48, 4): L.nada("fase1", TUBE, b*4, 50, 6, 66)
    L.tema("fase1", HORN, 8, [0,1,2,3], 66, -12); L.tema("fase1", HORN, 32, [4,5,6,7], 68, -12); L.pad("fase1", TREM, 16, A[16:32], 46)
    # Fase gelap: denyut rendah dan paduan suara, seluruhnya bisa berdiri sendiri.
    L.pad("fase2", CHOIR, 0, A, 58); L.pad("fase2", STR, 0, A, 46, -12); L.bass("fase2", BASS, 0, A, 64, 0)
    L.pukul("fase2", TIMP, 0, 48, [(0,92),(.5,74),(2,86),(2.5,70)], 36, .9)
    L.ostinato("fase2", PIZZ, 0, A, 64); L.tema("fase2", CELESTA, 16, [0,1,2,3], 60, 12); L.tema("fase2", CELLO, 32, [0,1,2,3,4,5,6,7], 76, 0)
    for b in range(0, 48, 8): L.nada("fase2", TUBE, b*4, 38, 8, 80)
    return L, True, {"fase1": -19.5, "fase2": -20.5}
def akhir():    # satu-satunya tempat tema terdengar utuh, ditutup di D mayor
    L = Lagu(69, 21, seed=10); A = AKOR_A + AKOR_A[:7] + ["D","G","D","G","D","D"]
    L.petik("m", GUITAR, 0, A, 54, P8); L.tema("m", GUITAR, 0, range(8), 80, 12)
    L.pad("m", STR, 4, A[4:], 42, -12); L.tema("m", CELLO, 8, range(8), 70); L.tema("m", GUITAR, 8, range(8), 74, 12)
    L.pad("m", CHOIR, 8, A[8:], 40); L.bass("m", BASS, 8, A[8:], 54, 0)
    for t, p in [(66,78),(67,79),(68,81),(74,78),(75,76),(76,74)]: L.nada("m", GUITAR, t, p, 4, 70)
    return L, False, {"m": -18.5}

LAGU = dict(title=judul, intro=pembuka, lower=bawah, middle=tengah, upper=atas, chase=kejar, hall=lorong, boss=boss, ending=akhir)
if __name__ == "__main__":
    os.makedirs(TMP, exist_ok=True); os.makedirs(OUT, exist_ok=True); kerja = []
    for n in sys.argv[1:] or LAGU:
        L, loop, stems = LAGU[n]()
        kerja += [(n, L, s, loop, v) for s, v in stems.items()]
    with ThreadPoolExecutor(3) as ex:
        for r in ex.map(lambda a: render(*a), kerja): print(r, flush=True)
