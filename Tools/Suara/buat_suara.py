"""Membuat semua suara Wickbound dari nol: hanya gelombang sinus dan derau (noise).

Jalankan dari folder proyek:   python3 Tools/Suara/buat_suara.py
Hasilnya ditulis ke Assets/Audio. Tidak ada rekaman atau aset dari pihak lain.
Angka acaknya memakai benih tetap, jadi hasilnya selalu sama.
"""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 44100
OUT = Path(__file__).resolve().parents[2] / "Assets" / "Audio"


# ---------- Bahan dasar. Semuanya daftar angka, kira-kira antara -1 dan 1 ----------

def tone(seconds, start, end=None, curve=1.0):
    """Sinus yang nadanya bergeser dari start ke end (Hz)."""
    end = start if end is None else end
    count, phase, out = int(seconds * RATE), 0.0, []
    for i in range(count):
        t = (i / count) ** curve
        phase += 2 * math.pi * start * (end / start) ** t / RATE
        out.append(math.sin(phase))
    return out


def noise(seconds, low=20, high=8000, high_end=None):
    """Derau yang hanya berisi frekuensi antara low dan high. Batas atasnya boleh bergeser."""
    count, a, a2, b, out = int(seconds * RATE), 0.0, 0.0, 0.0, []
    high_end = high if high_end is None else high_end
    kb = 1 - math.exp(-2 * math.pi * low / RATE)
    for i in range(count):
        cut = high * (high_end / high) ** (i / count)
        ka = 1 - math.exp(-2 * math.pi * cut / RATE)
        a += ka * (random.uniform(-1, 1) - a)
        a2 += ka * (a - a2)
        b += kb * (a2 - b)
        out.append(a2 - b)
    return level(out, 1.0)


def crackle(seconds, per_second, low=1500, high=7000):
    """Letupan kecil seperti api atau arang."""
    out = [0.0] * int(seconds * RATE)
    for _ in range(int(seconds * per_second)):
        length = random.uniform(0.002, 0.012)
        pop = fade(noise(length, low, high), 0.0005, length * 0.4)
        add(out, pop, random.uniform(0, seconds - length), random.uniform(0.2, 1))
    return out


def fade(sound, attack, decay):
    """Volume naik selama attack detik, lalu meluruh. decay kecil = cepat hilang."""
    return [s * min(1, i / RATE / max(attack, 1e-4)) * math.exp(-max(0, i / RATE - attack) / decay)
            for i, s in enumerate(sound)]


def swell(sound, power=2.0):
    """Volume naik terus sampai akhir: dipakai untuk aba-aba."""
    return [s * (i / len(sound)) ** power for i, s in enumerate(sound)]


def add(base, sound, at=0.0, volume=1.0):
    first = int(at * RATE)
    for i, s in enumerate(sound):
        if first + i < len(base):
            base[first + i] += s * volume


def mix(seconds, *layers):
    """Tiap lapisan: (suara, volume) atau (suara, volume, mulai di detik ke-)."""
    out = [0.0] * int(seconds * RATE)
    for layer in layers:
        add(out, layer[0], layer[2] if len(layer) > 2 else 0.0, layer[1])
    return out


def level(sound, peak):
    top = max(abs(s) for s in sound) or 1.0
    return [s * peak / top for s in sound]


def pluck(seconds, frequency, brightness=0.5):
    """Petikan senar (Karplus-Strong), untuk rasa gitar."""
    size = int(RATE / frequency)
    string = [random.uniform(-1, 1) for _ in range(size)]
    out, i = [], 0
    for _ in range(int(seconds * RATE)):
        out.append(string[i])
        following = string[(i + 1) % size]
        string[i] = 0.9985 * (brightness * string[i] + (1 - brightness) * following)
        i = (i + 1) % size
    return level(out, 1.0)


# ---------- Suara Kindler ----------

def lompat():
    return mix(0.20, (fade(noise(0.2, 300, 1500, 3500), 0.01, 0.05), 0.7),
               (fade(tone(0.2, 190, 330), 0.005, 0.06), 0.4))


def mendarat():
    return mix(0.22, (fade(tone(0.22, 120, 55), 0.002, 0.05), 0.9),
               (fade(noise(0.22, 80, 1200, 300), 0.002, 0.04), 0.5))


def dash():
    # Desis sumbu singkat.
    return mix(0.30, (fade(noise(0.3, 900, 7000, 2200), 0.015, 0.08), 0.9),
               (fade(tone(0.3, 260, 120), 0.01, 0.07), 0.25), (crackle(0.25, 60), 0.3))


def strike():
    return mix(0.16, (fade(noise(0.16, 700, 2500, 6000), 0.03, 0.035), 1.0))


def strike_kena():
    # Ketukan kering seperti kayu dan arang.
    return mix(0.20, (fade(tone(0.2, 420, 300), 0.001, 0.025), 0.8),
               (fade(tone(0.2, 910, 800), 0.001, 0.012), 0.4),
               (fade(noise(0.2, 400, 5000), 0.001, 0.015), 0.6), (crackle(0.18, 90), 0.35))


def burst():
    # Dentum rendah dan percikan tinggi.
    return mix(1.10, (fade(tone(1.1, 130, 34, 0.5), 0.003, 0.30), 1.0),
               (fade(noise(1.1, 60, 5000, 250), 0.002, 0.16), 0.8),
               (fade(crackle(1.0, 110, 2500, 9000), 0.01, 0.30), 0.5, 0.05))


def terluka():
    return mix(0.35, (fade(tone(0.35, 340, 130), 0.003, 0.09), 0.7),
               (fade(noise(0.35, 1200, 7000), 0.001, 0.03), 0.8), (crackle(0.3, 50), 0.4))


def padam():
    # Api mati: desis panjang yang makin gelap, dan nada yang turun.
    return mix(1.00, (fade(noise(1.0, 400, 6000, 500), 0.02, 0.30), 0.8),
               (fade(tone(1.0, 220, 70), 0.02, 0.35), 0.5))


def terbentuk():
    # Kebalikan padam: nada naik, lalu api menyala.
    return mix(0.90, (swell(tone(0.45, 110, 330), 1.2), 0.35),
               (fade(noise(0.4, 500, 1500, 6000), 0.05, 0.12), 0.7, 0.42),
               (fade(tone(0.45, 330), 0.01, 0.16), 0.35, 0.42), (crackle(0.4, 50), 0.3, 0.45))


# ---------- Suara dunia ----------

def tungku_istirahat():
    return mix(1.60, (fade(noise(1.6, 120, 900, 2500), 0.25, 0.35), 0.5),
               (fade(pluck(1.6, 220.0), 0.001, 0.6), 0.5), (fade(pluck(1.45, 329.6), 0.001, 0.6), 0.4, 0.15),
               (crackle(1.4, 30), 0.35, 0.1))


def simpul_pecah():
    # Jelaga runtuh, lalu suar menyala dengan satu petikan panjang.
    return mix(2.20, (fade(noise(0.7, 80, 3500, 300), 0.002, 0.14), 0.9), (crackle(0.6, 120, 600, 4000), 0.6),
               (fade(pluck(2.0, 196.0), 0.001, 0.8), 0.7, 0.2))


def tungku_menyala():
    # Akhir game: api besar tumbuh, lalu akor yang utuh.
    fire = noise(3.6, 60, 500, 3000)
    fire = [s * math.sin(math.pi * i / len(fire)) for i, s in enumerate(fire)]
    layers = [(fire, 0.6), (fade(tone(1.5, 90, 40), 0.01, 0.5), 0.7)]
    for order, frequency in enumerate((146.8, 220.0, 293.7, 370.0, 440.0)):
        layers.append((fade(pluck(3.0, frequency), 0.001, 1.1), 0.45, 0.35 + 0.14 * order))
    return mix(3.60, *layers)


def ambience():
    # Angin rendah dan arang yang jarang meletup. Ujungnya dilebur ke awal supaya mulus diulang.
    seconds, blend = 10.0, 1.5
    wind = noise(seconds + blend, 50, 260)
    for i in range(len(wind)):
        wind[i] *= 0.7 + 0.3 * math.sin(2 * math.pi * i / RATE / 5.0)
    base = mix(seconds + blend, (wind, 1.0), (crackle(seconds + blend, 1.6, 900, 3500), 0.16))
    loop, extra = int(seconds * RATE), int(blend * RATE)
    for i in range(extra):
        # Akar kuadrat menjaga keras suara tetap rata selama peleburan.
        base[i] = base[i] * math.sqrt(i / extra) + base[loop + i] * math.sqrt(1 - i / extra)
    return base[:loop]


# ---------- Suara musuh: kering dan dingin. Aba-aba naik selama ancang-ancang ----------

def ashling_aba():
    return mix(0.60, (swell(noise(0.6, 300, 900, 3500)), 0.7), (swell(tone(0.6, 170, 420)), 0.5))


def ashling_serang():
    return mix(0.35, (fade(noise(0.35, 300, 4500, 900), 0.01, 0.10), 0.9), (fade(tone(0.35, 240, 90), 0.005, 0.09), 0.6))


def ngengat_aba():
    flutter = tone(0.5, 520, 980)
    flutter = [s * (0.55 + 0.45 * math.sin(2 * math.pi * 26 * i / RATE)) for i, s in enumerate(flutter)]
    return mix(0.50, (swell(flutter, 1.5), 0.6), (swell(noise(0.5, 2000, 7000)), 0.4))


def ngengat_serang():
    return mix(0.35, (fade(noise(0.35, 1200, 8000, 2500), 0.02, 0.10), 0.8), (fade(tone(0.35, 900, 300), 0.01, 0.09), 0.4))


def snuffer_aba():
    # Logam berat yang diangkat.
    metal = mix(0.70, (tone(0.7, 92, 138), 1.0), (tone(0.7, 219, 331), 0.4), (tone(0.7, 397, 590), 0.2))
    return mix(0.70, (swell(metal, 1.3), 0.7), (swell(noise(0.7, 100, 600, 1800)), 0.4))


def snuffer_sapu():
    return mix(0.45, (fade(noise(0.45, 120, 2500, 700), 0.06, 0.13), 1.0), (fade(tone(0.45, 150, 80), 0.03, 0.14), 0.6))


def snuffer_hantam():
    # Bunyi lonceng tudung: beberapa nada yang tidak selaras.
    layers = [(fade(tone(1.4, 95, 38, 0.6), 0.002, 0.20), 1.0), (fade(noise(1.4, 60, 3000, 200), 0.001, 0.09), 0.7)]
    for frequency, volume, decay in ((141, 0.35, 0.45), (233, 0.25, 0.35), (377, 0.18, 0.22), (611, 0.10, 0.14)):
        layers.append((fade(tone(1.4, frequency), 0.002, decay), volume))
    return mix(1.40, *layers)


# Nama file: (pembuat, puncak volume). Ambience lebih pelan karena terus terdengar.
SOUNDS = {
    "lompat": (lompat, 0.6), "mendarat": (mendarat, 0.7), "dash": (dash, 0.7),
    "strike": (strike, 0.6), "strike_kena": (strike_kena, 0.8), "burst": (burst, 0.9),
    "terluka": (terluka, 0.8), "padam": (padam, 0.8), "terbentuk": (terbentuk, 0.7),
    "tungku_istirahat": (tungku_istirahat, 0.7), "simpul_pecah": (simpul_pecah, 0.8),
    "tungku_menyala": (tungku_menyala, 0.8), "ambience": (ambience, 0.5),
    "ashling_aba": (ashling_aba, 0.7), "ashling_serang": (ashling_serang, 0.7),
    "ngengat_aba": (ngengat_aba, 0.6), "ngengat_serang": (ngengat_serang, 0.6),
    "snuffer_aba": (snuffer_aba, 0.8), "snuffer_sapu": (snuffer_sapu, 0.8),
    "snuffer_hantam": (snuffer_hantam, 0.9),
}


def save(name, sound, peak):
    sound = level(sound, peak)
    if name != "ambience":
        # Ujung diturunkan ke nol selama 10 ms supaya tidak ada bunyi klik.
        tail = int(0.01 * RATE)
        for i in range(tail):
            sound[-1 - i] *= i / tail
    with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(b"".join(struct.pack("<h", int(s * 32767)) for s in sound))


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for number, (name, (build, peak)) in enumerate(SOUNDS.items()):
        random.seed(number)
        save(name, build(), peak)
        print("dibuat:", name)
