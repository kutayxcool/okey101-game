"""Oyun kartı modeli: yuvarlak köşeli, kenarı hafif pahlı tek parça kart.

Çalıştırma (depo kökünde):
  "C:\\Program Files\\Blender Foundation\\Blender 5.2\\blender.exe" -b --python-exit-code 1 -P Tools/Blender/make_card.py -- "%CD%"

Çıktı: Assets/Resources/Cards/Kart.fbx
Ölçü gerçek boyuttadır (metre): 74 x 104 mm, 1.4 mm kalınlık. Unity'de kartın yüzü +Y'ye bakar,
genişlik X, boy Z ekseni üzerindedir. Malzeme yuvaları sırasıyla: 0 Yuz (UV 0-1 tüm yüz), 1 Arka (UV 0-1), 2 Kenar.
Yüz yazıları ayrı katman değil, yüzeyin dokusudur: üst üste duran kartlarda alttakinin yazısı üsttekinin içinden görünmez.
"""
import math
import os
import sys

import bmesh
import bpy

W, H, T = 0.074, 0.104, 0.0014
RADIUS = 0.0045
CORNER_STEPS = 8
BEVEL = 0.00035  # kenar pahı: ışık kenarda yumuşak bir çizgi yakalar


def outline(inset):
    """Yuvarlak köşeli dikdörtgenin saat yönü tersine köşe noktaları (Blender XY düzleminde)."""
    hw, hh, r = W / 2 - inset, H / 2 - inset, RADIUS - inset
    pts = []
    for cx, cy, start in ((hw - r, hh - r, 0), (-hw + r, hh - r, 90), (-hw + r, -hh + r, 180), (hw - r, -hh + r, 270)):
        for i in range(CORNER_STEPS + 1):
            a = math.radians(start + 90 * i / CORNER_STEPS)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mesh = bpy.data.meshes.new("Kart")
    obj = bpy.data.objects.new("Kart", mesh)
    bpy.context.scene.collection.objects.link(obj)
    for name in ("Yuz", "Arka", "Kenar"):
        mesh.materials.append(bpy.data.materials.new(name))

    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    outer, inner = outline(0), outline(BEVEL)
    z_top, z_bot = T / 2, -T / 2
    z_in_top, z_in_bot = T / 2 - BEVEL * .6, -T / 2 + BEVEL * .6

    top = [bm.verts.new((x, y, z_top)) for x, y in inner]
    bot = [bm.verts.new((x, y, z_bot)) for x, y in inner]
    ring_top = [bm.verts.new((x, y, z_in_top)) for x, y in outer]
    ring_bot = [bm.verts.new((x, y, z_in_bot)) for x, y in outer]
    n = len(inner)

    # FBX dönüşümü Blender +X/+Y yönlerini Unity -X/-Z yönlerine çevirir (dik eksende 180°); yüz dokusu Unity'de düz okunsun diye U ve V ters çevrilir.
    def planar(face, mirror):
        for loop in face.loops:
            x, y, _ = loop.vert.co
            u = 1 - (x + W / 2) / W
            loop[uv].uv = (1 - u if mirror else u, 1 - (y + H / 2) / H)

    f = bm.faces.new(top)
    f.material_index = 0
    planar(f, False)
    f = bm.faces.new(list(reversed(bot)))
    f.material_index = 1
    planar(f, True)
    for i in range(n):
        j = (i + 1) % n
        for quad in ((top[i], ring_top[i], ring_top[j], top[j]),
                     (ring_top[i], ring_bot[i], ring_bot[j], ring_top[j]),
                     (ring_bot[i], bot[i], bot[j], ring_bot[j])):
            f = bm.faces.new(quad)
            f.material_index = 2
            for k, loop in enumerate(f.loops):
                loop[uv].uv = (i / n, k / 4)
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = p.material_index == 2
    return obj


def main():
    root = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.getcwd()
    out = os.path.join(root, "Assets", "Resources", "Cards")
    os.makedirs(out, exist_ok=True)
    obj = build()
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    path = os.path.join(out, "Kart.fbx")
    # Blender Z-yukarı -> Unity Y-yukarı; dönüşüm ağaca değil köşelere işlenir (Unity'de dönmesiz nesne).
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"},
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE",
                             add_leaf_bones=False, use_mesh_modifiers=True, bake_anim=False)
    print("OKEY kart modeli yazıldı:", path, "köşe", len(obj.data.vertices), "yüz", len(obj.data.polygons))


main()
