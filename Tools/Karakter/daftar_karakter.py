"""Daftar karakter: model mana, seberapa besar, dan berapa frame untuk setiap gerakan."""

# Arang: gelap, tetapi masih terpisah dari dinding. Ash White hanya untuk mata.
CHARCOAL = ["0F1115", "15181D", "1C2027", "242932", "2D343F", "37404D", "434D5B", "505C6B", "5F6C7D", "718092"]
DEAD_WAX = ["0F1115", "15181D", "1C2027", "242932", "2D343F", "37404D", "434D5B", "505C6B", "5F6C7D", "718092", "8593A5"]
WING = ["18161B", "211E24", "2B282F", "37343B", "444248", "535157", "636167", "747379", "86868B", "98999E"]
COLD_RIM = ("8794A6", 0.55)

# Kindler: mantel ungu, tepi yang membara, lilin, dan sepatu cokelat. Lebih banyak tingkat warna daripada dunianya.
COAT = ["120F19", "1D1826", "292235", "362D45", "443955", "544767", "66577A", "7A6A8F",
        "4A1C16", "7E2C16", "B5451B", "DB6A20", "F59A23", "FFBE5A",
        "8C5A38", "BE8A55", "E3BC82", "F8DDA8", "FFF3C4",
        "1F1516", "302120", "43302B", "573F36", "6E5143"]
CANDLE = ["2A1D2A", "3E2C3B", "543E4E", "6B2A18", "8E3516", "B5451B", "CC5A1C", "DE7122", "EB8629", "F59B35", "F9AF4C", "FBC36A",
          "FCD48A", "FDE3A8", "FEEEC0", "FFF7D8"]
WEAPON = ["1A151F", "2A2330", "3B3140", "4D4152", "615366", "786A7C",
          "7E2C16", "B5451B", "D9611F", "F08A2A", "F59A23", "FBB64E", "FDD488", "FEEAB4", "FFF7D8"]
WARM_RIM = ("FFE2A6", 0.4)
HEADS = ("head_blazing", "head_steady", "head_fading", "head_wick0")

LEGS = ("HindUpper", "HindLower", "FrontUpper", "FrontLower")


def clip(prefix, name, frames, loop=False, **more):
    return {"name": name, "file": f"{prefix}_{name}.glb", "frames": frames, "loop": loop, **more}


def ashling(name, frames, loop=False, **more):
    return clip("ashling", name, frames, loop, **more)


def crusted(item):
    return {**item, "name": "crust_" + item["name"], "crust": True}


# Klip jalan aslinya melangkah pendek, padahal Ashling berlari 2,5 unit per detik. Ayunan kakinya dilebarkan.
ASHLING = [
    ashling("idle", 10, True), ashling("walk", 10, True, widen=(LEGS, 2.2), ground=True, foot_bone="LeftHindFoot"),
    ashling("windup", 12), ashling("lunge", 10, smear={1: (16, 0.0), 2: (12, 0.0)}), ashling("recover", 12),
]


def snuffer(name, frames, loop=False, **more):
    return clip("snuffer", name, frames, loop, **more)


def cinder(name, frames, loop=False, **more):
    return clip("cinder_spitter", name, frames, loop, **more)


def moth(name, frames, loop=False, **more):
    return clip("pale_moth", name, frames, loop, **more)


def kindler(name, frames, loop=False, **more):
    return clip("kindler", name, frames, loop, **more)


CHARACTERS = {
    # Badan tanpa kepala: kepala, mata, api, dan senjatanya ditempel di Unity lewat titik-titiknya.
    "body": {
        "folder": "Kindler", "mirror": True, "yaw": 45, "scale": 1.0, "cell": [64, 64], "foot": [32, 1], "palette": COAT, "rim": WARM_RIM, "gain": 1.5, "ambient": 0.7,
        "hide": ("head_blazing",), "points": {"head": "Head", "hand": "RightWeapon", "off": "LeftWeapon"}, "lag": {"Coat": 0.05},
        "clips": [kindler("idle", 8, True), kindler("walk", 10, True), kindler("run", 10, True), kindler("jump", 6), kindler("fall", 4),
                  kindler("land", 3), kindler("dash", 4), kindler("strike1", 8), kindler("strike2", 8), kindler("strike3", 8), kindler("hurt", 4),
                  kindler("form", 10), kindler("death", 10), kindler("rest", 8, True)],
    },
    **{head: {
        "folder": "Kindler", "mirror": True, "yaw": 55, "scale": 1.0, "cell": [160, 32], "foot": [80, 3], "palette": CANDLE, "rim": WARM_RIM, "ambient": 0.9,
        "hide": tuple(h for h in HEADS if h != head), "clips": [{"name": "diam", "file": "kindler_heads.glb", "frames": 1}],
    } for head in HEADS},
    # Senjata lebih besar daripada modelnya, supaya siluetnya langsung dikenali. Hitbox-nya tidak ikut berubah.
    **{f"weapon_{key}": {
        "folder": "Weapon", "yaw": 0, "lay": lay, "scale": scale, "cell": [64, 32], "foot": [18, 16],
        "palette": WEAPON, "rim": WARM_RIM, "gain": 1.5, "ambient": 1.0, "hide": hide, "clips": [{"name": "diam", "file": f"weapon_{file}.glb", "frames": 1}],
    } for key, file, lay, scale, hide in (
        ("Taper", "taper", 90, 2.0, ()), ("LongMatch", "long_match", 0, 2.0, ()),
        ("TwinSpark", "twin_sparks", 90, 3.0, ("twin_spark_L",)), ("WaxLadle", "wax_ladle", 0, 2.1, ()))},
    "ashling": {
        "folder": "Ashling", "yaw": 18, "scale": 1.0, "cell": [80, 56], "foot": [40, 6],
        "ramp": CHARCOAL, "range": (0.02, 0.40), "rim": COLD_RIM, "eye": "D9DEE3", "eye_from": 0.7, "glow_from": 0.6,
        "lag": {"Shard": 0.04, "Tail": 0.05},
        "clips": ASHLING + [ashling("hurt", 4), ashling("death", 12)] + [crusted(c) for c in ASHLING],
    },
    # Menukik dilihat tepat dari samping, supaya sayapnya menjadi mata panah yang terbaca.
    "pale_moth": {
        "folder": "Pale Moth", "yaw": 30, "scale": 1.15, "cell": [64, 64], "foot": [32, 32],
        "ramp": WING, "range": (0.03, 0.5), "rim": COLD_RIM, "eye": "D9DEE3", "eye_from": 0.9, "glow_from": 0.8,
        "clips": [moth("fly", 8, True), moth("hover", 10, True), moth("perch", 8, True), moth("windup", 12, yaw=(30, 0)),
                  moth("dive", 10, yaw=0), moth("recover", 14, yaw=(0, 30)), moth("death", 12)],
    },
    # Badannya batu yang diam. Hanya leher dan rahangnya yang bergerak, tanpa tulang.
    "cinder_spitter": {
        "folder": "Cinder Spitter", "yaw": 14, "scale": 1.15, "cell": [104, 68], "foot": [44, 4],
        "ramp": CHARCOAL, "range": (0.02, 0.34), "rim": COLD_RIM, "eye": "D9DEE3", "eye_from": 0.7, "glow_from": 0.6,
        "clips": [cinder("idle", 10, True), cinder("alert", 6), cinder("windup", 12), cinder("spit", 6), cinder("recover", 10),
                  cinder("hurt", 4), cinder("death", 12)],
    },
    "snuffer": {
        "folder": "Snuffer", "yaw": 40, "scale": 1.0, "cell": [128, 144], "foot": [64, 6],
        "ramp": DEAD_WAX, "range": (0.02, 0.46), "rim": COLD_RIM, "hand": "RightHand", "lag": {"Cloth": 0.08},
        "clips": [snuffer("walk", 12, True, stride=1.3), snuffer("slam_windup", 14), snuffer("slam", 5), snuffer("stuck", 12),
                  snuffer("sweep_windup", 12), snuffer("sweep", 8), snuffer("return", 8),
                  snuffer("breather", 12, True), snuffer("kneel", 10, True), snuffer("rise", 12), snuffer("death", 16),
                  # Tidak ada klip jatuh berlutut, jadi klip bangkit diputar mundur.
                  {**snuffer("rise", 10, reverse=True), "name": "collapse"}],
    },
    # Tepat 4 x 1,5 unit, sama dengan hitbox-nya.
    "tudung": {
        "folder": "Snuffer", "yaw": 0, "scale": 1.0, "squash": 0.88, "cell": [128, 48], "foot": [64, 43],
        "ramp": DEAD_WAX, "range": (0.02, 0.60), "hide": ("snuffer_pole",),
        "clips": [{"name": "diam", "file": "snuffer_hood.glb", "frames": 1}],
    },
    **{f"patung_{pose}": {
        "folder": "Effigy", "yaw": yaw, "scale": 1.0, "cell": [48, 80], "foot": [24, 4],
        "ramp": CHARCOAL, "range": (0.02, 0.34), "rim": COLD_RIM, "clips": [{"name": "diam", "file": f"effigy_{pose}.glb", "frames": 1}],
    } for pose, yaw in (("climb", 40), ("kneel", 40), ("shield", 40), ("watcher", 40))},
}
