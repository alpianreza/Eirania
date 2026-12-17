"""EIRANIA Blender Pre-Export Validator (M3 Track A).

Usage:
  blender --background model.blend --python tools/blender/validate_eirania_rig.py -- \
    --contract unity-project/Assets/_Eirania/Resources/Contracts/shared_rig_contract.json \
    --out report.json [--dummy]
"""

import argparse
import json
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1:]
    else:
        argv = []
    ap = argparse.ArgumentParser()
    ap.add_argument("--contract", required=True)
    ap.add_argument("--out", default="")
    ap.add_argument("--dummy", action="store_true")
    return ap.parse_args(argv)


def validate_scene(contract_path: str, dummy_mode: bool = False) -> dict:
    contract = json.loads(Path(contract_path).read_text(encoding="utf-8"))
    dim = contract["dimensions"]
    geo = contract["geometry_budget"]
    bone_cfg = contract["bone_budget"]
    core_bones = {b["name"] for b in bone_cfg["core_deform_bones"]}
    req_shapes = set(contract["required_blendshapes"])

    errors = []
    warnings = []

    armatures = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    meshes = [o for o in bpy.data.objects if o.type == "MESH" and not o.name.endswith(("_LOD1", "_LOD2"))]

    if len(armatures) != 1:
        errors.append(f"Expected exactly 1 Armature, found {len(armatures)}")
    if not meshes:
        errors.append("No LOD0 mesh objects found")

    deform_bones = set()
    if armatures:
        arm = armatures[0]
        if (arm.scale - Vector((1.0, 1.0, 1.0))).length > 0.001:
            errors.append(f"Armature scale not applied: {tuple(arm.scale)}")
        for b in arm.data.bones:
            if b.use_deform:
                deform_bones.add(b.name)
        if not (bone_cfg["min_total_bones"] <= len(deform_bones) <= bone_cfg["max_total_bones"]):
            errors.append(f"Deform bone count {len(deform_bones)} outside [{bone_cfg['min_total_bones']}..{bone_cfg['max_total_bones']}]")
        missing_bones = sorted(core_bones - deform_bones)
        if missing_bones:
            errors.append(f"Missing core bones ({len(missing_bones)}): {missing_bones[:10]}")

    total_tris = 0
    materials = set()
    found_shapes = set()
    min_z = float("inf")
    max_z = float("-inf")
    non_manifold_edges = 0
    uv_oob = 0

    depsgraph = bpy.context.evaluated_depsgraph_get()
    for obj in meshes:
        if (obj.scale - Vector((1.0, 1.0, 1.0))).length > 0.001:
            errors.append(f"Mesh '{obj.name}' scale not applied: {tuple(obj.scale)}")
        for slot in obj.material_slots:
            if slot.material is not None:
                materials.add(slot.material.name)
        if obj.data.shape_keys:
            for kb in obj.data.shape_keys.key_blocks:
                if kb.name != "Basis":
                    found_shapes.add(kb.name)

        ev = obj.evaluated_get(depsgraph)
        me = ev.to_mesh()
        me.calc_loop_triangles()
        total_tris += len(me.loop_triangles)
        for v in me.vertices:
            wz = (obj.matrix_world @ v.co).z
            if wz < min_z:
                min_z = wz
            if wz > max_z:
                max_z = wz

        bm = bmesh.new()
        bm.from_mesh(obj.data)
        for e in bm.edges:
            if not e.is_manifold:
                non_manifold_edges += 1
        uv_layer = bm.loops.layers.uv.active
        if uv_layer is None:
            errors.append(f"Mesh '{obj.name}' has no active UV map")
        else:
            for f in bm.faces:
                for loop in f.loops:
                    u, v = loop[uv_layer].uv
                    if u < -0.001 or u > 1.001 or v < -0.001 or v > 1.001:
                        uv_oob += 1
        bm.free()
        ev.to_mesh_clear()

    height_m = (max_z - min_z) if min_z < max_z else 0.0
    min_tris = geo["lod0_dummy_min_tris"] if dummy_mode else geo["lod0_min_tris"]
    if not (min_tris <= total_tris <= geo["lod0_max_tris"]):
        errors.append(f"LOD0 triangles {total_tris} outside [{min_tris}..{geo['lod0_max_tris']}]")
    if len(materials) > geo["max_materials"]:
        errors.append(f"Material count {len(materials)} exceeds max {geo['max_materials']}")
    if abs(height_m - dim["target_height_m"]) > dim["height_tolerance_m"]:
        errors.append(f"Height {height_m:.3f}m outside {dim['target_height_m']:.2f}m +/- {dim['height_tolerance_m']:.2f}m")
    if min_z != float("inf") and abs(min_z) > dim["pivot_tolerance_m"]:
        errors.append(f"Lowest vertex Z={min_z:.3f}m exceeds pivot tolerance +/- {dim['pivot_tolerance_m']:.2f}m")

    missing_shapes = sorted(req_shapes - found_shapes)
    if missing_shapes:
        errors.append(f"Missing blendshapes ({len(missing_shapes)}): {missing_shapes[:10]}")
    if geo.get("require_manifold") and non_manifold_edges > 0:
        warnings.append(f"Non-manifold edges detected: {non_manifold_edges}")
    if geo.get("require_uv_in_01_bounds") and uv_oob > 0:
        warnings.append(f"UV coordinates outside [0,1]: {uv_oob} loops")

    return {
        "passed": len(errors) == 0,
        "dummy_mode": dummy_mode,
        "blender_version": bpy.app.version_string,
        "deform_bones": len(deform_bones),
        "triangles_lod0": total_tris,
        "materials": sorted(materials),
        "blendshapes": len(found_shapes),
        "height_m": round(height_m, 4),
        "min_z_m": round(min_z, 4) if min_z != float("inf") else None,
        "non_manifold_edges": non_manifold_edges,
        "uv_oob_loops": uv_oob,
        "errors": errors,
        "warnings": warnings,
    }


def main():
    args = parse_args()
    rep = validate_scene(args.contract, args.dummy)
    text = json.dumps(rep, indent=2)
    print("[EIRANIA-BLENDER-VALIDATE]", text)
    if args.out:
        out_p = Path(args.out)
        out_p.parent.mkdir(parents=True, exist_ok=True)
        out_p.write_text(text + "\n", encoding="utf-8")
    sys.exit(0 if rep["passed"] else 1)


if __name__ == "__main__":
    main()
