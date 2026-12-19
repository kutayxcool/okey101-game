"""Export C:\\MyProjects\\BlenderModels\\cemal_dayi.blend to Unity-ready FBX with pivot hierarchy and baked flat colors.

Run with Blender 5.x:
  blender --background C:\\MyProjects\\BlenderModels\\cemal_dayi.blend --python Tools/Blender/export_cemal_dayi.py
"""
import os
import math
import bpy
from mathutils import Vector

OUT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "ThirdParty", "Characters", "CemalDayi"))
OUT_FBX = os.path.join(OUT_DIR, "CemalDayi.fbx")

# Exact linear RGB colors, roughness, metallic, and alpha extracted from cemal_dayi.blend procedural shaders.
MATERIAL_SPECS = {
    "Mat_Skin_Cemal":       ((0.36, 0.195, 0.125), 0.00, 0.56, 1.00),
    "Mat_Wool_FlatCap":     ((0.088, 0.068, 0.050), 0.00, 0.85, 1.00),
    "Mat_Waistcoat_Wool":   ((0.036, 0.030, 0.025), 0.00, 0.86, 1.00),
    "Mat_Shirt_Cotton":     ((0.60, 0.54, 0.44),    0.00, 0.72, 1.00),
    "Mat_Trousers_Fabric":  ((0.066, 0.058, 0.048), 0.00, 0.84, 1.00),
    "Mat_Hair_SaltPepper":  ((0.055, 0.048, 0.042), 0.00, 0.64, 1.00),
    "Mat_Leather_Worn":     ((0.068, 0.029, 0.012), 0.00, 0.44, 1.00),
    "Mat_Brass_Antique":    ((0.62, 0.43, 0.14),    0.92, 0.34, 1.00),
    "Mat_Button_Horn":      ((0.095, 0.048, 0.019), 0.00, 0.32, 1.00),
    "Mat_Apron_Cotton":     ((0.52, 0.46, 0.38),    0.00, 0.82, 1.00),
    "Mat_Shoe_Laces":       ((0.026, 0.016, 0.010), 0.00, 0.65, 1.00),
    "Mat_Shoe_Sole":        ((0.022, 0.014, 0.009), 0.00, 0.62, 1.00),
    "Mat_Eye_Sclera":       ((0.72, 0.65, 0.58),    0.00, 0.14, 1.00),
    "Mat_Eye_Iris":         ((0.062, 0.028, 0.011), 0.00, 0.16, 1.00),
    "Mat_Eye_Cornea":       ((0.95, 0.97, 1.00),    0.00, 0.04, 0.12),
    "Mat_Porcelain_Saucer": ((0.84, 0.81, 0.76),    0.00, 0.12, 1.00),
    "Mat_Silver_Spoon":     ((0.82, 0.81, 0.78),    0.95, 0.24, 1.00),
    "Mat_Tea_Glass":        ((0.92, 0.96, 0.98),    0.00, 0.06, 0.22),
    "Mat_Tea_Liquid":       ((0.42, 0.055, 0.010),  0.00, 0.08, 0.88),
}

HEAD_PARTS = {
    "Head_Neck_Sculpt", "Ears", "Eyebrows", "Eye_L", "Eye_R",
    "Eye_Cornea_L", "Eye_Cornea_R", "FlatCap_Kasket", "FlatCap_Button",
    "Hair_UnderCap", "Mustache_Pala"
}
RIGHT_ARM_PARTS = {"Shirt_Sleeve_R", "Forearm_Hand_R"}
TEA_PROP_PARTS = {"Tea_Glass_InceBelli", "Tea_Liquid", "Tea_Saucer", "Tea_Spoon"}
LEFT_ARM_PARTS = {"Shirt_Sleeve_L", "Forearm_Hand_L"}
UPPER_BODY_PARTS = {
    "Waistcoat_Cepken", "Waistcoat_Buttons", "PocketWatch_Chain",
    "Shirt_Torso_Collar", "Belt_Leather", "Belt_Buckle", "Kahveci_ApronCloth"
}
LEFT_SHOE_PARTS = {"Shoe_Upper_L", "Shoe_Sole_L", "Shoe_Laces_L"}
RIGHT_SHOE_PARTS = {"Shoe_Upper_R", "Shoe_Sole_R", "Shoe_Laces_R"}
LOWER_BODY_PARTS = {"Trousers_Classic"}


def simplify_materials():
    for mat in bpy.data.materials:
        spec = MATERIAL_SPECS.get(mat.name)
        if not spec:
            continue
        rgb, metallic, roughness, alpha = spec
        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        bsdf.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if "Alpha" in bsdf.inputs:
            bsdf.inputs["Alpha"].default_value = alpha
        nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])


def make_empty(name, loc, parent=None):
    empty = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(empty)
    empty.location = Vector(loc)
    if parent:
        empty.parent = parent
        empty.matrix_parent_inverse = parent.matrix_world.inverted()
    bpy.context.view_layer.update()
    return empty


def reparent_keep_world(obj, parent):
    mw = obj.matrix_world.copy()
    obj.parent = parent
    obj.matrix_parent_inverse = parent.matrix_world.inverted()
    obj.matrix_world = mw


def main():
    os.makedirs(OUT_DIR, exist_ok=True)

    # Remove non-character studio objects.
    for obj in list(bpy.data.objects):
        if obj.type in ("CAMERA", "LIGHT") or obj.name == "Studio_Backdrop":
            bpy.data.objects.remove(obj, do_unlink=True)

    # Apply transforms & game-ready optimized modifiers (avoid 16x subsurf explosion on already dense meshes).
    bpy.ops.object.select_all(action="DESELECT")
    mesh_objs = [o for o in bpy.data.objects if o.type == "MESH"]
    total_verts = 0
    for obj in mesh_objs:
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        base_verts = len(obj.data.vertices)
        for mod in list(obj.modifiers):
            if mod.type == "SUBSURF":
                if base_verts >= 1400:
                    obj.modifiers.remove(mod)
                    continue
                mod.levels = 1
                mod.render_levels = 1
            try:
                bpy.ops.object.modifier_apply(modifier=mod.name)
            except Exception:
                pass
        for poly in obj.data.polygons:
            poly.use_smooth = True
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        total_verts += len(obj.data.vertices)
        obj.select_set(False)
    print(f"CEMAL_VERTS: {total_verts}")

    simplify_materials()

    # Rotate 180 deg around Z so Cemal faces +Y in Blender -> +Z forward in Unity after FBX conversion.
    root = make_empty("CemalRoot", (0.0, 0.0, 0.0))
    for obj in mesh_objs:
        reparent_keep_world(obj, root)
    root.rotation_euler = (0.0, 0.0, math.pi)
    bpy.context.view_layer.update()

    # Apply root rotation onto meshes so all pivots use clean +Y forward coordinates.
    for obj in mesh_objs:
        mw = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = mw
    root.rotation_euler = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()

    for obj in mesh_objs:
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        obj.select_set(False)

    # Build clean procedural animation pivot hierarchy (post-180 deg rotation: +Y is front, +X is Cemal's right).
    body_pivot = make_empty("BodyPivot", (0.0, 0.0, 0.0), root)
    upper_pivot = make_empty("UpperBody", (0.0, 0.0, 0.99), body_pivot)
    head_pivot = make_empty("HeadPivot", (0.0, 0.01, 1.42), upper_pivot)
    right_arm_pivot = make_empty("RightArmPivot", (0.21, 0.02, 1.33), upper_pivot)
    tea_prop_pivot = make_empty("TeaProp", (0.16, 0.32, 1.18), right_arm_pivot)
    left_arm_pivot = make_empty("LeftArmPivot", (-0.21, 0.02, 1.33), upper_pivot)
    left_foot_pivot = make_empty("LeftFoot", (-0.09, 0.05, 0.06), body_pivot)
    right_foot_pivot = make_empty("RightFoot", (0.10, 0.13, 0.06), body_pivot)

    for obj in mesh_objs:
        name = obj.name
        if name in HEAD_PARTS:
            reparent_keep_world(obj, head_pivot)
        elif name in TEA_PROP_PARTS:
            reparent_keep_world(obj, tea_prop_pivot)
        elif name in RIGHT_ARM_PARTS:
            reparent_keep_world(obj, right_arm_pivot)
        elif name in LEFT_ARM_PARTS:
            reparent_keep_world(obj, left_arm_pivot)
        elif name in UPPER_BODY_PARTS:
            reparent_keep_world(obj, upper_pivot)
        elif name in LEFT_SHOE_PARTS:
            reparent_keep_world(obj, left_foot_pivot)
        elif name in RIGHT_SHOE_PARTS:
            reparent_keep_world(obj, right_foot_pivot)
        else:
            reparent_keep_world(obj, body_pivot)

    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=OUT_FBX,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"EMPTY", "MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        bake_anim=False,
        path_mode="AUTO",
    )
    print(f"CEMAL_EXPORT_OK: {OUT_FBX} ({os.path.getsize(OUT_FBX)} bytes)")


if __name__ == "__main__":
    main()
