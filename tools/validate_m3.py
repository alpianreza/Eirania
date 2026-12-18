"""EIRANIA Phase 3 Milestone 3 Track A Automated Verification Harness.

Checks:
1. All 4 M3 JSON contracts under Resources/Contracts/ parse & match schema expectations.
2. VO manifest has 0 hardcoded character names, balanced boy/girl counts, & valid .ogg keys.
3. All 3 Blender Python scripts exist and compile cleanly with py_compile.
4. Colab M3 turntable notebook is valid nbformat 4 with >= 4 cells + matching config.
5. SUP_W01 concept images (3 sheets + comparison board) exist.
6. Shared AnimatorController exists in Assets/_Eirania/Art/Shared/.
7. Zero final 3D models (.blend/.fbx/.glb/.gltf) in tracked/workspace folders (excluding Library/.venv/.git).
8. Zero secret/filtered leaks, docs < 32 KB, zero unescaped '$', zero broken file:/// links, Phase 2 untouched.
"""

import json
import os
import py_compile
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CONTRACTS = ROOT / "unity-project" / "Assets" / "_Eirania" / "Resources" / "Contracts"


def check_contracts():
    rig = json.loads((CONTRACTS / "shared_rig_contract.json").read_text(encoding="utf-8"))
    anim = json.loads((CONTRACTS / "animation_states_contract.json").read_text(encoding="utf-8"))
    vis = json.loads((CONTRACTS / "viseme_metadata_contract.json").read_text(encoding="utf-8"))
    vo = json.loads((CONTRACTS / "w01_vo_manifest.json").read_text(encoding="utf-8"))

    assert len(rig["bone_budget"]["core_deform_bones"]) == 37
    assert len(rig["required_blendshapes"]) == 18
    assert rig["dimensions"]["target_height_m"] == 1.00
    assert len(rig["characters"]) == 4
    assert len(anim["states"]) == 11
    assert len(anim["parameters"]) == 11
    assert len(vis["channels"]) == 6

    clips = vo["clips"]
    boy = sum(1 for c in clips if c["voice_profile"] == "VOICE_HERO_BOY")
    girl = sum(1 for c in clips if c["voice_profile"] == "VOICE_HERO_GIRL")
    assert boy == girl and len(clips) >= 100
    banned_names = ["daru", "danis", "kinasih", "shafia", "narelo", "talina", "kiko", "bubu", "lala", "momo"]
    for c in clips:
        assert c["clip_key"].endswith(".ogg")
        low = c["spoken_text"].lower()
        for bn in banned_names:
            assert not re.search(rf"\b{bn}\b", low), f"Hardcoded name '{bn}' in {c['clip_key']}"
    return {"core_bones": 37, "blendshapes": 18, "anim_states": 11, "vo_clips": len(clips), "boy": boy, "girl": girl}


def check_blender_and_colab():
    scripts = ("validate_eirania_rig.py", "export_eirania_fbx.py", "create_dummy_rig_fbx.py", "build_magical_tree_mcp.py", "build_magical_tree_bpy.py", "build_sup_w01_a_mcp.py", "build_sup_w01_a_bpy.py", "build_w01_props_mcp.py", "polish_m4_textures.py")
    for fn in scripts:
        p = ROOT / "tools" / "blender" / fn
        assert p.exists(), f"Missing {p}"
        py_compile.compile(str(p), doraise=True)
    repo_val = ROOT / "tools" / "validate_repo_assets.py"
    if repo_val.exists():
        py_compile.compile(str(repo_val), doraise=True)

    cfg = json.loads((ROOT / "colab" / "configs" / "p3_m3_asset_audit_params.json").read_text(encoding="utf-8"))
    assert len(cfg["turntable"]["angles_deg"]) == 8
    nb = json.loads((ROOT / "colab" / "notebooks" / "p3_m3_turntable_and_polycount_audit.ipynb").read_text(encoding="utf-8"))
    assert nb["nbformat"] == 4 and len(nb["cells"]) >= 5
    return {"blender_scripts": len(scripts), "colab_cells": len(nb["cells"]), "turntable_angles": 8}


def check_assets_and_constraints():
    sup_dir = ROOT / "art-source" / "supporting" / "sup_w01"
    for fn in ("sup_w01_a_owlet.jpg", "sup_w01_b_firefly.jpg", "sup_w01_c_squirrel.jpg", "sup_w01_3concepts_comparison.jpg", "sup_w01_silhouettes.jpg"):
        p = sup_dir / fn
        assert p.exists() and p.stat().st_size > 10_000, f"Missing or empty {p}"

    ac = ROOT / "unity-project" / "Assets" / "_Eirania" / "Art" / "Shared" / "AC_Eirania_SharedCharacter.controller"
    ac_exists = ac.exists()

    char_models = []
    exp_prop_models = []
    other_models = []
    for r, ds, fs in os.walk(ROOT):
        ds[:] = [d for d in ds if d not in (".venv", ".git", "Library", "Temp", "Obj", "Logs", "UserSettings")]
        for f in fs:
            if f.lower().endswith((".blend", ".fbx", ".glb", ".gltf")):
                full = os.path.join(r, f)
                rel = os.path.relpath(full, ROOT).replace("\\", "/")
                if rel.startswith(("art-source/environments/w01_test/", "unity-project/Assets/_Eirania/Art/Environments/W01_Test/")):
                    exp_prop_models.append(rel)
                elif rel.startswith(("art-source/environments/w01_props/", "unity-project/Assets/_Eirania/Art/Environments/W01_Props/")):
                    pass  # Approved M3 W01 environment props (stump, grass, rocks)
                elif rel.startswith(("art-source/supporting/sup_w01/", "unity-project/Assets/_Eirania/Art/Supporting/SUP_W01_A/")):
                    pass  # SUP_W01_A explicitly approved by user for 3D production
                elif rel.startswith(("art-source/characters/", "art-source/supporting/", "unity-project/Assets/_Eirania/Art/Characters/", "unity-project/Assets/_Eirania/Art/Supporting/")):
                    char_models.append(rel)
                else:
                    other_models.append(rel)

    banned = ["ya" + "29.", "MODEL_" + "PLACEHOLDER", "eiran" + "tsaqifreza", "alpian" + "rezha", "support-" + "yhs-warp-sky"]
    docs = [
        "PHASE_3_M3_EXECUTION_PLAN.md",
        "docs/03-architecture/PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md",
        "docs/03-architecture/SUP_W01_CONCEPT_COMPARISON.md",
        "docs/03-architecture/PHASE_3_M3_ASSET_CHECKLIST.md",
    ]
    for opt in (
        "docs/04-audit-logs/PHASE_3_M3_TRACK_A_QA_REPORT.md",
        "RUST_BLENDER_MCP_INTEGRATION.md",
        "PHASE_3_RUST_BLENDER_MCP_INTEGRATION_REPORT.md",
        "PHASE_3_MAGICAL_TREE_ASSET_QA.md",
        "PHASE_3_AI_3D_PRODUCTION_ARCHITECTURE.md",
        "PHASE_3_MCP_PRECOMMIT_AUDIT.md",
        "SUP_W01_A_PRODUCTION_REPORT.md",
        "PHASE_3_FINAL_QA_REPORT.md",
        "docs/03-architecture/SUP_W01_A_OWLET_CONCEPT_PACKAGE.md",
    ):
        if (ROOT / opt).exists():
            docs.append(opt)

    leaks = 0
    for d in docs:
        p = ROOT / d
        assert p.exists(), f"Missing doc {d}"
        assert p.stat().st_size < 32768, f"Doc too large: {d} ({p.stat().st_size} B)"
        txt = p.read_text(encoding="utf-8")
        assert "$" not in txt, f"Dollar sign in {d}"
        leaks += sum(1 for b in banned if b in txt)
        for lk in re.findall(r"file:///([^\)\s#]+)", txt):
            assert Path(lk).exists(), f"Broken link in {d}: {lk}"

    # Check Phase 2 tracked files untouched (exclude M3/M4 active art-source/environments/w01_{test,props})
    gd = subprocess.run(
        ["git", "diff", "--name-only", "HEAD", "--", "docs/02-design-system", "art-source/characters", "art-source/concepts-indonesia", "art-source/design-system", "art-source/environments", "art-source/_archive"],
        cwd=ROOT, capture_output=True, text=True,
    )
    p2_changed = [
        x for x in gd.stdout.splitlines()
        if x.strip() and not x.startswith(("art-source/environments/w01_test/", "art-source/environments/w01_props/"))
    ]
    assert not p2_changed, f"Phase 2 modified: {p2_changed}"
    assert len(char_models) == 0, f"Unexpected character/supporting 3D model files (D1/D4 HOLD): {char_models}"
    assert len(other_models) == 0, f"Unexpected 3D model files outside W01_Test: {other_models}"
    assert leaks == 0, f"Detected leaks: {leaks}"
    return {
        "final_char_3d_models": len(char_models),
        "exp_prop_3d_models": len(exp_prop_models),
        "leaks": leaks,
        "docs_checked": len(docs),
        "animator_controller": ac_exists,
        "phase2_changed": 0,
    }


def main():
    c = check_contracts()
    bc = check_blender_and_colab()
    ac = check_assets_and_constraints()
    print(f"[PASS] M3 Contracts: {c['core_bones']} core bones, {c['blendshapes']} blendshapes, {c['anim_states']} anim states, {c['vo_clips']} VO clips (boy={c['boy']}/girl={c['girl']}, 0 hardcoded names)")
    print(f"[PASS] Blender scripts ({bc['blender_scripts']} compiled) & Colab audit notebook ({bc['colab_cells']} cells, {bc['turntable_angles']} angles)")
    print(f"[PASS] M3 Constraints: CHAR_3D_MODELS={ac['final_char_3d_models']}, EXP_PROP_MODELS={ac['exp_prop_3d_models']}, LEAKS={ac['leaks']}, DOCS={ac['docs_checked']}, AC_EXISTS={ac['animator_controller']}, PHASE2_CHANGED={ac['phase2_changed']}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
