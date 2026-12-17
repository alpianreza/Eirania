"""Creates a pure geometric dummy rigged cylinder (NOT a character model) matching
shared_rig_contract.json (37 core bones, 1.00m height, 18 shape keys, 1 material, 1 UV map)
to verify the end-to-end Blender -> FBX -> Unity AssetPostprocessor -> EiraniaAssetValidator pipeline.

Usage:
  blender --background --python tools/blender/create_dummy_rig_fbx.py -- \
    --contract unity-project/Assets/_Eirania/Resources/Contracts/shared_rig_contract.json \
    --out scratch/SK_DUMMY_RIG_TEST.fbx --report scratch/dummy_blender_report.json
"""

import argparse
import json
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from export_eirania_fbx import export_fbx
from validate_eirania_rig import validate_scene


def unity_to_blender(vec3):
    # Unity (+X left, +Y up, +Z forward) -> Blender (-X left, -Y forward, +Z up)
    x, y, z = vec3
    return Vector((-x, -z, y))


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1:]
    else:
        argv = []
    ap = argparse.ArgumentParser()
    ap.add_argument("--contract", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--report", default="")
    return ap.parse_args(argv)


def main():
    args = parse_args()
    contract = json.loads(Path(args.contract).read_text(encoding="utf-8"))
    core_bones = contract["bone_budget"]["core_deform_bones"]
    req_shapes = contract["required_blendshapes"]

    # Reset scene to empty
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.fps = 30

    # 1. Build Armature with exact 37 core deform bones
    arm_data = bpy.data.armatures.new("Armature_SharedRig")
    arm_obj = bpy.data.objects.new("Armature_SharedRig", arm_data)
    scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    edit_bones = {}
    for b in core_bones:
        eb = arm_data.edit_bones.new(b["name"])
        eb.head = unity_to_blender(b["head"])
        tail = unity_to_blender(b["tail"])
        if (tail - eb.head).length < 0.005:
            tail = eb.head + Vector((0.0, 0.0, 0.03))
        eb.tail = tail
        eb.use_deform = True
        edit_bones[b["name"]] = eb

    for b in core_bones:
        if b["parent"]:
            edit_bones[b["name"]].parent = edit_bones[b["parent"]]

    bpy.ops.object.mode_set(mode="OBJECT")

    # 2. Build pure geometric 1.00m closed cylinder dummy (feet on z=0, top on z=1.00)
    me = bpy.data.meshes.new("SK_DUMMY_RIG_TEST_Mesh")
    mesh_obj = bpy.data.objects.new("SK_DUMMY_RIG_TEST", me)
    scene.collection.objects.link(mesh_obj)

    bm = bmesh.new()
    segs = 20
    rings = 5  # 20 * 5 = 100 verts (> 37 core bones so every bone binds at least 1 vert)
    ring_verts = []
    for r in range(rings):
        z = r / float(rings - 1)  # 0.0 .. 1.0m
        rad = 0.14 if 0 < r < rings - 1 else 0.12
        row = []
        import math
        for s in range(segs):
            ang = 2.0 * math.pi * s / segs
            row.append(bm.verts.new((rad * math.cos(ang), rad * math.sin(ang), z)))
        ring_verts.append(row)

    for r in range(rings - 1):
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((ring_verts[r][s], ring_verts[r][sn], ring_verts[r + 1][sn], ring_verts[r + 1][s]))
    # Bottom & top caps (manifold closed volume)
    bm.faces.new(list(reversed(ring_verts[0])))
    bm.faces.new(ring_verts[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    uv_layer = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for loop in f.loops:
            co = loop.vert.co
            u = (co.x + 0.14) / 0.28
            v = co.z
            loop[uv_layer].uv = (max(0.01, min(0.99, u)), max(0.01, min(0.99, v)))

    bm.to_mesh(me)
    bm.free()

    # 3. Assign 1 material
    mat = bpy.data.materials.new("M_DUMMY_PIPE_TEST")
    mat.use_nodes = True
    mesh_obj.data.materials.append(mat)

    # 4. Bind mesh to Armature & assign weights across all 37 deform bones
    mesh_obj.parent = arm_obj
    mod = mesh_obj.modifiers.new("Armature", "ARMATURE")
    mod.object = arm_obj

    vgroups = []
    for b in core_bones:
        vgroups.append(mesh_obj.vertex_groups.new(name=b["name"]))
    for vi in range(len(me.vertices)):
        vg = vgroups[vi % len(vgroups)]
        vg.add([vi], 1.0, "REPLACE")

    # 5. Add Basis + all 18 required shape keys with small non-zero delta so Unity preserves them
    mesh_obj.shape_key_add(name="Basis", from_mix=False)
    for idx, sk_name in enumerate(req_shapes):
        sk = mesh_obj.shape_key_add(name=sk_name, from_mix=False)
        target_v = (idx * 3) % len(me.vertices)
        sk.data[target_v].co.y -= 0.001  # tiny delta inside Y (does not affect 1.00m Z height)

    # 6. Add tiny 5-frame dummy animation on Hips to verify animation export
    scene.frame_start = 1
    scene.frame_end = 5
    hips_pb = arm_obj.pose.bones["Hips"]
    hips_pb.rotation_mode = "XYZ"
    hips_pb.rotation_euler = (0.0, 0.0, 0.0)
    hips_pb.keyframe_insert(data_path="rotation_euler", frame=1)
    hips_pb.rotation_euler = (0.05, 0.0, 0.0)
    hips_pb.keyframe_insert(data_path="rotation_euler", frame=3)
    hips_pb.rotation_euler = (0.0, 0.0, 0.0)
    hips_pb.keyframe_insert(data_path="rotation_euler", frame=5)

    # 7. Validate & Export
    rep = validate_scene(args.contract, dummy_mode=True)
    if args.report:
        rp = Path(args.report)
        rp.parent.mkdir(parents=True, exist_ok=True)
        rp.write_text(json.dumps(rep, indent=2) + "\n", encoding="utf-8")
    print("[EIRANIA-DUMMY-BLENDER]", json.dumps(rep))
    if not rep["passed"]:
        sys.exit(1)

    export_fbx(args.out, mode="both")


if __name__ == "__main__":
    main()
