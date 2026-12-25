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


def cut(name, volume=1.0, at=0.0, start=None, length=None, speed=1.0, low=0, high=0, fade_in=0.002, fade_out=0.05, swell=0.0, lead=None, reverse=False):
    """Satu lapisan. Tanpa start, potongan dimulai tepat di awal bunyinya. speed 0.5 = lebih berat dan lambat.
    lead: potongan dimulai sekian detik sebelum puncaknya, supaya hantaman terdengar seketika.
    volume dihitung setelah puncaknya disamakan, supaya rekaman yang pelan dan keras setara."""
    sound = load(name)
    top = max(abs(s) for s in sound)
    if lead is not None:
        start = max(0, max(range(len(sound)), key=lambda i: abs(sound[i])) / RATE - lead)
    if start is None:
        start = max(0, next(i for i, s in enumerate(sound) if abs(s) > top * 0.05) / RATE - 0.003)
    sound = sound[int(start * RATE):]
    if length:
        sound = sound[:int(length * speed * RATE) + 2]
    count = int((len(sound) - 1) / speed)
    sound = [sound[int(i * speed)] * (1 - i * speed % 1) + sound[int(i * speed) + 1] * (i * speed % 1) for i in range(count)]
    if reverse:
        sound.reverse()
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


def save(name, layers, target=0.22, peak=0.9, looped=0.0, drive=0.0):
    """drive memadatkan puncak supaya hantaman terdengar tebal, bukan hanya lebih keras."""
    sound = mix(*layers)
    if drive:
        top = max(abs(s) for s in sound)
        sound = [math.tanh(drive * s / top) for s in sound]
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
    # Sepatu di batu, lalu kerikil kecil. Pelan, supaya pertarungan yang menonjol.
    save(f"mendarat_{i}", [cut(step, 1, speed=0.9), cut(grit, 0.22, 0.03, length=0.3), cut("rpg__cloth3", 0.25, low=200, length=0.2)], 0.15)

# ---------- Pertarungan ----------
# Tiap hantaman punya empat lapisan: ketukan tajam, bobot rendah, bahan, dan ekor pendek.
def snap(name="golok__golok_8", volume=0.6, at=0.0):
    """Ketukan logam di 10 ms pertama: yang membuat pukulan terasa seketika."""
    return cut(name, volume, at, lead=0.001, length=0.035, speed=0.7, low=900, high=9000, fade_in=0.0005, fade_out=0.025)


def weight(volume=0.7, at=0.0, name="pukul__hit37", speed=1.0, length=0.16):
    """Bobot rendah yang pendek, dari pukulan asli."""
    return cut(name, volume, at, lead=0.006, speed=speed, length=length, low=45, high=200, fade_in=0.001, fade_out=length * 0.7)


def punch(name, volume=1.0, at=0.0, speed=1.0, length=0.2):
    """Badan pukulan: bagian yang masih terdengar di speaker laptop."""
    return cut(name, volume, at, lead=0.004, speed=speed, length=length, low=170, high=6000, fade_in=0.001, fade_out=length * 0.6)


def blade(name, volume=1.0, at=0.0, speed=0.7, length=0.16, lead=0.02):
    """Bilah pedang. Diperlambat supaya tajam tanpa mendesis."""
    return cut(name, volume, at, lead=lead, speed=speed, length=length, low=700, high=8000, fade_in=0.002, fade_out=length * 0.6)


for i, (sword, swish) in enumerate([("pedang__sword.4", "swishes__swish-12"), ("pedang__sword.3", "swishes__swish-13"), ("pedang__sword.2", "swishes__swish-12")], 1):
    # Tebasan 1 cepat, 2 lebih tinggi, 3 paling berat dan panjang.
    early = 0.004 if i == 3 else 0.02  # rekaman ketiga naik pelan, jadi dipotong lebih dekat ke puncaknya
    save(f"tebas1_{i}", [blade(sword, 1, speed=0.62, length=0.17, lead=early), cut(swish, 0.9, speed=0.5, low=200, fade_out=0.05), snap(volume=0.15)], 0.24, drive=1.5)
    save(f"tebas2_{i}", [blade(sword, 1, speed=0.8, length=0.15, lead=early), cut(swish, 0.8, speed=0.62, low=250, fade_out=0.04), snap("golok__golok_9", 0.15)], 0.25, drive=1.5)
    save(f"tebas3_{i}", [blade(sword, 1, speed=0.45, length=0.28, lead=0.03), blade("pedang__sword.5", 0.5, 0.01, speed=0.6, length=0.24), cut("swishes__swish-7", 0.9, speed=0.7, low=120),
                         cut(swish, 0.8, speed=0.35, low=150), weight(0.35)], 0.32, drive=1.8)

for i, (body, tap, wood) in enumerate([("pukul__hit19", "golok__golok_8", "kayu__impactwood14"), ("pukul__hit36", "golok__golok_9", "kayu__impactwood11"), ("pukul__hit23", "golok__golok_7", "kayu__impactwood13")], 1):
    save(f"strike_kena_{i}", [snap(tap, 0.8), weight(0.6), punch(body, 1.0), punch(wood, 0.7, length=0.18), blade("pedang__sword.6", 0.5, length=0.16, lead=0.004)], 0.4, 0.95, drive=2.5)

for i, (body, wood, clash) in enumerate([("pukul__hit25", "kayu__impactwood09", "senjata__sword-knife-clash-29"), ("pukul__hit20", "kayu__impactwood24", "senjata__sword-knife-clash-20"), ("pukul__hit24", "kayu__impactwood22", "senjata__sword-knife-clash-22")], 1):
    # Pukulan ketiga: lebih rendah, lebih panjang, dengan dentang bilah dan serpihan.
    save(f"strike_berat_{i}", [snap(volume=0.9), weight(0.9, name="pukul__hit35", speed=0.85, length=0.28), punch(body, 1.0, speed=0.85, length=0.3), punch(wood, 0.8, speed=0.85, length=0.32),
                               blade(clash, 0.45, speed=0.55, length=0.32, lead=0.004), cut("metalwood__wood_breaking_01", 0.4, 0.01, lead=0.004, length=0.35)], 0.46, 0.95, drive=3.0)

# Hisapan 35 ms, ledakan yang tiba di tengah hit stop, lalu serpihan dan api.
save("burst", [cut("swishes__swish-9", 0.35, length=0.035, speed=4.5, reverse=True, low=300, swell=1.0, fade_out=0.004), snap(volume=0.9, at=0.035), weight(1.0, 0.035, "pukul__hit35", 0.7, 0.4),
               cut("ledak__ledak", 0.5, 0.035, lead=0.02, length=0.9, low=40, fade_in=0.001, fade_out=0.7), punch("pukul__hit21", 1.0, 0.035, speed=0.7, length=0.4), cut("sfx100__explosion", 0.9, 0.035, lead=0.008, speed=0.7, low=120, fade_in=0.001, fade_out=0.3),
               punch("kayu__impactwood24", 0.9, 0.035, speed=0.7, length=0.5), punch("kayu__impactwood09", 0.6, 0.05, speed=0.8, length=0.6), cut("kayu__crack05", 0.45, 0.06, lead=0.004, length=0.7, low=400, fade_out=0.4),
               cut("swishes__swish-12", 0.5, 0.06, speed=0.2, low=150, fade_out=0.2), cut(CRACKS[1], 0.3, 0.2), cut(CRACKS[0], 0.28, 0.33), cut("breaking__bfh1_rock_falling_09", 0.3, 0.42), cut(CRACKS[3], 0.22, 0.55),
               cut("fire__fire", 0.3, 0.12, start=11.4, length=1.1, low=500, fade_out=0.7)], 0.55, 0.97, drive=4.0)

for i, (body, crack) in enumerate([("pukul__hit09", "kayu__crack03"), ("pukul__hit17", "kayu__crack01"), ("pukul__hit15", "kayu__crack09")], 1):
    # Tidak enak didengar: hantaman tumpul, lilin retak, dan decit pendek.
    save(f"terluka_{i}", [snap("metalwood__metal_hit_01", 0.5), weight(0.7, speed=0.8, length=0.2), punch(body, 1.0, speed=0.9, length=0.3), cut(crack, 0.5, 0.008, lead=0.004, length=0.3, low=300, fade_out=0.2),
                          cut("rpg__creak3", 0.35, 0.02, speed=1.6 - 0.15 * i, length=0.2, fade_out=0.12)], 0.42, 0.95, drive=2.5)

for i, swish in enumerate(["swishes__swish-10", "swishes__swish-3", "swishes__swish-4"], 1):
    # Tolakan tegas, badan membelah udara, sumbu mendesis.
    save(f"dash_{i}", [weight(0.5, length=0.1), cut(swish, 0.8, speed=0.9, low=150, fade_out=0.04), cut("swishes__swish-12", 0.9, 0.02, speed=0.42, low=250, fade_out=0.08),
                       blade("pedang__sword.7", 0.35, speed=0.6, length=0.2, lead=0.03), cut("sfx100__splash_01", 0.35, 0.03, low=2500, length=0.22, fade_out=0.18)], 0.27, drive=1.8)

# Bahan tiap sasaran, menumpang di atas strike_kena.
for i, (crumble, crack) in enumerate([("kayu__crack05", CRACKS[1]), ("kayu__crack02", CRACKS[3])], 1):
    # Ashling: arang rapuh.
    save(f"kena_ashling_{i}", [cut(crumble, 1, lead=0.004, length=0.25, low=400, fade_out=0.18), cut(crack, 0.7, 0.01, lead=0.004), cut("breaking__bfh1_breaking_02", 0.7, lead=0.004, length=0.25)], 0.2, drive=1.8)
for i, paper in enumerate(["sfx100__paper_01", "sfx100__paper_04"], 1):
    # Pale Moth: sayap kering dan badan ringan.
    save(f"kena_ngengat_{i}", [cut(paper, 1, lead=0.004, length=0.2, speed=1.2), cut("wings__wings_flap_large", 0.8, lead=0.01, length=0.2, speed=1.8, low=150), punch("tameng__impact.10", 0.7, length=0.12)], 0.2, drive=1.5)
for i, (metal, clash) in enumerate([("rpg__metalPot1", "senjata__sword-knife-clash-32"), ("breaking__bfh1_metal_hit_06", "senjata__sword-thermos-hit-01")], 1):
    # The Snuffer: bilah menghantam tudung logam berat.
    save(f"kena_snuffer_{i}", [snap("golok__golok_6", 0.6), cut(metal, 0.9, lead=0.004, speed=0.75, length=0.45, fade_out=0.3), blade(clash, 0.7, speed=0.5, length=0.45, lead=0.003), cut("metal__bong1", 0.5, lead=0.004, speed=0.8, length=0.5, fade_out=0.4)], 0.28, drive=1.8)
# Soot Knot, tumpul dan mati: tanda bahwa Strike biasa tidak mempan.
save("kena_simpul", [punch("tameng__impact.8", 1, speed=0.7, length=0.2), cut("breaking__bfh1_rock_falling_02", 0.6, 0.01, length=0.3), cut("rpg__dropLeather", 0.6, lead=0.01, speed=0.8, length=0.25)], 0.24, drive=1.5)

# Musuh kalah: penutup yang lebih besar daripada pukulannya.
save("kalah_ashling", [weight(0.8, name="pukul__hit33", speed=0.8, length=0.3), punch("kayu__impactwood07", 0.9, speed=0.8, length=0.6), cut("kayu__crack04", 0.8, 0.01, lead=0.004, speed=0.8, length=0.9, low=250, fade_out=0.6), cut("breaking__bfh1_breaking_01", 0.6, 0.01, lead=0.004, speed=0.85),
                       cut("breaking__bfh1_rock_falling_01", 0.45, 0.2), cut(CRACKS[1], 0.4, 0.15), cut(CRACKS[0], 0.35, 0.3), cut("breaking__bfh1_rock_falling_06", 0.25, 0.5)], 0.42, 0.95, drive=2.5)
save("kalah_ngengat", [weight(0.6, length=0.2), punch("pukul__hit14", 0.7, length=0.25), cut("sfx100__paper_04", 0.9, lead=0.02, speed=0.8, length=0.6, fade_out=0.3), cut("wings__wings_flap_large", 0.9, lead=0.01, speed=1.1, length=0.35), cut("breaking__bfh1_breaking_02", 0.7, 0.01, lead=0.004),
                       cut("wings__wings_flap_large", 0.4, 0.28, lead=0.01, speed=0.9, length=0.3), cut("breaking__bfh1_rock_falling_08", 0.3, 0.4)], 0.38, 0.95, drive=2.2)
save("kalah_snuffer", [snap(volume=0.8), weight(1.0, name="pukul__hit35", speed=0.6, length=0.6), cut("ledak__ledak", 0.4, lead=0.02, length=1.8, low=40, fade_out=1.5), cut("rpg__metalPot3", 0.9, lead=0.004, speed=0.45, fade_out=0.8), cut("metal__bong1", 0.8, lead=0.004, speed=0.35, length=2.8, fade_out=2.0),
                       blade("senjata__sword-knife-clash-41", 0.4, speed=0.4, length=1.6, lead=0.004), punch("kayu__impactwood25", 0.8, 0.02, speed=0.6, length=0.9), cut("breaking__bfh1_rock_breaking_01", 0.7, 0.1, speed=0.7), cut("breaking__bfh1_falling_04", 0.5, 0.5, speed=0.7),
                       cut("breaking__bfh1_rock_falling_01", 0.45, 0.9, speed=0.8), cut("breaking__bfh1_rock_falling_09", 0.3, 1.5)], 0.5, 0.97, drive=3.0)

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
    save(f"ashling_serang_{i}", [cut("swishes__swish-13", 0.9, speed=0.25, low=150, fade_out=0.1), cut(swish, 0.6, speed=0.7, low=120), blade("pedang__sword.10", 0.4, speed=0.5, length=0.3, lead=0.03), cut(crumble, 0.6, lead=0.004, length=0.35, speed=0.9), weight(0.5)], 0.32, drive=1.8)

# Pale Moth 0,50 detik: kepak sayap makin cepat.
save("ngengat_aba", [cut("wings__wings_flap_large", 0.4 + 0.15 * n, at, start=2.12, length=0.13, speed=2.0, low=150, fade_out=0.06) for n, at in enumerate([0.0, 0.14, 0.25, 0.33, 0.39])] +
     [cut("sfx100__paper_01", 0.2, length=0.5, low=1500, swell=1.5, fade_out=0.02)], 0.18)
for i, swish in enumerate(["swishes__swish-3", "swishes__swish-4"], 1):
    save(f"ngengat_serang_{i}", [cut("wings__wings_flap_large", 0.9, start=2.12, length=0.3, speed=1.7, low=200), cut(swish, 0.7, 0.03, speed=0.8), cut("sfx100__paper_01", 0.4, lead=0.02, length=0.3, low=1000), blade("pedang__sword.7", 0.35, speed=0.8, length=0.25, lead=0.03)], 0.3, drive=1.8)

# The Snuffer 0,70 detik: tudung logam berat terseret naik.
save("snuffer_aba", [cut("metalwood__metal_sheet_03", 0.8, length=0.7, speed=0.6, swell=1.0, fade_out=0.03), cut("rpg__creak2", 0.7, length=0.7, speed=0.8, swell=0.6, fade_out=0.03),
                     cut("sfx100__metal_09", 0.35, speed=0.7)], 0.22)
save("snuffer_sapu", [cut("swishes__swish-13", 1, speed=0.18, low=120, fade_out=0.12), cut("swishes__swish-12", 0.7, 0.08, speed=0.25, low=120, fade_out=0.1), cut("metalwood__metal_sheet_06", 0.45, length=0.45, speed=0.8), cut("swishes__swish-9", 0.6, 0.06, speed=0.6, low=100), blade("senjata__sword-thermos-scrape-04", 0.45, 0.02, speed=0.45, length=0.5, lead=0.05), weight(0.5, length=0.25)], 0.36, drive=2.0)
# Dentang tudung di lantai batu, lalu pecahan batu.
save("snuffer_hantam", [snap(volume=0.9), weight(1.0, name="pukul__hit35", speed=0.65, length=0.4), cut("rpg__metalPot3", 0.8, speed=0.55, fade_out=0.4), cut("metal__bong1", 0.45, speed=0.45, length=1.8, fade_out=1.0), cut("sfx100__slam_02", 1, speed=0.7),
                        cut("rpg__doorClose_3", 0.8, speed=0.55, high=500), cut("breaking__bfh1_rock_falling_01", 0.35, 0.12), cut("breaking__bfh1_rock_falling_09", 0.25, 0.4)], 0.5, 0.97, drive=3.0)

# ---------- Langkah dan benda yang bergerak ----------
for i, step in enumerate(["rpg__footstep02", "rpg__footstep03", "rpg__footstep04", "rpg__footstep05"], 1):
    # Sepatu kecil di batu. Paling pelan dari semuanya, karena terdengar terus-menerus.
    save(f"langkah_{i}", [cut(step, 1, length=0.16, speed=1.05, low=120), cut("rpg__cloth3", 0.15, low=300, length=0.12)], 0.12)

# Jeruji ditarik naik: kunci lepas, rantai dan batu bergesek, lalu berhenti di atas.
save("pintu_naik", [cut("rpg__metalLatch", 0.8, speed=0.8), cut("metalwood__metal_sheet_03", 0.5, 0.08, speed=0.55, length=0.9, fade_in=0.05, fade_out=0.3),
                    cut("rpg__creak2", 0.5, 0.1, speed=0.7, length=0.9, fade_out=0.3), cut("rpg__doorClose_3", 0.7, 1.0, speed=0.75, low=60)], 0.24)
save("pijakan_retak", [cut(CRACKS[0], 0.8), cut("breaking__bfh1_rock_falling_02", 0.5, 0.05, length=0.4), cut(CRACKS[2], 0.5, 0.25)], 0.18)
save("pijakan_runtuh", [cut("breaking__bfh1_rock_breaking_01", 0.8, speed=0.95, length=0.7, fade_out=0.3), cut("breaking__bfh1_rock_falling_06", 0.4, 0.2)], 0.24)

# ---------- Menu ----------
# Kayu dan lilin yang kecil, bukan bunyi komputer. Memilih seperti sumbu yang tersambar api.
save("menu_pindah", [cut("metalwood__wood_hit_03", 1, lead=0.003, length=0.06, speed=1.5, low=300, high=5000), cut("rpg__cloth3", 0.2, low=600, length=0.06)], 0.13)
save("menu_pilih", [cut("metalwood__wood_hit_05", 0.8, lead=0.003, length=0.12, low=150), cut("swishes__swish-12", 0.5, 0.02, speed=0.5, low=300, fade_out=0.08),
                    cut("fire__fire", 0.7, 0.05, start=11.4, length=0.45, low=700, fade_in=0.03, fade_out=0.35)], 0.2)
save("menu_kembali", [cut("metalwood__wood_hit_07", 0.8, lead=0.003, length=0.1, speed=0.8, low=120), cut("sfx100__splash_01", 0.3, 0.02, low=2500, length=0.2, fade_out=0.16)], 0.16)

for name, sources in used.items():
    print(f"{name}|{', '.join(sources)}")
