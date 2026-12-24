"""Merender model 3D karakter Wickbound (GLB dari Meshy/Blender) menjadi lembar sprite pixel art 64 PPU,
dua kali lebih rinci daripada arenanya. Ukuran sel di daftar_karakter.py tetap ditulis dalam piksel dunia (32 PPU).

Cara pakai:
  Blender -b --factory-startup -P Tools/Karakter/buat_karakter.py -- <folder daftar_asset> <folder hasil> [karakter ...]

Kamera ortografik dari samping, cahaya sama dengan buat_arena.py, tanpa anti-alias, setiap piksel memakai
warna palet, garis tepi gelap 1 piksel, menghadap kanan. File model tidak diubah. Ditulis dengan bantuan AI (Claude).
"""
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector, noise

ARGS = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT, ONLY = Path(ARGS[0]).resolve(), Path(ARGS[1]).resolve(), ARGS[2:]
sys.path.insert(0, str(Path(__file__).parent))
from daftar_karakter import CHARACTERS  # noqa: E402

PPU = 64
DETAIL = PPU // 32
FPS = 100  # hanya untuk membaca waktu klip dengan teliti
OUTLINE = "0B0D11"


def rgb(code):
    return [int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)]


# ---------- Adegan ----------
def setup():
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob)
    sc = bpy.context.scene
    sc.render.fps = FPS
    sc.render.engine = "CYCLES"
    sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = 32, False, 2
    sc.cycles.filter_width = 0.6
    sc.render.film_transparent = True
    sc.render.use_persistent_data = True
    sc.view_settings.view_transform = "Standard"
    sc.render.image_settings.file_format, sc.render.image_settings.color_mode = "PNG", "RGBA"
    world = bpy.data.worlds.new("dunia")
    world.use_nodes = True
    back = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    back.inputs[0].default_value, back.inputs[1].default_value = (0.55, 0.6, 0.7, 1), 0.35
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
    return {"cahaya", "kamera"}


def load(path, yaw, scale):
    """Memuat satu GLB di bawah satu poros, supaya bisa diputar menghadap kanan."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    new = [o for o in bpy.data.objects if o not in before]
    pivot = bpy.data.objects.new("poros", None)
    bpy.context.scene.collection.objects.link(pivot)
    for ob in new:
        if ob.parent is None:
            ob.parent = pivot
    # Model Blender menghadap -Y. Putaran 90 derajat membuatnya menghadap +X, yaw memutarnya sedikit ke kamera.
    pivot.rotation_euler = (0, 0, math.radians(90 - yaw))
    pivot.scale = (scale,) * 3
    return pivot, new


def glow_bright_parts(threshold):
    """Bagian tekstur yang terang (mata) dibuat menyala, supaya tidak ikut gelap oleh bayangan."""
    for m in bpy.data.materials:
        if not m.use_nodes:
            continue
        bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        tex = next((n for n in m.node_tree.nodes if n.type == "TEX_IMAGE"), None)
        if bsdf is None:
            continue
        bsdf.inputs["Roughness"].default_value = 0.95
        if tex is None or threshold is None:
            continue
        cut = m.node_tree.nodes.new("ShaderNodeMath")
        cut.operation, cut.inputs[1].default_value = "GREATER_THAN", threshold
        gain = m.node_tree.nodes.new("ShaderNodeMath")
        gain.operation, gain.inputs[1].default_value = "MULTIPLY", 6.0
        m.node_tree.links.new(tex.outputs["Color"], cut.inputs[0])
        m.node_tree.links.new(cut.outputs[0], gain.inputs[0])
        bsdf.inputs["Emission Color"].default_value = (1, 1, 1, 1)
        m.node_tree.links.new(gain.outputs[0], bsdf.inputs["Emission Strength"])


def shot(cell, foot):
    """Satu gambar mentah. foot = letak titik pijak (0, 0) di dalam sel, dalam piksel dari kiri bawah."""
    sc = bpy.context.scene
    w, h = cell
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
    sc.camera.data.ortho_scale = max(w, h) / PPU
    sc.camera.location = Vector(((w / 2 - foot[0]) / PPU, -20, (h / 2 - foot[1]) / PPU))
    path = OUT / "_mentah.png"
    sc.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(str(path))
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    bpy.data.images.remove(img)
    path.unlink()
    return px


# ---------- Dari gambar mentah ke pixel art ----------
def mix(a, b, amount):
    return a + (np.array(b, dtype=np.float32) - a) * amount


def rim_light(out, solid, color, amount):
    """Cahaya tipis di tepi atas dan tepi depan. Siluetnya terpisah dari latar yang gelap tanpa garis putih."""
    top = solid & ~shift(solid, 0, -1)
    under = shift(top, 0, -1) & solid
    front = solid & ~shift(solid, -1, 0) & ~top
    for mask, part in ((top, amount), (under, amount * 0.45), (front, amount * 0.5)):
        out[mask, :3] = mix(out[mask, :3], rgb(color), part)


def shift(a, dx, dy):
    out = np.zeros_like(a)
    h, w = a.shape[:2]
    out[max(dy, 0):h + min(dy, 0), max(dx, 0):w + min(dx, 0)] = a[max(-dy, 0):h + min(-dy, 0), max(-dx, 0):w + min(-dx, 0)]
    return out


def around(mask):
    return shift(mask, 1, 0) | shift(mask, -1, 0) | shift(mask, 0, 1) | shift(mask, 0, -1)


def to_pixels(px, spec):
    solid = px[..., 3] > spec.get("alpha", 0.45)
    px = px * np.array([*[spec.get("gain", 1.0)] * 3, 1.0], dtype=np.float32)
    out = np.zeros_like(px)
    if "ramp" in spec:
        # Terang-gelap dipetakan ke deretan warna. Lebih terbaca daripada warna terdekat untuk badan yang hampir hitam.
        lum = (px[..., :3] * np.array([0.3, 0.59, 0.11])).sum(-1)
        lo, hi = spec["range"]
        ramp = np.array([rgb(c) for c in spec["ramp"]], dtype=np.float32)
        step = np.clip((lum - lo) / (hi - lo), 0, 0.999)
        out[..., :3] = ramp[(step * len(ramp)).astype(int)]
        if spec.get("rim"):
            rim_light(out, solid, *spec["rim"])
        if spec.get("eye"):
            out[solid & (lum > spec["eye_from"]), :3] = rgb(spec["eye"])
    else:
        pal = np.array([rgb(c) for c in spec["palette"]], dtype=np.float32)
        near = ((px[..., None, :3] - pal) ** 2 * np.array([0.3, 0.59, 0.11])).sum(-1).argmin(-1)
        out[..., :3] = pal[near]
        if spec.get("rim"):
            rim_light(out, solid, *spec["rim"])
    out[..., 3] = solid
    out[~solid] = 0
    edge = around(solid) & ~solid
    out[edge] = rgb(OUTLINE) + [1]
    return out


def save_sheet(path, cells):
    sheet = np.hstack(cells)
    h, w, _ = sheet.shape
    img = bpy.data.images.new("lembar", w, h, alpha=True)
    img.pixels = sheet.ravel()
    img.filepath_raw, img.file_format = str(path), "PNG"
    img.save()
    bpy.data.images.remove(img)


# ---------- Gerakan ----------
class Motion:
    """Klip dari GLB, dibaca dulu semuanya supaya gerakannya bisa diolah sebelum dirender."""

    def __init__(self, objects):
        self.rig = next((o for o in objects if o.type == "ARMATURE"), None)
        ends = [o.animation_data.action.frame_range[1] for o in objects if o.animation_data and o.animation_data.action]
        self.length = max(ends, default=0.0)
        self.poses = []
        if self.rig is None or not ends:
            self.rig = None
            return
        for f in range(int(round(self.length)) + 1):
            bpy.context.scene.frame_set(f)
            self.poses.append({b.name: (b.location.copy(), b.rotation_quaternion.copy(), b.scale.copy()) for b in self.rig.pose.bones})
        self.rig.animation_data_clear()

    def widen(self, prefixes, amount):
        """Memperbesar ayunan tulang tertentu di sekitar pose rata-ratanya, untuk langkah yang lebih lebar."""
        for name in self.poses[0]:
            if not name.endswith(prefixes):
                continue
            first = self.poses[0][name][1]
            total = Quaternion((0, 0, 0, 0))
            for pose in self.poses:
                q = pose[name][1]
                total += q if q.dot(first) >= 0 else -q
            mean = total.normalized()
            for pose in self.poses:
                loc, q, scale = pose[name]
                turn = mean.inverted() @ q
                if turn.w < 0:
                    turn.negate()
                axis, angle = turn.to_axis_angle()
                pose[name] = (loc, mean @ Quaternion(axis, angle * amount), scale)

    def show(self, t, lag, loop):
        """Pose pada saat t (0 sampai 1). Tulang di dalam lag terlambat sekian detik: duri, ekor, kain."""
        if self.rig is None:
            frame = t * self.length
            bpy.context.scene.frame_set(int(frame), subframe=frame % 1)
            return
        last = len(self.poses) - 1
        for bone in self.rig.pose.bones:
            late = next((s for prefix, s in lag.items() if bone.name.startswith(prefix)), 0.0)
            f = t * self.length - late * FPS
            f = f % self.length if loop else max(f, 0.0)
            lo = min(int(f), last)
            hi = min(lo + 1, last)
            a, b = self.poses[lo][bone.name], self.poses[hi][bone.name]
            bone.rotation_mode = "QUATERNION"
            bone.location, bone.scale = a[0].lerp(b[0], f % 1), a[2].lerp(b[2], f % 1)
            bone.rotation_quaternion = a[1].slerp(b[1], f % 1)
        bpy.context.view_layer.update()

    def bone(self, name):
        return self.rig.matrix_world @ self.rig.pose.bones[name].head


def lowest_foot(motion):
    """Tinggi telapak terendah. Serpihan yang disembunyikan di bawah lantai tidak ikut dihitung."""
    return min(motion.bone(b.name).z for b in motion.rig.pose.bones if b.name.endswith("Foot"))


def add_crust(objects):
    """Kerak Crusted Ashling: lempeng jelaga retak di atas badannya. Kepala tetap terbuka supaya matanya terlihat."""
    body = next(o for o in objects if o.type == "MESH" and "Body" in o.name)
    shell = body.copy()
    shell.data = body.data.copy()
    bpy.context.scene.collection.objects.link(shell)
    groups = {g.index: g.name for g in body.vertex_groups}
    bare = ("Head", "Foot", "Lower")
    drop = set()
    for v in shell.data.vertices:
        name = max(((g.weight, groups[g.group]) for g in v.groups), default=(0, ""))[1]
        crack = noise.cell(v.co * 5.0) < 0.22
        if crack or any(b in name for b in bare):
            drop.add(v.index)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(shell.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in drop], context="VERTS")
    for v in bm.verts:
        v.co += v.normal * (0.02 + 0.09 * noise.cell(v.co * 5.0))
    bm.to_mesh(shell.data)
    bm.free()
    thick = shell.modifiers.new("tebal", "SOLIDIFY")
    thick.thickness, thick.offset = 0.05, 0.0
    m = bpy.data.materials.new("kerak")
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = (0.3, 0.29, 0.28, 1)
    bsdf.inputs["Roughness"].default_value = 1.0
    shell.data.materials.clear()
    shell.data.materials.append(m)
    return shell


def smear(px, reach, up):
    """Satu frame gerak cepat: tepi belakang badan ditarik menjadi garis-garis putus searah datangnya."""
    out = px.copy()
    solid = px[..., 3] > 0
    h, w = solid.shape
    for y in range(h):
        row = np.flatnonzero(solid[y])
        if len(row) == 0 or y // DETAIL % 3 == 1:
            continue
        start = row[0] + 1
        color = px[y, min(start + 1, w - 1), :3]
        length = int(reach * (0.55 + 0.45 * math.sin(y // DETAIL * 2.4)))
        for i in range(1, length):
            x, yy = start - i, y + round(i * up)
            if 0 <= x and 0 <= yy < h and not solid[yy, x]:
                out[yy, x] = [*(color if i < length * 0.6 else rgb(OUTLINE)), 1]
    return out


# ---------- Satu karakter ----------
def between(value, t):
    return value[0] + (value[1] - value[0]) * t if isinstance(value, tuple) else value


def render(name, spec, keep):
    info = {}
    spec = {**spec, "cell": [v * DETAIL for v in spec["cell"]], "foot": [v * DETAIL for v in spec["foot"]]}
    back = next(n for n in bpy.context.scene.world.node_tree.nodes if n.type == "BACKGROUND")
    back.inputs[1].default_value = spec.get("ambient", 0.35)
    # Dicerminkan: dirender menghadap kiri lalu dibalik, supaya tangan kanan yang memegang senjata ada di depan.
    mirror = spec.get("mirror", False)
    bpy.data.objects["cahaya"].rotation_euler = Vector((-0.45 if mirror else 0.45, 0.75, -1.0)).to_track_quat("-Z", "Y").to_euler()
    for clip in spec["clips"]:
        for ob in list(bpy.data.objects):
            if ob.name not in keep:
                bpy.data.objects.remove(ob)
        bpy.ops.outliner.orphans_purge(do_recursive=True)
        yaw, loop, n = clip.get("yaw", spec["yaw"]), clip.get("loop", False), clip["frames"]
        pivot, objects = load(SRC / spec["folder"] / clip["file"], between(yaw, 0), spec["scale"])
        glow_bright_parts(spec.get("glow_from"))
        for ob in objects:
            if ob.type == "MESH" and ob.name.split(".")[0] in spec.get("hide", ()):
                ob.hide_render = True
        motion = Motion(objects)
        floor = None
        if clip.get("ground"):
            motion.show(0, {}, loop)
            floor = min(lowest_foot(motion) for f in range(n) if motion.show(f / n, {}, loop) is None)
        if "widen" in clip:
            motion.widen(*clip["widen"])
        if clip.get("crust"):
            objects.append(add_crust(objects))
        cells, hands, feet, points = [], [], [], {}
        for i in range(n):
            t = i / n if loop else i / max(n - 1, 1)
            t = clip.get("from", 0.0) + t * (clip.get("to", 1.0) - clip.get("from", 0.0))
            turn = math.radians(90 - between(yaw, t))
            pivot.rotation_euler = (0, 0, -turn if mirror else turn)
            if "lay" in spec:
                # Senjata berdiri di modelnya. Direbahkan supaya ujungnya menunjuk ke kanan, lalu diputar pada batangnya.
                pivot.rotation_euler = (Matrix.Rotation(math.radians(90), 3, "Y") @ Matrix.Rotation(math.radians(spec["lay"]), 3, "Z")).to_euler()
            pivot.scale = (spec["scale"], spec["scale"], spec["scale"] * spec.get("squash", 1.0))
            pivot.location = (0, 0, 0)
            motion.show(1 - t if clip.get("reverse") else t, spec.get("lag", {}), loop)
            bpy.context.view_layer.update()
            if floor is not None:
                pivot.location.z = floor - lowest_foot(motion)
                bpy.context.view_layer.update()
            if "hand" in spec:
                at = motion.bone(spec["hand"])
                hands.append({"x": round(at.x, 3), "y": round(at.z, 3)})
            for key, bone in spec.get("points", {}).items():
                # Letak sendi, dan arah tulangnya dalam derajat. Dipakai untuk kepala dan senjata Kindler.
                at = motion.bone(bone)
                tip = motion.rig.matrix_world @ motion.rig.pose.bones[bone].tail
                side = -1 if mirror else 1
                points.setdefault(key, []).append([round(at.x * side, 3), round(at.z, 3), round(math.degrees(math.atan2(tip.z - at.z, (tip.x - at.x) * side)), 1)])
            if "foot_bone" in clip:
                at = motion.bone(clip["foot_bone"])
                feet.append((at.x, at.z))
            raw = shot(spec["cell"], spec["foot"])
            px = to_pixels(raw[:, ::-1] if mirror else raw, spec)
            if i in clip.get("smear", {}):
                reach, up = clip["smear"][i]
                px = smear(px, reach * DETAIL, up)
            cells.append(px)
        save_sheet(OUT / f"{name}_{clip['name']}.png", cells)
        entry = {"name": clip["name"], "frames": n, "loop": loop, "seconds": round(motion.length / FPS, 3), "stride": 0.0, "hands": hands}
        if points:
            entry["points"] = points
        if "stride" in clip:
            entry["stride"] = clip["stride"]
        elif feet:
            # Selama menapak, kaki bergerak mundur. Dari situ dihitung jarak satu putaran, supaya kaki tidak bergeser.
            low = min(z for _, z in feet)
            back = [feet[i][0] - feet[(i + 1) % n][0] for i in range(n) if feet[i][1] < low + 0.05 and feet[(i + 1) % n][1] < low + 0.05]
            entry["stride"] = round(sum(back) / len(back) * n, 3)
        info[clip["name"]] = entry
        print("KARAKTER", name, clip["name"], n, entry["seconds"], "langkah", entry["stride"])
    return {"name": name, "cellX": spec["cell"][0], "cellY": spec["cell"][1], "footX": spec["foot"][0], "footY": spec["foot"][1], "clips": list(info.values())}


OUT.mkdir(parents=True, exist_ok=True)
kept = setup()
for key, value in CHARACTERS.items():
    if not ONLY or key in ONLY:
        (OUT / f"{key}.json").write_text(json.dumps(render(key, value, kept), indent=1))
