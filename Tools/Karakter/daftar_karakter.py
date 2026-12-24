"""Daftar karakter: model mana, seberapa besar, dan berapa frame untuk setiap gerakan."""

# Arang: gelap, tetapi masih terpisah dari dinding. Ash White hanya untuk mata.
CHARCOAL = ["14161B", "1E222A", "2A303A", "3A4250", "4C5767", "6B7A8C"]
DEAD_WAX = ["14161B", "1E222A", "2A303A", "3A4250", "4C5767", "6B7A8C", "7F8DA0"]
WING = ["1C1A1F", "2A262C", "3B3A40", "55545A", "74737A", "93949B"]

# Kindler: warna yang sama dengan sprite pertamanya.
COAT = ["1A202C", "3A2E3F", "4F4255", "6E6075", "B5451B", "F59A23", "F7C877", "FFF3C4"]
CANDLE = ["3A2E3F", "B5451B", "D9782A", "F0A848", "F7C877", "FFF3C4"]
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
        "folder": "Kindler", "mirror": True, "yaw": 45, "scale": 1.0, "cell": [64, 64], "foot": [32, 1], "palette": COAT, "gain": 1.5, "ambient": 0.7,
        "hide": ("head_blazing",), "points": {"head": "Head", "hand": "RightWeapon"}, "lag": {"Coat": 0.05},
        "clips": [kindler("idle", 8, True), kindler("walk", 10, True), kindler("run", 10, True), kindler("jump", 6), kindler("fall", 4),
                  kindler("land", 3), kindler("dash", 4), kindler("strike1", 8), kindler("strike2", 8), kindler("strike3", 8), kindler("hurt", 4),
                  kindler("form", 10), kindler("death", 10), kindler("rest", 8, True)],
    },
    **{head: {
        "folder": "Kindler", "mirror": True, "yaw": 55, "scale": 1.0, "cell": [160, 32], "foot": [80, 3], "palette": CANDLE, "ambient": 0.9,
        "hide": tuple(h for h in HEADS if h != head), "clips": [{"name": "diam", "file": "kindler_heads.glb", "frames": 1}],
    } for head in HEADS},
    "ashling": {
        "folder": "Ashling", "yaw": 18, "scale": 1.0, "cell": [80, 56], "foot": [40, 6],
        "ramp": CHARCOAL, "range": (0.02, 0.40), "rim": "4C5767", "eye": "D9DEE3", "eye_from": 0.7, "glow_from": 0.6,
        "lag": {"Shard": 0.04, "Tail": 0.05},
        "clips": ASHLING + [ashling("hurt", 4), ashling("death", 12)] + [crusted(c) for c in ASHLING],
    },
    # Menukik dilihat tepat dari samping, supaya sayapnya menjadi mata panah yang terbaca.
    "pale_moth": {
        "folder": "Pale Moth", "yaw": 30, "scale": 1.15, "cell": [64, 64], "foot": [32, 32],
        "ramp": WING, "range": (0.03, 0.5), "eye": "D9DEE3", "eye_from": 0.9, "glow_from": 0.8,
        "clips": [moth("fly", 8, True), moth("hover", 10, True), moth("perch", 8, True), moth("windup", 12, yaw=(30, 0)),
                  moth("dive", 10, yaw=0), moth("recover", 14, yaw=(0, 30)), moth("death", 12)],
    },
    # Badannya batu yang diam. Hanya leher dan rahangnya yang bergerak, tanpa tulang.
    "cinder_spitter": {
        "folder": "Cinder Spitter", "yaw": 14, "scale": 1.15, "cell": [104, 68], "foot": [44, 4],
        "ramp": CHARCOAL, "range": (0.02, 0.34), "rim": "4C5767", "eye": "D9DEE3", "eye_from": 0.7, "glow_from": 0.6,
        "clips": [cinder("idle", 10, True), cinder("alert", 6), cinder("windup", 12), cinder("spit", 6), cinder("recover", 10),
                  cinder("hurt", 4), cinder("death", 12)],
    },
    "snuffer": {
        "folder": "Snuffer", "yaw": 40, "scale": 1.0, "cell": [128, 144], "foot": [64, 6],
        "ramp": DEAD_WAX, "range": (0.02, 0.46), "rim": "4C5767", "hand": "RightHand", "lag": {"Cloth": 0.08},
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
        "ramp": CHARCOAL, "range": (0.02, 0.34), "clips": [{"name": "diam", "file": f"effigy_{pose}.glb", "frames": 1}],
    } for pose, yaw in (("climb", 40), ("kneel", 40), ("shield", 40), ("watcher", 40))},
}
