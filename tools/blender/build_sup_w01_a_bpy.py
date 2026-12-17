"""EIRANIA Phase 3 — SUP_W01_A Pure Python `bpy` Headless Fallback Builder.

Executes the exact same shared geometry/shader/rig/animation blocks from
`build_sup_w01_a_mcp.py` directly inside `blender --background` (no MCP required),
for CI verification, fallback recovery, and Google Colab Ultra batch runs.

Usage:
  blender --background --factory-startup --python tools/blender/build_sup_w01_a_bpy.py -- \
    --out-dir path/to/output_dir
"""

import argparse
import math
import pathlib
import sys
import time

import bpy

SCRIPT_DIR = pathlib.Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from build_sup_w01_a_mcp import (
    ANIM_SPECS,
    CODE_BUILD_GEOMETRY,
    CODE_SETUP_SHADERS,
    make_finalize_rig_and_anims_code,
)


def bake_img(obj, name, size, kind, samples, margin, out_path: pathlib.Path, colorspace: str):
    img = bpy.data.images.new(name, width=size, height=size, alpha=False)
    img.colorspace_settings.name = colorspace
    img.filepath_raw = str(out_path)
    img.file_format = "PNG"
    nodes_created = []
    for mat in obj.data.materials:
        nt = mat.node_tree
        nd = nt.nodes.new("ShaderNodeTexImage")
        nd.image = img
        nt.nodes.active = nd
        nodes_created.append((nt, nd))
    bpy.context.scene.cycles.samples = samples
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.bake(type=kind, margin=margin, use_clear=True)
    img.save()
    for nt, nd in nodes_created:
        nt.nodes.remove(nd)
    return img


def main():
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--out-dir", required=True)
    args = ap.parse_args(argv)
    out_dir = pathlib.Path(args.out_dir)
    anim_dir = out_dir / "Animations"
    anim_dir.mkdir(parents=True, exist_ok=True)

    t0 = time.perf_counter()
    # Keep default UI areas (use_empty=False) so bpy.ops.uv.smart_project has a valid context,
    # then clear the default Cube/Camera/Light objects cleanly.
    bpy.ops.wm.read_factory_settings(use_empty=False)
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    ns = {}
    exec(CODE_BUILD_GEOMETRY, ns, ns)

    lod0 = bpy.data.objects["SK_SUP_W01_A_LOD0"]
    bpy.ops.object.select_all(action="DESELECT")
    lod0.select_set(True)
    bpy.context.view_layer.objects.active = lod0
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.remove_doubles(threshold=0.0001)
    bpy.ops.mesh.delete_loose()
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.mesh.select_mode(type="FACE")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.context.tool_settings.use_uv_select_sync = True
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.012)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_smooth()

    exec(CODE_SETUP_SHADERS, ns, ns)
    bpy.context.scene.render.engine = "CYCLES"
    bpy.context.scene.cycles.device = "CPU"
    alb = out_dir / "T_SUP_W01_A_Albedo.png"
    ao = out_dir / "T_SUP_W01_A_AO.png"
    lan = out_dir / "T_SUP_W01_A_Lantern.png"
    bake_img(lod0, "T_SUP_W01_A_Albedo", 512, "EMIT", 12, 6, alb, "sRGB")
    ca = lod0.data.color_attributes["BakeMeta"]
    for i, v in enumerate(lod0.data.vertices):
        if abs(ca.data[i].color[0] - 0.4) < 0.05:
            v.co.y -= 0.045
    lod0.data.update()
    bake_img(lod0, "T_SUP_W01_A_AO", 512, "AO", 16, 6, ao, "Non-Color")
    for i, v in enumerate(lod0.data.vertices):
        if abs(ca.data[i].color[0] - 0.4) < 0.05:
            v.co.y += 0.045
    lod0.data.update()
    bake_img(lod0, "T_SUP_W01_A_Lantern", 256, "EMIT", 8, 4, lan, "sRGB")

    exec(make_finalize_rig_and_anims_code(str(alb), str(ao), str(lan)), ns, ns)
    for dst_nm in ("SK_SUP_W01_A_LOD1", "SK_SUP_W01_A_LOD2"):
        lo = bpy.data.objects[dst_nm]
        bpy.ops.object.select_all(action="DESELECT")
        lo.select_set(True)
        bpy.context.view_layer.objects.active = lo
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.delete_loose()
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.shade_smooth()
    bpy.ops.wm.save_as_mainfile(filepath=str(out_dir / "SUP_W01_A.blend"), compress=True)

    sk_fbx = out_dir / "SK_SUP_W01_A.fbx"
    bpy.ops.object.select_all(action="DESELECT")
    for nm in ("Armature", "SK_SUP_W01_A_LOD0", "SK_SUP_W01_A_LOD1", "SK_SUP_W01_A_LOD2"):
        bpy.data.objects[nm].select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(sk_fbx), use_selection=True, object_types={"ARMATURE", "MESH"},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        use_space_transform=True, bake_space_transform=False, axis_forward="-Z", axis_up="Y",
        mesh_smooth_type="FACE", use_mesh_modifiers=False, use_tspace=False,
        add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
        use_armature_deform_only=True, armature_nodetype="NULL", bake_anim=False,
    )

    arm = bpy.data.objects["Armature"]
    sc = bpy.context.scene
    for nm, nf, _, _ in ANIM_SPECS:
        a_arm = bpy.data.actions[f"ACT_ARM_{nm}"]
        a_sk = bpy.data.actions[f"ACT_SK_{nm}"]
        arm.animation_data.action = a_arm
        if hasattr(a_arm, "slots") and len(a_arm.slots):
            arm.animation_data.action_slot = a_arm.slots[0]
        lod0.data.shape_keys.animation_data.action = a_sk
        if hasattr(a_sk, "slots") and len(a_sk.slots):
            lod0.data.shape_keys.animation_data.action_slot = a_sk.slots[0]
        sc.frame_start, sc.frame_end = 1, nf
        sc.frame_set(1)
        bpy.ops.object.select_all(action="DESELECT")
        arm.select_set(True)
        lod0.select_set(True)
        bpy.ops.export_scene.fbx(
            filepath=str(anim_dir / f"ANIM_SUP_W01_A_{nm}.fbx"),
            use_selection=True, object_types={"ARMATURE", "MESH"},
            global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
            use_space_transform=True, bake_space_transform=False, axis_forward="-Z", axis_up="Y",
            mesh_smooth_type="FACE", use_mesh_modifiers=False, use_tspace=False,
            add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
            use_armature_deform_only=True, armature_nodetype="NULL",
            bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
            bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
            bake_anim_step=1.0, bake_anim_simplify_factor=0.2,
        )
    print(f"[PASS] SUP_W01_A bpy fallback complete in {(time.perf_counter()-t0):.2f}s -> {sk_fbx}")


if __name__ == "__main__":
    main()
