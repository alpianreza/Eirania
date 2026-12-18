"""EIRANIA Blender -> Unity FBX Exporter (M3 Track A).

Runs validate_eirania_rig first and exports FBX 7.4 Binary matching shared_rig_contract.json.

Usage:
  blender --background model.blend --python tools/blender/export_eirania_fbx.py -- \
    --contract unity-project/Assets/_Eirania/Resources/Contracts/shared_rig_contract.json \
    --out path/to/SK_ASSET.fbx [--mode mesh|anim|both] [--dummy]
"""

import argparse
import sys
from pathlib import Path

import bpy

SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from validate_eirania_rig import validate_scene


def parse_args():
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1:]
    else:
        argv = []
    ap = argparse.ArgumentParser()
    ap.add_argument("--contract", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--mode", choices=("mesh", "anim", "both"), default="mesh")
    ap.add_argument("--dummy", action="store_true")
    return ap.parse_args(argv)


def export_fbx(out_path: str, mode: str = "mesh"):
    out_p = Path(out_path)
    out_p.parent.mkdir(parents=True, exist_ok=True)

    obj_types = {"ARMATURE", "MESH"}
    bake_anim = mode in ("anim", "both")
    if mode == "anim":
        obj_types = {"ARMATURE"}

    bpy.ops.export_scene.fbx(
        filepath=str(out_p),
        use_selection=False,
        object_types=obj_types,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        use_space_transform=True,
        bake_space_transform=False,  # Matches Lenteru & Unity Generic skinned FBX (avoids -90 deg X armature flip)
        axis_forward="-Z",
        axis_up="Y",
        mesh_smooth_type="FACE",
        use_mesh_modifiers=False,  # Keep Armature modifier & shape keys intact
        use_tspace=False,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        use_armature_deform_only=True,
        armature_nodetype="NULL",
        bake_anim=bake_anim,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=bake_anim,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.25,
        path_mode="AUTO",
        embed_textures=False,
    )
    print(f"[EIRANIA-BLENDER-EXPORT] Exported {out_p} (mode={mode}, bytes={out_p.stat().st_size})")


def main():
    args = parse_args()
    rep = validate_scene(args.contract, args.dummy)
    if not rep["passed"]:
        print("[EIRANIA-BLENDER-EXPORT] ABORTED due to validation errors:", rep["errors"])
        sys.exit(1)
    export_fbx(args.out, args.mode)


if __name__ == "__main__":
    main()
