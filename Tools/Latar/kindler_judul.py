"""Kindler di layar judul: duduk di tepi batu, satu lutut terangkat, menatap Spire. Dirender dari model 3D lalu dijadikan pixel art.

blender -b --factory-startup -P kindler_judul.py -- <folder daftar_asset> <keluaran.png>
Ditulis dengan bantuan AI (Claude).
"""
import math
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

ASET, KELUAR = sys.argv[sys.argv.index("--") + 1:][:2]
LEBAR, TINGGI, PPU = 620, 560, 400  # piksel, dan piksel per satuan model
YAW = 48                            # model menghadap -Y; diputar supaya menghadap kiri layar
DUDUK = 0.30                        # tinggi permukaan batu

# Warna akhirnya sedikit, supaya terbaca sebagai siluet dengan tepi yang terkena api.
PALET = ["07090D", "0D1118", "141824", "1D2030", "2A2A3C", "3A3548", "241A1C", "38241F", "573222", "7E4524",
         "A85A28", "D07A30", "EE9E48", "FBCB7C", "FFF0C0", "4A5868", "6C7D8E"]


def rgb(code):
    return [int(code[i:i + 2], 16) / 255 for i in (0, 2, 4)]


def load(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


for o in list(bpy.data.objects):
    bpy.data.objects.remove(o)
objects = load(ASET + "/Kindler/kindler.glb")
rig = next(o for o in objects if o.type == "ARMATURE")
rig.animation_data_clear()
for o in objects:
    if o.name.startswith("Icosphere"):
        o.hide_render = True
for b in rig.pose.bones:
    b.rotation_mode = "QUATERNION"
    b.rotation_quaternion, b.location, b.scale = (1, 0, 0, 0), (0, 0, 0), (1, 1, 1)


def apply(bone, turn):
    """Memutar tulang di tempatnya, dalam ruang rig."""
    m = bone.matrix.copy()
    r = turn @ m.to_3x3().to_4x4()
    r.translation = m.to_translation()
    bone.matrix = r
    bpy.context.view_layer.update()


def aim(name, direction):
    bpy.context.view_layer.update()
    b = rig.pose.bones[name]
    apply(b, (b.tail - b.head).rotation_difference(Vector(direction)).to_matrix().to_4x4())


def turn(name, axis, degrees):
    bpy.context.view_layer.update()
    apply(rig.pose.bones[name], Matrix.Rotation(math.radians(degrees), 4, axis))


# ---------- Pose ----------
turn("Spine", "X", 6)
aim("LeftUpperLeg", (.35, -.75, 1.15))      # lutut dekat kamera terangkat, telapak di batu
aim("LeftLowerLeg", (.05, -.25, -1))
aim("LeftFoot", (.15, -1, -.02))
aim("RightUpperLeg", (-.12, -1, .0))     # kaki jauh menjuntai melewati tepi
aim("RightLowerLeg", (-.02, -.30, -1))
aim("RightFoot", (-.1, -1, -.45))
aim("LeftUpperArm", (.7, -.75, -.1))   # lengan bertumpu di lutut
aim("LeftLowerArm", (.1, -1, -.1))
aim("RightUpperArm", (-.75, .55, -.55))  # lengan jauh menumpu ke belakang
aim("RightLowerArm", (-.2, .35, -1))
for name, a, c in (("Coat1", (-.35, -.8, -.45), (-.3, -.7, -.8)), ("Coat6", (1, -.1, -.6), (.8, .1, -.6)),
                   ("Coat2", (-.9, .3, -.7), (-1, .3, -.25)), ("Coat5", (.8, .35, -.75), (.9, .45, -.25)),
                   ("Coat3", (-.3, .7, -.8), (-.3, 1, -.15)), ("Coat4", (.3, .7, -.8), (.4, 1, -.12))):
    aim(name + "_1", a)
    aim(name + "_2", c)
turn("Neck", "X", -10)
turn("Head", "X", -12)

taper = load(ASET + "/Weapon/weapon_taper.glb")
root = bpy.data.objects.new("Taper", None)
bpy.context.scene.collection.objects.link(root)
for o in taper:
    if o.parent is None:
        o.parent = root
root.scale = (1.25,) * 3
root.rotation_euler = (math.radians(172), math.radians(-9), math.radians(-40))  # bilahnya menancap di batu
root.location = (.32, .52, DUDUK + .24)

# ---------- Cahaya: api di kepala, dan langit dingin yang sangat redup dari depan ----------
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 96
scene.cycles.use_denoising = False
scene.render.film_transparent = True
scene.view_settings.view_transform = "Standard"
world = bpy.data.worlds.new("w")
scene.world = world
back = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
back.inputs[0].default_value = (.25, .38, .6, 1)
back.inputs[1].default_value = .13


def light(kind, location, color, energy, size=.05):
    data = bpy.data.lights.new("cahaya", kind)
    data.energy, data.color = energy, color
    if kind == "POINT":
        data.shadow_soft_size = size
    o = bpy.data.objects.new("cahaya", data)
    o.location = location
    scene.collection.objects.link(o)
    return o


head = rig.matrix_world @ rig.pose.bones["Head"].matrix @ Vector((0, .62, 0))
light("POINT", head + Vector((0, 0, .16)), (1, .52, .18), 13)
light("POINT", head + Vector((-.35, -.75, -.1)), (1, .45, .14), 3.4)   # pantulan api di wajah
light("POINT", head + Vector((.75, -.55, -.35)), (1, .42, .12), 4.2)    # dan di bahu, lutut, tepi mantel
a = math.radians(YAW)
view = Vector((math.sin(a), -math.cos(a), .10)).normalized()
side = Vector((-math.cos(a), -math.sin(a), 0))
rimlight = light("SUN", (0, 0, 0), (.55, .72, 1), 1.5)                # tepi dingin dari kabut di belakang
rimlight.rotation_euler = (view * 1.0 + side * -.9 + Vector((0, 0, -.7))).to_track_quat("-Z", "Y").to_euler()

cam = bpy.data.cameras.new("c")
cam.type = "ORTHO"
cam.ortho_scale = max(LEBAR, TINGGI) / PPU
camera = bpy.data.objects.new("c", cam)
scene.collection.objects.link(camera)
scene.camera = camera
target = Vector((.06, .16, .02 + TINGGI / PPU / 2))
camera.location = target + view * 5
camera.rotation_euler = (-view).to_track_quat("-Z", "Y").to_euler()
scene.render.resolution_x, scene.render.resolution_y = LEBAR, TINGGI
scene.render.filepath = KELUAR
bpy.ops.render.render(write_still=True)

# Warna asli tanpa cahaya: hanya untuk mencari mata, yang harus menyala walaupun wajahnya gelap.
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "FLAT"
scene.display.shading.color_type = "TEXTURE"
scene.render.filepath = KELUAR.replace(".png", "_warna.png")
bpy.ops.render.render(write_still=True)

# ---------- Menjadi pixel art ----------
image = bpy.data.images.load(KELUAR)
px = np.array(image.pixels[:], np.float32).reshape(TINGGI, LEBAR, 4)
solid = px[..., 3] > .5
palette = np.array([rgb(c) for c in PALET], np.float32)
near = ((px[..., None, :3] - palette) ** 2).sum(-1).argmin(-1)
out = np.zeros_like(px)
out[..., :3] = palette[near]
out[..., 3] = 1
solid[:TINGGI - 494, 420:] = False  # ujung Taper masuk ke dalam batu

# Mata: krem terang di pita wajah. Lelehan lilin yang sama terangnya ada di luar kotak ini.
flat = bpy.data.images.load(KELUAR.replace(".png", "_warna.png"))
albedo = np.array(flat.pixels[:], np.float32).reshape(TINGGI, LEBAR, 4)
eye = (albedo[..., 0] > .93) & (albedo[..., 1] > .85) & (albedo[..., 2] > .55)
box = np.zeros_like(eye)
box[TINGGI - 232:TINGGI - 184, 163:246] = True
out[eye & box & solid, :3] = rgb("FFF0C0")

edge = np.zeros_like(solid)
for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
    edge |= np.roll(np.roll(solid, dx, 1), dy, 0)
out[~solid] = 0
out[edge & ~solid] = rgb("07090D") + [1]
image.pixels = out.ravel()
image.filepath_raw, image.file_format = KELUAR, "PNG"
image.save()
tip = head - target
print("SUMBU", LEBAR / 2 + (tip.dot(Vector((math.cos(a), math.sin(a), 0)))) * PPU, TINGGI / 2 + tip.dot(view.cross(Vector((math.cos(a), math.sin(a), 0)))) * PPU)
