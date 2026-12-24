"""Merakit suara Wickbound dari rekaman asli berlisensi CC0. Tidak ada suara sintetis.

Jalankan:   python3 Tools/Suara/rakit_suara.py <folder sumber>
Folder sumber berisi rekaman yang sudah diubah ke WAV mono 16-bit 44100 Hz, dengan nama
<paket>__<judul>.wav. Daftar rekaman, pembuat, dan alamatnya ada di Assets/Audio/ASAL_SUARA.md.
Setiap suara adalah beberapa lapisan rekaman yang dipotong, diperlambat, disaring, dan diatur volumenya.
"""
import array
import math
import sys
import wave
from pathlib import Path

RATE = 44100
OUT = Path(__file__).resolve().parents[2] / "Assets" / "Audio"
SOURCE = Path(sys.argv[1])
used = {}  # suara -> rekaman yang dipakai, untuk catatan asal


def load(name):
    data = (SOURCE / f"{name}.wav").read_bytes()
    at = 12
    while data[at:at + 4] != b"data":
        at += 8 + int.from_bytes(data[at + 4:at + 8], "little")
    size = int.from_bytes(data[at + 4:at + 8], "little")
    samples = array.array("h", data[at + 8:at + 8 + size])
    return [s / 32768 for s in samples]


def filtered(sound, low=0, high=0):
    """Membuang frekuensi di bawah low dan di atas high (Hz), dua kali supaya lebih bersih."""
    for _ in range(2):
        if high:
            k, last, out = 1 - math.exp(-2 * math.pi * high / RATE), 0.0, []
            for s in sound:
                last += k * (s - last)
                out.append(last)
            sound = out
        if low:
            k, last, out = 1 - math.exp(-2 * math.pi * low / RATE), 0.0, []
            for s in sound:
                last += k * (s - last)
                out.append(s - last)
            sound = out
    return sound


def cut(name, volume=1.0, at=0.0, start=None, length=None, speed=1.0, low=0, high=0, fade_in=0.002, fade_out=0.05, swell=0.0):
    """Satu lapisan. Tanpa start, potongan dimulai tepat di awal bunyinya. speed 0.5 = lebih berat dan lambat.
    volume dihitung setelah puncaknya disamakan, supaya rekaman yang pelan dan keras setara."""
    sound = load(name)
    top = max(abs(s) for s in sound)
    if start is None:
        start = max(0, next(i for i, s in enumerate(sound) if abs(s) > top * 0.05) / RATE - 0.003)
    sound = sound[int(start * RATE):]
    if length:
        sound = sound[:int(length * speed * RATE) + 2]
    count = int((len(sound) - 1) / speed)
    sound = [sound[int(i * speed)] * (1 - i * speed % 1) + sound[int(i * speed) + 1] * (i * speed % 1) for i in range(count)]
    sound = filtered(sound, low, high)
    top = max(abs(s) for s in sound) or 1
    for i in range(count):
        gain = min(1, i / RATE / fade_in, (count - i) / RATE / fade_out)
        if swell:
            gain *= (i / count) ** swell
        sound[i] *= volume * gain / top
    return name, at, sound


def mix(*layers):
    out = [0.0] * max(int(at * RATE) + len(sound) for _, at, sound in layers)
    for _, at, sound in layers:
        first = int(at * RATE)
        for i, s in enumerate(sound):
            out[first + i] += s
    return out


def loop(sound, blend):
    """Ujung dilebur ke awal supaya bisa diulang tanpa jeda."""
    extra = int(blend * RATE)
    size = len(sound) - extra
    return [sound[i] * math.sqrt(i / extra) + sound[size + i] * math.sqrt(1 - i / extra) if i < extra else sound[i]
            for i in range(size)]


def loudest(sound):
    """Kerasnya bagian 50 ms yang paling keras: lebih dekat ke telinga daripada puncak."""
    size = int(0.05 * RATE)
    return max(math.sqrt(sum(s * s for s in sound[i:i + size]) / size) for i in range(0, max(1, len(sound) - size), size // 2))


def save(name, layers, target=0.22, peak=0.9, looped=0.0):
    sound = mix(*layers)
    if looped:
        sound = loop(sound, looped)
    gain = min(target / loudest(sound), peak / max(abs(s) for s in sound))
    used[name] = sorted({layer[0] for layer in layers})
    with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(array.array("h", [int(s * gain * 32767) for s in sound]).tobytes())


# ---------- Kindler ----------
CRACKS = ["metalwood__wood_cracking_01", "metalwood__wood_cracking_02", "metalwood__wood_cracking_04", "metalwood__wood_cracking_03"]

for i, (cloth, step) in enumerate([("rpg__cloth2", "rpg__footstep06"), ("rpg__cloth4", "rpg__footstep07"), ("rpg__cloth1", "rpg__footstep09")], 1):
    # Kain mantel terangkat dan kaki menolak lantai.
    save(f"lompat_{i}", [cut(cloth, 0.8, low=250, length=0.28, speed=1.15), cut(step, 0.45, length=0.12, speed=1.15)], 0.16)

for i, (step, grit) in enumerate([("rpg__footstep00", "breaking__bfh1_rock_falling_09"), ("rpg__footstep01", "breaking__bfh1_rock_falling_02"), ("rpg__footstep08", "breaking__bfh1_rock_falling_07")], 1):
    # Sepatu di batu, lalu kerikil kecil.
    save(f"mendarat_{i}", [cut(step, 1, speed=0.9), cut(grit, 0.22, 0.03, length=0.3), cut("rpg__cloth3", 0.25, low=200, length=0.2)], 0.22)

for i, (swish, start) in enumerate([("swishes__swish-7", 0.4), ("swishes__swish-9", 6.2), ("swishes__swish-8", 14.0)], 1):
    # Sumbu mendesis, badan melesat, api tertiup.
    save(f"dash_{i}", [cut(swish, 0.6, speed=0.8, low=150), cut("swishes__swish-12", 0.8, speed=0.4, low=150, fade_out=0.08), cut("sfx100__splash_01", 0.5, low=2500, length=0.26, fade_out=0.2),
                       cut("rpg__cloth1", 0.35, low=250, length=0.25), cut("fire__fire", 0.3, start=start, length=0.3, low=1500, fade_out=0.15)], 0.2)

for i, (swish, speed) in enumerate([("swishes__swish-4", 0.85), ("swishes__swish-3", 0.9), ("swishes__swish-10", 0.8)], 1):
    save(f"strike_{i}", [cut(swish, 1, speed=speed, fade_out=0.03), cut("rpg__cloth2", 0.25, low=400, length=0.16)], 0.17)

for i, (wood, crack) in enumerate([("metalwood__wood_hit_07", CRACKS[0]), ("metalwood__wood_hit_04", CRACKS[1]), ("metalwood__wood_hammer_01", CRACKS[2])], 1):
    # Ketukan kering seperti kayu dan arang.
    save(f"strike_kena_{i}", [cut(wood, 1, length=0.22), cut(crack, 0.55, 0.005), cut("breaking__bfh1_breaking_03", 0.2, 0.02, length=0.2)], 0.24)

# Dentum rendah, api menyambar, lalu percikan tinggi.
save("burst", [cut("sfx100__explosion", 1, speed=0.8, low=80, fade_out=0.3), cut("rpg__doorClose_4", 0.6, speed=0.5, high=400, fade_out=0.4),
               cut("swishes__swish-12", 0.7, speed=0.22, low=150, fade_out=0.2), cut("breaking__bfh1_breaking_01", 0.45, 0.03), cut(CRACKS[1], 0.35, 0.12), cut(CRACKS[0], 0.3, 0.26),
               cut(CRACKS[3], 0.25, 0.41), cut(CRACKS[2], 0.18, 0.62), cut("fire__fire", 0.45, 0.1, start=11.4, length=1.1, low=500, fade_out=0.7)], 0.32)

for i, (hit, crack) in enumerate([("breaking__bfh1_hit_06", "metalwood__wood_breaking_01"), ("breaking__bfh1_hit_07", "breaking__bfh1_wood_breaking_04"), ("breaking__bfh1_hit_08", "breaking__bfh1_wood_breaking_03")], 1):
    # Benturan tumpul, lilin retak.
    save(f"terluka_{i}", [cut(hit, 1), cut(crack, 0.5, 0.01, length=0.3), cut("rpg__cloth2", 0.2, 0.03, low=250)], 0.26)

# Api tertiup mati: hembusan, desis panjang, badan runtuh.
save("padam", [cut("swishes__swish-12", 0.8, speed=0.2, low=200, fade_in=0.05, fade_out=0.25), cut("swishes__swish-9", 0.35, speed=0.5, low=120), cut("sfx100__splash_01", 0.7, 0.08, low=1800, speed=0.7, fade_out=0.7),
               cut("rpg__dropLeather", 0.55, 0.38, speed=0.8), cut("rpg__cloth1", 0.35, 0.3, low=200)], 0.22)

# Kebalikannya: hembusan yang tumbuh, api menyambar, lalu derak.
save("terbentuk", [cut("swishes__swish-12", 0.7, speed=0.18, low=150, swell=0.7, fade_out=0.08), cut("swishes__swish-12", 0.8, 0.42, speed=0.3, low=150, fade_out=0.15), cut("swishes__swish-9", 0.4, 0.42, speed=0.7, low=120),
                   cut("fire__fire", 0.6, 0.4, start=11.4, length=0.9, low=500, fade_in=0.05, fade_out=0.6), cut("rpg__cloth1", 0.3, 0.1, low=200), cut(CRACKS[1], 0.25, 0.55)], 0.2)

save("tungku_istirahat", [cut("swishes__swish-12", 0.7, speed=0.22, low=150, fade_out=0.2), cut("fire__fire", 0.9, 0.12, start=11.3, length=1.9, low=300, fade_in=0.1, fade_out=1.0),
                          cut("metalwood__wood_misc_05", 0.3, 0.05), cut(CRACKS[3], 0.3, 0.4), cut(CRACKS[0], 0.25, 0.85), cut("rpg__cloth3", 0.3, 0.2, low=200)], 0.2)

# ---------- Dunia ----------
save("simpul_pecah", [cut("breaking__bfh1_rock_breaking_01", 1, speed=0.8), cut("breaking__bfh1_hit_02", 0.5, speed=0.9, low=70), cut("breaking__bfh1_falling_04", 0.45, 0.08, speed=0.8),
                      cut("breaking__bfh1_rock_falling_01", 0.45, 0.35, speed=0.85), cut("breaking__bfh1_rock_falling_09", 0.35, 0.7), cut("breaking__bfh1_rock_falling_06", 0.25, 1.05),
                      cut("swishes__swish-12", 0.4, 0.3, speed=0.18, low=150, fade_in=0.1, fade_out=0.25)], 0.28)

save("tungku_menyala", [cut("rpg__doorClose_3", 0.6, speed=0.6, low=60, fade_out=0.6), cut("swishes__swish-12", 0.8, 0.1, speed=0.12, low=120, fade_in=0.15, fade_out=0.4),
                        cut("fire__fire", 1, 0.2, start=10.8, length=4.2, low=250, fade_in=0.8, fade_out=2.2), cut("metal__bong1", 0.5, 0.5, speed=0.5, fade_out=1.5),
                        cut("metalwood__wood_breaking_01", 0.3, 0.7), cut(CRACKS[1], 0.3, 1.3), cut(CRACKS[3], 0.25, 2.1)], 0.26)

# Derak bara, dan api yang terdengar dekat saat Fading. Keduanya diulang.
save("derak_bara", [cut("fire__fire", v, start=s, length=7.0, low=1000, fade_in=0.001, fade_out=0.001) for s, v in ((1.0, 0.8), (8.0, 1), (15.0, 0.8), (22.0, 0.9))] +
     [cut(CRACKS[n % 4], 0.35, at) for n, at in enumerate((1.3, 2.1, 3.4, 4.0, 5.2, 5.6))], 0.14, 0.7, looped=1.0)
save("napas_api", [cut("fire__fire", 1, start=16.0, length=11.0, low=90, high=2500, fade_in=0.001, fade_out=0.001)], 0.14, 0.7, looped=1.5)

# ---------- Musuh. Aba-aba memuncak tepat saat serangan dimulai ----------
# Ashling 0,60 detik: arang yang retak makin rapat.
save("ashling_aba", [cut("sfx100__paper_04", 1, length=0.6, low=400, swell=0.8, fade_out=0.02)] +
     [cut(CRACKS[n % 4], 0.2 + 0.08 * n, at, length=0.12, speed=0.85) for n, at in enumerate([0.02, 0.17, 0.29, 0.38, 0.45, 0.5])], 0.2)
for i, (swish, crumble) in enumerate([("swishes__swish-9", "breaking__bfh1_breaking_03"), ("swishes__swish-7", "breaking__bfh1_breaking_02")], 1):
    save(f"ashling_serang_{i}", [cut("swishes__swish-13", 0.9, speed=0.25, low=150, fade_out=0.1), cut(swish, 0.6, speed=0.7, low=120), cut(crumble, 0.45, 0.02, length=0.35, speed=0.9)], 0.22)

# Pale Moth 0,50 detik: kepak sayap makin cepat.
save("ngengat_aba", [cut("wings__wings_flap_large", 0.4 + 0.15 * n, at, start=2.12, length=0.13, speed=2.0, low=150, fade_out=0.06) for n, at in enumerate([0.0, 0.14, 0.25, 0.33, 0.39])] +
     [cut("sfx100__paper_01", 0.2, length=0.5, low=1500, swell=1.5, fade_out=0.02)], 0.18)
for i, swish in enumerate(["swishes__swish-3", "swishes__swish-4"], 1):
    save(f"ngengat_serang_{i}", [cut("wings__wings_flap_large", 0.9, start=2.12, length=0.3, speed=1.7, low=200), cut(swish, 0.7, 0.03, speed=0.8), cut("sfx100__paper_01", 0.3, length=0.3, low=1000)], 0.2)

# The Snuffer 0,70 detik: tudung logam berat terseret naik.
save("snuffer_aba", [cut("metalwood__metal_sheet_03", 0.8, length=0.7, speed=0.6, swell=1.0, fade_out=0.03), cut("rpg__creak2", 0.7, length=0.7, speed=0.8, swell=0.6, fade_out=0.03),
                     cut("sfx100__metal_09", 0.35, speed=0.7)], 0.22)
save("snuffer_sapu", [cut("swishes__swish-13", 1, speed=0.18, low=120, fade_out=0.12), cut("swishes__swish-12", 0.7, 0.08, speed=0.25, low=120, fade_out=0.1), cut("metalwood__metal_sheet_06", 0.45, length=0.45, speed=0.8), cut("swishes__swish-9", 0.6, 0.06, speed=0.6, low=100)], 0.26)
# Dentang tudung di lantai batu, lalu pecahan batu.
save("snuffer_hantam", [cut("rpg__metalPot3", 0.8, speed=0.55, fade_out=0.4), cut("metal__bong1", 0.45, speed=0.45, length=1.8, fade_out=1.0), cut("sfx100__slam_02", 1, speed=0.7),
                        cut("rpg__doorClose_3", 0.8, speed=0.55, high=500), cut("breaking__bfh1_rock_falling_01", 0.35, 0.12), cut("breaking__bfh1_rock_falling_09", 0.25, 0.4)], 0.32)

for name, sources in used.items():
    print(f"{name}|{', '.join(sources)}")
