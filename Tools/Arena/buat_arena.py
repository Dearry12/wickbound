"""Membuat model 3D arena Wickbound, lalu merendernya menjadi sprite pixel art 32 PPU.

Cara pakai:
  Blender -b --factory-startup -P Tools/Arena/buat_arena.py -- Assets/World [nama aset ...]

Modelnya disimpan di Tools/Arena/arena.blend. 1 unit Blender = 1 unit Unity, kamera melihat dari depan
(X ke kanan, Z ke atas). Ditulis dengan bantuan AI (Claude).
"""
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector, noise

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT, ONLY = Path(ARGS[0]).resolve(), ARGS[1:]
PPU = 32

STONE = ["0B0D11", "14161B", "1E222A", "2A303A", "3A4250", "4C5767", "6B7A8C", "7F8DA0"]
FAR = ["0B0D11", "101318", "171A21", "1E222A", "262C36", "303744"]
IRON = ["120E14", "1C161F", "251D29", "3A2E3F", "4F4255", "6B7A8C"]
SOOT = ["0B0D11", "120E14", "1C1A1F", "2A262C", "3B363E", "4A444E"]
EMBER = ["B5451B", "F59A23", "FBD58A"]
WOOD = ["1A1412", "2B211D", "3F312A", "5A473B"]


# ---------- Alat ----------
def rgb(code):
    return [int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)]


def material(name, code, glow=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    linear = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in rgb(code)] + [1]
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = linear
    bsdf.inputs["Roughness"].default_value = 0.95
    if glow:
        bsdf.inputs["Emission Color"].default_value = linear
        bsdf.inputs["Emission Strength"].default_value = glow
    return m


class Asset:
    """Satu sprite. Semua bentuknya digeser ke tempatnya sendiri di file Blender."""
    count = 0

    def __init__(self, name, width, height, palette, left=None, bottom=0.0):
        self.name, self.w, self.h, self.palette = name, width, height, palette
        self.left = -width / 2 if left is None else left
        self.bottom = bottom
        self.origin = Vector((Asset.count * 40, 0, 0))
        Asset.count += 1
        self.col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(self.col)
        self.rng = random.Random(name)

    def add(self, mat):
        ob = bpy.context.object
        ob.data.materials.clear()
        ob.data.materials.append(mat)
        for c in list(ob.users_collection):
            c.objects.unlink(ob)
        self.col.objects.link(ob)
        ob.location += self.origin
        return ob

    def rough(self, ob, amount, size, seed=None):
        """Menggeser titik model dengan noise supaya tidak ada tepi yang lurus sempurna."""
        s = self.rng.random() * 100 if seed is None else seed
        for v in ob.data.vertices:
            v.co += noise.noise_vector(v.co / size + Vector((s, s, s))) * amount

    def stone(self, x, z, w, h, mat, y=0.0, d=0.6, wear=0.05, seed=None):
        """Satu batu: kotak dengan sudut aus. x dan z adalah titik tengahnya."""
        r = random.Random(seed) if seed is not None else self.rng
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0))
        ob = bpy.context.object
        ob.scale = (w, d, h)
        bpy.ops.object.transform_apply(scale=True)
        b = ob.modifiers.new("aus", "BEVEL")
        b.width, b.segments = min(w, h) * r.uniform(0.08, 0.18), 2
        bpy.ops.object.modifier_apply(modifier="aus")
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.subdivide(number_cuts=2)
        bpy.ops.object.mode_set(mode="OBJECT")
        self.rough(ob, wear, 0.35, r.random() * 100)
        ob.location = (x, y + r.uniform(-0.06, 0.06), z)
        ob.rotation_euler = (r.uniform(-0.12, 0.12), r.uniform(-0.02, 0.02), r.uniform(-0.12, 0.12))
        return self.add(mat)

    def rod(self, a, b, radius, mat, tip=None, sides=10):
        a, b = Vector(a), Vector(b)
        bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=radius, radius2=radius if tip is None else tip, depth=(b - a).length, location=(a + b) / 2)
        bpy.context.object.rotation_euler = (b - a).to_track_quat("Z", "Y").to_euler()
        return self.add(mat)

    def ball(self, at, scale, mat, wobble=0.0, size=0.4):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=1, location=(0, 0, 0))
        ob = bpy.context.object
        ob.scale = scale if hasattr(scale, "__len__") else (scale,) * 3
        bpy.ops.object.transform_apply(scale=True)
        if wobble:
            self.rough(ob, wobble, size)
        ob.location = at
        return self.add(mat)

    def ring(self, at, major, minor, mat, turn=(math.pi / 2, 0, 0), stretch=1.0):
        bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=20, minor_segments=8, location=at, rotation=turn)
        bpy.context.object.scale = (1, stretch, 1)
        return self.add(mat)

    def chain(self, x, top, bottom, mat, link=0.2, y=0.0):
        z, i = top, 0
        while z > bottom:
            self.ring((x, y, z), link * 0.42, link * 0.13, mat, (math.pi / 2, 0, 0 if i % 2 else math.pi / 2), 1.5)
            z -= link * 0.92
            i += 1

    def drips(self, x, z, width, mat, y=-0.62, longest=0.5):
        """Lelehan lilin beku yang menggantung dari sebuah tepi."""
        at = x - width / 2
        while at < x + width / 2:
            long, thick = self.rng.uniform(0.12, longest), self.rng.uniform(0.045, 0.085)
            self.rod((at, y, z + 0.03), (at, y, z - long), thick, mat, thick * 0.55, 8)
            self.ball((at, y, z - long), thick * 0.85, mat)
            self.ball((at, y, z), (thick * 1.9, 0.06, 0.06), mat)
            at += self.rng.uniform(0.09, 0.22)

    def figure(self, bones, mat, voxel=0.035, y=0.0, at=(0, 0), size=1.0, flip=False):
        """Patung manusia dari rangkaian bola di sepanjang tulang, lalu dilebur jadi satu bentuk."""
        parts = []
        for (x1, z1, r1), (x2, z2, r2) in bones:
            steps = max(2, int(math.hypot(x2 - x1, z2 - z1) / 0.04))
            for i in range(steps + 1):
                t = i / steps
                bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=(r1 + (r2 - r1) * t) * size, location=((x1 + (x2 - x1) * t) * size * (-1 if flip else 1) + at[0], y, (z1 + (z2 - z1) * t) * size + at[1]))
                parts.append(bpy.context.object)
        bpy.ops.object.select_all(action="DESELECT")
        for p in parts:
            p.select_set(True)
        bpy.context.view_layer.objects.active = parts[0]
        bpy.ops.object.join()
        bpy.ops.object.transform_apply(location=True)
        ob = bpy.context.object
        m = ob.modifiers.new("lebur", "REMESH")
        m.mode, m.voxel_size = "VOXEL", voxel
        bpy.ops.object.modifier_apply(modifier="lebur")
        self.rough(ob, 0.02 * size, 0.2)
        return self.add(mat)


def courses(a, width, bottom, top, height, mats, y=0.0, length=(0.7, 1.5), gap=0.05, d=0.6, wear=0.05, skip=None):
    """Susunan batu yang tepat bersambung: batu di tepi kanan muncul lagi di tepi kiri."""
    z, row = top, 0
    while z > bottom + 0.01:
        h = min(height * a.rng.uniform(0.85, 1.15), z - bottom)
        if z - h - bottom < height * 0.4:
            h = z - bottom
        x = a.left + (0.0 if row % 2 else -0.45)
        end = x + width
        while x < end - 0.01:
            w = a.rng.uniform(*length)
            if end - x - w < length[0] * 0.6:
                w = end - x
            seed, mat = a.rng.random(), a.rng.choice(mats)
            for shift in (0, width, -width):
                cx = x + w / 2 + shift
                if cx + w / 2 < a.left - 0.1 or cx - w / 2 > a.left + width + 0.1:
                    continue
                # Batu dipotong di tepi lengkung, supaya tidak ada yang melayang di dalamnya.
                pieces = [(cx - w / 2, cx + w / 2)]
                for lo, hi in (skip(z - h / 2) if skip else ()):
                    pieces = [p for l, r in pieces for p in ((l, min(r, lo)), (max(l, hi), r)) if p[1] - p[0] > 0.25]
                for l, r in pieces:
                    a.stone((l + r) / 2, z - h / 2, r - l - gap, h - gap, mat, y, d, wear, seed)
            x += w
        z -= h
        row += 1


# ---------- Bahan ----------
def mats():
    return {
        "top": material("batu_atas", "8794A5"), "a": material("batu_a", "66748A"), "b": material("batu_b", "566377"), "c": material("batu_c", "4A5568"),
        "deep": material("batu_dalam", "38404E"), "far": material("batu_jauh", "4A5363"), "far2": material("batu_jauh2", "3E4654"), "hole": material("lubang", "08090C"),
        "iron": material("besi", "75647F"), "iron2": material("besi_gelap", "54475F"), "soot": material("jelaga", "3A353D"), "soot2": material("jelaga_gelap", "28242B"),
        "effigy": material("patung", "5C6676"), "ember": material("bara", "F59A23", 1.0), "ember2": material("bara_tua", "B5451B", 1.0), "wood": material("kayu", "6E5747"), "wax": material("lilin_mati", "8A95A6"),
    }


# ---------- Pose patung: tulang (x, z, tebal) ----------
STAND = [((0, 1.62, 0.13), (0, 1.72, 0.12)), ((0, 1.45, 0.07), (0, 1.3, 0.19)), ((0, 1.3, 0.2), (0, 0.95, 0.17)), ((0, 0.95, 0.18), (0.02, 0.1, 0.25)), ((-0.1, 0.1, 0.09), (-0.05, 0.02, 0.09)), ((0.1, 0.1, 0.09), (0.18, 0.02, 0.08))]
REACH = STAND + [((0.12, 1.36, 0.08), (0.38, 1.6, 0.06)), ((0.38, 1.6, 0.06), (0.5, 1.96, 0.05)), ((-0.14, 1.34, 0.08), (-0.2, 1.0, 0.06)), ((-0.2, 1.0, 0.06), (-0.02, 0.86, 0.05))]
HUG = STAND + [((0.14, 1.34, 0.08), (0.28, 1.05, 0.06)), ((0.28, 1.05, 0.06), (0.05, 0.95, 0.06)), ((0.24, 0.86, 0.11), (0.24, 0.92, 0.1)), ((0.24, 0.7, 0.1), (0.24, 0.05, 0.14))]
KNEEL = [((0.2, 1.08, 0.12), (0.22, 1.14, 0.12)), ((0.14, 0.95, 0.07), (0.06, 0.78, 0.18)), ((0.06, 0.78, 0.19), (-0.08, 0.42, 0.18)), ((-0.08, 0.4, 0.18), (0.24, 0.16, 0.14)), ((0.24, 0.12, 0.12), (-0.35, 0.08, 0.1)), ((0.12, 0.84, 0.08), (0.36, 0.66, 0.06)), ((0.36, 0.66, 0.06), (0.42, 0.9, 0.05))]


# ---------- Aset ----------
def build(m):
    S = [m["a"], m["b"], m["b"], m["c"]]
    out = []

    def new(*args, **kw):
        a = Asset(*args, **kw)
        out.append(a)
        return a

    # Lantai 12 x 3 unit, bersambung ke samping. Permukaannya tepat di tepi atas gambar.
    a = new("lantai", 12, 3, STONE, left=0, bottom=-3)
    courses(a, 12, -0.42, 0.0, 0.42, [m["top"], m["top"], m["a"]], y=-0.25, length=(0.8, 1.7), wear=0.03)
    courses(a, 12, -1.3, -0.42, 0.44, S, length=(0.6, 1.3))
    courses(a, 12, -3.1, -1.3, 0.6, [m["c"], m["deep"], m["deep"]], y=0.2, length=(0.7, 1.6), wear=0.08)
    bpy.ops.mesh.primitive_plane_add(size=30, location=(6, 0.6, -2), rotation=(math.pi / 2, 0, 0))
    a.add(m["hole"])
    for x, w in ((2.2, 0.9), (6.4, 0.5), (9.3, 1.1)):
        a.drips(x, -0.4, w, m["wax"], longest=0.6)

    # Ujung lantai di tepi jurang: batu patah yang menjorok, dengan lelehan lilin.
    a = new("lantai_ujung", 1, 3, STONE, bottom=-3)
    z = 0.0
    for i, h in enumerate((0.42, 0.46, 0.5, 0.55, 0.6, 0.5)):
        w = (0.98, 0.72, 0.86, 0.55, 0.7, 0.4)[i]
        a.stone(-0.5 + w / 2, z - h / 2, w, h - 0.04, [m["top"], m["a"], m["b"], m["c"], m["deep"], m["deep"]][i], -0.25, wear=0.03 if i == 0 else 0.09)
        z -= h
    a.drips(0.2, -0.4, 0.5, m["wax"], longest=0.8)

    # Langit-langit 12 x 2, bersambung ke samping, dengan lelehan lilin yang menggantung.
    a = new("langit", 12, 2, STONE[:7], left=0, bottom=-2)
    courses(a, 12, -0.95, 0.0, 0.48, [m["c"], m["deep"]], length=(0.8, 1.8), wear=0.08)
    for x, w in ((1.6, 1.2), (4.9, 0.6), (7.2, 1.5), (10.4, 0.8)):
        a.drips(x, -0.93, w, m["wax"], longest=0.9)

    # Pijakan melayang 4 x 1 dengan sisa batu yang patah di bawahnya.
    a = new("pijakan", 4, 1.5, STONE, bottom=-1.5)
    x = -2.0
    for w in (0.9, 1.2, 0.8, 1.1):
        a.stone(x + w / 2, -0.2, w - 0.04, 0.4, a.rng.choice([m["top"], m["a"]]), -0.25, wear=0.03)
        x += w
    for x, w, h in ((-1.45, 0.95, 0.5), (-0.5, 0.9, 0.62), (0.45, 0.95, 0.55), (1.4, 0.9, 0.48)):
        a.stone(x, -0.4 - h / 2, w, h, a.rng.choice(S), wear=0.09)
    for x, w, h in ((-0.8, 0.5, 0.35), (0.2, 0.6, 0.45), (0.9, 0.35, 0.3)):
        a.stone(x, -0.95 - h / 2, w, h, m["deep"], 0.1, wear=0.12)
    a.drips(-1.35, -0.38, 0.6, m["wax"], longest=0.55)
    a.drips(1.3, -0.38, 0.8, m["wax"], longest=0.75)

    # Dinding 3 x 8, bersambung ke atas. Sisi kanannya adalah sisi yang disentuh Kindler.
    a = new("dinding", 3, 8, STONE, left=-3)
    z, i = 8.0, 0
    heights = [0.5, 0.57, 0.46, 0.62, 0.52, 0.55, 0.48, 0.6, 0.5, 0.58, 0.47, 0.6, 0.55, 0.5, 0.5]
    for h in heights:
        x, seed = 0.0, a.rng.random()
        while x > -3:
            w = a.rng.uniform(0.6, 1.3)
            if 3 + x - w < 0.5:
                w = 3 + x
            edge = x > -0.01
            a.stone(x - w / 2, z - h / 2, w - 0.05, h - 0.05, a.rng.choice([m["a"], m["top"]] if edge else S if x > -1.4 else [m["c"], m["deep"]]), -0.15 if edge else 0.1, wear=0.03 if edge else 0.08)
            x -= w
        z -= h
    bpy.ops.mesh.primitive_plane_add(size=30, location=(-1.5, 0.6, 4), rotation=(math.pi / 2, 0, 0))
    a.add(m["hole"])

    # Pintu jeruji besi 1 x 8.
    a = new("pintu", 1, 8, IRON)
    for x in (-0.36, -0.12, 0.12, 0.36):
        a.rod((x, 0, 0.35), (x, 0, 8), 0.065, m["iron"])
        a.rod((x, 0, 0.35), (x, 0, 0.0), 0.075, m["iron"], 0.01)
    for z in np.arange(0.75, 8, 1.05):
        a.stone(0, z, 0.98, 0.17, m["iron2"], -0.08, 0.16, 0.01)
        for x in (-0.36, 0.12):
            a.ball((x, -0.2, z), 0.05, m["iron"])

    # Soot Knot: gumpalan jelaga dengan retakan bara yang samar.
    a = new("simpul_jelaga", 1.5, 1.5, SOOT + EMBER[:1])
    for x, z, r in ((0, 0.5, 0.5), (-0.32, 0.34, 0.34), (0.34, 0.32, 0.36), (0.12, 0.88, 0.34), (-0.2, 0.82, 0.3)):
        a.ball((x, 0, z), r, a.rng.choice([m["soot"], m["soot2"]]), 0.2, 0.22)
    for i in range(11):
        t = i / 11 * math.tau
        a.rod((math.cos(t) * 0.35, 0, 0.55 + math.sin(t) * 0.35), (math.cos(t) * a.rng.uniform(0.55, 0.72), 0, max(0.05, 0.55 + math.sin(t) * a.rng.uniform(0.55, 0.8))), 0.1, m["soot2"], 0.01, 6)
    for p in (((-0.28, 0.62), (-0.08, 0.5), (0.04, 0.6), (0.2, 0.42)), ((0.04, 0.6), (0.1, 0.82)), ((-0.08, 0.5), (-0.12, 0.3))):
        for (x1, z1), (x2, z2) in zip(p, p[1:]):
            a.rod((x1, -0.72, z1), (x2, -0.72, z2), 0.02, m["ember2"], sides=6)

    # Keping jelaga yang terlempar saat Soot Knot pecah.
    for i in range(4):
        a = new(f"keping_{i + 1}", 0.375, 0.375, SOOT[1:] + EMBER[:1])
        a.ball((0, 0, 0.19), (a.rng.uniform(0.1, 0.17), 0.12, a.rng.uniform(0.08, 0.15)), m["soot"], 0.09, 0.12)
        if i % 2:
            a.rod((-0.08, -0.25, 0.16), (0.07, -0.25, 0.22), 0.018, m["ember2"], sides=5)

    # Rest Brazier: mangkuk besi berkaki tiga berisi arang.
    a = new("tungku_istirahat", 1.25, 1, IRON + SOOT[2:])
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=0.46, location=(0, 0, 0.72))
    bowl = a.add(m["iron"])
    bowl.scale = (1.12, 1, 0.75)
    b = bowl.modifiers.new("potong", "BOOLEAN")
    bpy.ops.mesh.primitive_cube_add(size=2, location=(0, 0, 1.68))
    cutter = a.add(m["iron"])
    b.object = cutter
    bpy.context.view_layer.objects.active = bowl
    bpy.ops.object.modifier_apply(modifier="potong")
    bpy.data.objects.remove(cutter)
    a.ring((0, 0, 0.69), 0.5, 0.05, m["iron"], (0, 0, 0))
    for x in (-0.36, 0.0, 0.36):
        a.rod((x * 0.7, -0.1, 0.45), (x * 1.3, -0.1, 0.0), 0.055, m["iron2"], 0.04)
    for i in range(7):
        a.stone(-0.33 + i * 0.11, 0.76 + a.rng.uniform(-0.02, 0.05), 0.17, 0.13, m["soot2"], a.rng.uniform(-0.1, 0.1), 0.2, 0.03)

    # Suar: keranjang api yang tergantung di rantai.
    a = new("suar", 1.5, 5, IRON + SOOT[2:])
    for z, r in ((0.3, 0.3), (0.62, 0.42), (0.95, 0.48)):
        a.ring((0, 0, z), r, 0.045, m["iron"], (0, 0, 0))
    for i in range(8):
        t = i / 8 * math.tau
        a.rod((math.cos(t) * 0.26, math.sin(t) * 0.26, 0.25), (math.cos(t) * 0.48, math.sin(t) * 0.48, 1.05), 0.035, m["iron2"])
    a.rod((0, 0, 0.3), (0, 0, 0.0), 0.16, m["iron"], 0.02)
    for x in (-0.45, 0.45):
        a.rod((x, 0, 0.98), (0, 0, 2.1), 0.028, m["iron2"])
    a.ring((0, 0, 2.18), 0.1, 0.035, m["iron"])
    a.chain(0, 5.1, 2.3, m["iron"])
    for i in range(6):
        a.stone(-0.25 + i * 0.1, 0.72, 0.18, 0.2, m["soot2"], 0, 0.2, 0.04)

    # Tungku The Beacon Spire. Bagian dalam 2 x 3 dipakai untuk sentuhan, jadi dipisah dari lengkungnya.
    a = new("tungku_dalam", 2, 3, SOOT[:5])
    bpy.ops.mesh.primitive_plane_add(size=6, location=(0, 0.8, 1.5), rotation=(math.pi / 2, 0, 0))
    a.add(m["soot2"])
    for i in range(9):
        a.stone(-0.9 + i * 0.22, 0.16 + a.rng.uniform(0, 0.12), 0.34, 0.3, m["soot"], a.rng.uniform(-0.3, 0.1), 0.3, 0.08)
    for x in (-0.6, -0.2, 0.2, 0.6):
        a.rod((x, 0, 0.4), (x, 0, 0.75), 0.04, m["iron"], 0.02)
    a = new("tungku_lengkung", 5, 5.5, STONE + IRON[2:4])
    for side in (-1, 1):
        z = 0.0
        while z < 2.05:
            h = a.rng.uniform(0.38, 0.55)
            a.stone(side * 1.42, z + h / 2, 0.82, h - 0.04, a.rng.choice(S), -0.1, 0.9)
            a.stone(side * 2.08, z + h / 2, 0.6, h - 0.04, a.rng.choice([m["c"], m["deep"]]), 0.2, 0.7)
            z += h
        a.stone(side * 1.42, 2.2, 1.0, 0.24, m["top"], -0.25, 1.0, 0.03)
    for i in range(11):
        t = math.pi * (i + 0.5) / 11
        ob = a.stone(0, 0, 0.42, 0.72, a.rng.choice([m["a"], m["b"], m["top"]]), -0.1, 0.9, 0.04)
        ob.location = a.origin + Vector((math.cos(t) * 1.42, -0.1, 2.25 + math.sin(t) * 1.42))
        ob.rotation_euler = (0, math.pi / 2 - t, 0)
    for i in range(3):
        a.stone(0, 4.15 + i * 0.42, 2.6 - i * 0.7, 0.38, m["c"], 0.15, 0.7)
    for x in (-1.95, 1.95):
        a.chain(x, 5.6, 2.6, m["iron"], 0.18, -0.5)
    for side in (-1, 1):
        a.drips(side * 1.5, 2.1, 0.9, m["wax"], -0.85, 0.9)

    # Sumbat abu di mulut tungku.
    a = new("tungku_sumbat", 2.5, 3.5, SOOT)
    for i in range(38):
        z = a.rng.uniform(0.1, 3.0)
        half = 1.0 if z < 2 else math.sqrt(max(0.05, 1.1 - (z - 2) ** 2))
        a.ball((a.rng.uniform(-half, half) * 0.85, a.rng.uniform(-0.2, 0.2), z), a.rng.uniform(0.28, 0.5), a.rng.choice([m["soot"], m["soot2"]]), 0.16, 0.25)

    # Soot Effigy: warga yang membeku sambil meraih cahaya.
    a = new("patung", 1.5, 2.25, STONE)
    a.figure(REACH, m["effigy"])

    # Warga yang berlutut di depan tungku, untuk lorong Beacon Crest.
    a = new("patung_berlutut", 1.5, 1.5, STONE)
    a.figure(KNEEL, m["effigy"])

    # Cetakan lilin berbentuk tubuh yang tergantung di Moth Loft.
    a = new("cetakan", 1, 6, STONE[:7])
    a.chain(0, 6.2, 1.85, m["iron"], 0.2)
    a.figure(STAND, m["wax"])
    a.drips(0, 0.12, 0.4, m["wax"], -0.1, 0.12)

    # Boneka latihan: cetakan lilin di tiang kayu.
    a = new("boneka", 1.25, 1.6, WOOD + STONE[3:])
    a.rod((0, 0, 0), (0, 0, 1.0), 0.07, m["wood"])
    a.rod((-0.42, 0, 0.88), (0.42, 0, 0.92), 0.06, m["wood"])
    a.ball((0, 0, 0.72), (0.27, 0.22, 0.36), m["wax"], 0.05)
    a.ball((0, 0, 1.24), (0.19, 0.18, 0.22), m["wax"], 0.04)
    a.ring((0, 0, 0.62), 0.27, 0.03, m["wood"], (0, 0, 0))
    a.stone(0, 0.06, 0.6, 0.14, m["wood"], 0, 0.4)

    # Dinding jauh 20 x 14, bersambung ke samping: lengkung tinggi yang menarik mata ke atas.
    a = new("latar_jauh", 20, 14, FAR, left=0)
    arches = ((3.4, 9.2, 1.7), (10.2, 10.6, 2.1), (16.8, 8.6, 1.6))

    def hole(z):
        """Bagian mendatar yang terbuka di ketinggian z, untuk setiap lengkung."""
        for c, top, r in arches:
            up, wide = max(0, z - (top - r)), r + 0.25
            if up < wide:
                half = math.sqrt(wide * wide - up * up)
                yield c - half, c + half
    courses(a, 20, 0, 14, 0.95, [m["far"], m["far2"], m["far2"]], y=1.0, length=(1.3, 2.6), gap=0.08, d=0.5, wear=0.12, skip=hole)
    bpy.ops.mesh.primitive_plane_add(size=60, location=(10, 3.2, 7), rotation=(math.pi / 2, 0, 0))
    a.add(m["hole"])
    for c, top, r in arches:
        n = int(r * 7)
        for i in range(n):
            t = math.pi * (i + 0.5) / n
            ob = a.stone(0, 0, math.pi * r / n * 1.12, 0.55, m["far"], 0.6, 0.9, 0.05)
            ob.location = a.origin + Vector((c + math.cos(t) * (r + 0.2), 0.6, top - r + math.sin(t) * (r + 0.2)))
            ob.rotation_euler = (0, math.pi / 2 - t, 0)
        for side in (-1, 1):
            z = 0
            while z < top - r:
                h = a.rng.uniform(0.7, 1.0)
                a.stone(c + side * (r + 0.2), z + h / 2, 0.6, h - 0.06, m["far"], 0.6, 0.9, 0.06)
                z += h
        # Di balik lengkung ada menara lilin yang sudah padam.
        tall, thick = top * 0.62, r * 0.34
        a.rod((c + 0.2, 2.4, -0.5), (c + 0.2, 2.4, tall), thick, m["far2"], thick * 0.92, 20)
        a.ball((c + 0.2, 2.4, tall), (thick * 1.05, thick * 1.05, 0.16), m["far2"], 0.04)
        a.rod((c + 0.2, 2.4, tall), (c + 0.32, 2.4, tall + 0.5), 0.06, m["far2"], 0.03, 6)
        a.drips(c + 0.2, tall, thick * 1.9, m["far2"], 2.4 - thick, 1.8)

    # Lapisan tengah 24 x 9: tiang patah dan warga yang berdesakan ke arah cahaya.
    a = new("latar_tengah", 24, 12, STONE[:6], left=0, bottom=-3)
    courses(a, 24, -3.1, 0.0, 0.62, [m["deep"]], y=0.6, length=(0.9, 2.0), wear=0.1)
    for c, top in ((2.0, 9.2), (9.6, 6.1), (13.2, 9.2), (20.6, 9.2)):
        z = 0.0
        a.stone(c, 0.25, 1.7, 0.5, m["deep"], 0.4, 1.0)
        z = 0.5
        while z < top:
            h = a.rng.uniform(0.7, 1.05)
            a.stone(c + a.rng.uniform(-0.03, 0.03), z + h / 2, 1.05, h - 0.05, a.rng.choice([m["c"], m["deep"]]), 0.4, 0.9, 0.08)
            z += h
        a.drips(c, min(top, 6.6), 0.9, m["c"], -0.2, 1.6)
        a.drips(c, 0.5, 1.4, m["c"], -0.2, 0.4)
    for i in range(7):
        t = math.pi * (0.5 + i / 14)
        ob = a.stone(0, 0, 0.75, 0.6, m["deep"], 0.4, 0.8, 0.08)
        ob.location = a.origin + Vector((13.2 + 2.6 + math.cos(t) * 2.6, 0.4, 6.4 + math.sin(t) * 2.3))
        ob.rotation_euler = (0, math.pi / 2 - t, 0)
    crowd = [(REACH, 3.7, 1.0, False), (STAND, 4.4, 0.95, False), (HUG, 5.2, 0.92, True), (REACH, 6.0, 0.86, False), (KNEEL, 7.1, 1.0, False),
             (HUG, 11.3, 1.0, False), (STAND, 15.0, 0.9, False), (KNEEL, 15.9, 1.0, True), (KNEEL, 17.1, 0.95, False), (REACH, 18.2, 1.0, True), (STAND, 22.4, 1.0, False), (KNEEL, 23.2, 0.95, True)]
    for pose, x, size, flip in crowd:
        a.figure(pose, m["deep"], 0.05, -0.2, (x, 0), size * 1.15, flip)

    # Rantai di depan layar. Hanya dipasang di bagian atas supaya tidak menutupi pertarungan.
    a = new("rantai", 1, 6, ["0B0D11", "14161B", "272C35", "3A4250"])
    a.chain(-0.1, 6.2, 1.2, m["iron2"], 0.42)
    a.rod((-0.1, 0, 1.1), (-0.1, 0, 0.75), 0.05, m["iron2"])
    a.ring((-0.02, 0, 0.5), 0.24, 0.07, m["iron2"])

    # Puing dan ukiran batu untuk hiasan lantai.
    a = new("puing", 2, 0.75, STONE)
    for x, w, h in ((-0.7, 0.35, 0.22), (-0.35, 0.5, 0.42), (0.12, 0.4, 0.28), (0.3, 0.3, 0.5), (0.72, 0.28, 0.18)):
        a.stone(x, h / 2, w, h, a.rng.choice(S), wear=0.08)
    a = new("ukiran", 1.5, 2, STONE)
    a.stone(0, 0.9, 1.15, 1.8, m["b"], wear=0.05)
    a.stone(0, 0.08, 1.4, 0.2, m["c"], -0.1)
    for i, w in enumerate((0.62, 0.7, 0.5)):
        for k in range(int(w / 0.11)):
            a.rod((-w / 2 + k * 0.12, -0.36, 1.05 - i * 0.24), (-w / 2 + k * 0.12, -0.36, 1.05 - i * 0.24 - a.rng.uniform(0.06, 0.15)), 0.02, m["hole"], sides=5)
    a.ring((0, -0.34, 1.4), 0.13, 0.025, m["hole"])
    return out


# ---------- Render ----------
def setup():
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = 48, False, 2
    sc.cycles.filter_width = 0.6
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    sc.render.image_settings.file_format, sc.render.image_settings.color_mode = "PNG", "RGBA"
    world = bpy.data.worlds.new("dunia")
    world.use_nodes = True
    next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs[0].default_value = (0.55, 0.6, 0.7, 1)
    next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs[1].default_value = 0.35
    sc.world = world
    sun = bpy.data.lights.new("cahaya", "SUN")
    sun.energy, sun.angle = 3.2, 0.1
    ob = bpy.data.objects.new("cahaya", sun)
    ob.rotation_euler = Vector((0.45, 0.75, -1.0)).to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(ob)
    cam = bpy.data.cameras.new("kamera")
    cam.type = "ORTHO"
    sc.camera = bpy.data.objects.new("kamera", cam)
    sc.camera.rotation_euler = (math.pi / 2, 0, 0)
    sc.collection.objects.link(sc.camera)


SHARDS = []
EDGES = ("lantai", "pijakan", "lantai_ujung")


def save_pixels(path, px):
    h, w, _ = px.shape
    img = bpy.data.images.new("tepi", w, h, alpha=True)
    img.pixels = px.ravel()
    img.filepath_raw, img.file_format = str(path), "PNG"
    img.save()
    bpy.data.images.remove(img)


def render(a, folder):
    sc = bpy.context.scene
    for c in sc.collection.children:
        c.hide_render = c is not a.col
    w, h = round(a.w * PPU), round(a.h * PPU)
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
    sc.camera.data.ortho_scale = max(a.w, a.h)
    sc.camera.location = a.origin + Vector((a.left + a.w / 2, -20, a.bottom + a.h / 2))
    path = str(folder / f"{a.name}.png")
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    solid = px[..., 3] > 0.5
    # Tiap piksel memakai warna terdekat dari palet, sama seperti sprite Kindler.
    pal = np.array([rgb(c) for c in a.palette], dtype=np.float32)
    near = ((px[..., None, :3] - pal) ** 2 * np.array([0.3, 0.59, 0.11])).sum(-1).argmin(-1)
    px[..., :3], px[..., 3] = pal[near], solid
    px[~solid] = 0
    if a.name.startswith("keping_"):
        # Partikel hanya bisa memakai satu tekstur, jadi keempat keping disatukan dalam satu lembar.
        SHARDS.append(px.copy())
        if len(SHARDS) == 4:
            save_pixels(folder / "keping_4x12.png", np.hstack(SHARDS))
        bpy.data.images.remove(img)
        Path(path).unlink()
        return
    if a.name in EDGES:
        # Dua baris piksel teratas menjadi sprite sendiri. Di Unity tidak dipengaruhi cahaya, jadi tepi pijakan selalu terlihat.
        save_pixels(folder / f"{a.name}_tepi.png", px[-2:])
    if a.name == "simpul_jelaga":
        # Versi saat dipukul Strike biasa: bentuk yang sama, tetapi membara sesaat.
        hot = np.array([rgb(c) for c in ("0B0D11", "120E14", "3A1D18", "6E2C17", "B5451B", "B5451B", "F59A23")], dtype=np.float32)
        glowing = px.copy()
        glowing[..., :3] = hot[near] * solid[..., None]
        save_pixels(folder / "simpul_jelaga_membara.png", glowing)
    img.pixels = px.ravel()
    img.filepath_raw, img.file_format = path, "PNG"
    img.save()
    bpy.data.images.remove(img)
    print("ASET", a.name, w, h, f"{solid.mean():.2f}")


for ob in list(bpy.data.objects):
    bpy.data.objects.remove(ob)
setup()
assets = build(mats())
if not ONLY:
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name("arena.blend")), compress=True)
OUT.mkdir(parents=True, exist_ok=True)
for asset in assets:
    if not ONLY or any(asset.name.startswith(n) for n in ONLY):
        render(asset, OUT)
