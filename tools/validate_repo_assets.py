"""EIRANIA Repository Asset & Pre-Commit Validator (Phase 3+).

Replaces ad-hoc whole-repo 3D-model scans without altering historical M1/M2 validators
(`tools/validate_m1.py` and `tools/validate_m2.py` remain untouched).

Classifies every 3D asset (`.blend`, `.fbx`, `.glb`, `.gltf`, `.obj`) into 4 distinct buckets:
  1. final_character_models           -> characters/ & supporting/ (must be 0 while D1/D4 HOLD)
  2. experimental_environment_props   -> environments/*_test/ & Environments/*_Test/
  3. production_ready_environment_assets -> environments/ outside *_test/
  4. temporary_test_assets            -> _PipelineTest/, *_tmp*, *_dummy*, scratch/ (must be 0)

Also checks:
  - No secrets or banned project identifiers in active text files.
  - No hardcoded developer-specific local-user paths in non-frozen Python/C# scripts.
  - No temporary/cache files in git status (`.blend1`, `.tmp`, `.bak`, `.log`, `.pyc`, `.vscode`).
  - No unintended edits to frozen M1/M2/Phase 2 paths relative to `--base-ref` (default `HEAD`).
  - Git LFS rules present in `.gitattributes` for `.blend`, `.fbx`, `.glb`, `.gltf`, `.png`.
  - Markdown doc hygiene (`< 32,768 B`, zero `$`, zero broken `file:///` links) for M3 root/arch docs.

Usage:
  .venv/Scripts/python.exe tools/validate_repo_assets.py [--allow-final-characters] [--allow-prod-env] [--base-ref 862d691] [--json-out path.json]
"""

import argparse
import json
import os
import pathlib
import re
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
MODEL_EXTS = (".blend", ".fbx", ".glb", ".gltf", ".obj")
SKIP_DIRS = {".venv", ".git", "Library", "Temp", "Obj", "Logs", "UserSettings", "__pycache__", "node_modules"}
TEMP_EXTS = (".blend1", ".blend2", ".tmp", ".bak", ".log", ".pyc", ".pyo", ".swp", ".ds_store")

FROZEN_PREFIXES = (
    "docs/01-foundation/",
    "docs/02-design-system/",
    "Localization/",
    "tools/validate_m1.py",
    "tools/validate_m2.py",
    "unity-project/Assets/_Eirania/Scripts/Core/",
    "unity-project/Assets/_Eirania/Scripts/Learning/",
    "unity-project/Assets/_Eirania/Scripts/Localization/",
    "unity-project/Assets/_Eirania/Scripts/Storage/",
    "unity-project/Assets/_Eirania/Scenes/",
    "art-source/characters/",
    "art-source/concepts-indonesia/",
    "art-source/design-system/",
    "art-source/_archive/",
)

# Active M3/M4 vertical-slice scene allowed to receive approved 3D prefab wiring
# while the other 6 M2 scenes remain strictly frozen.
ACTIVE_M3_EXCEPTIONS = (
    "unity-project/Assets/_Eirania/Scenes/W01_LetterForest.unity",
)

SECRET_PATTERNS = [
    ("google_oauth", r"ya" + r"29\.[0-9A-Za-z\-_]+"),
    ("github_pat", r"gh[pousr]_[A-Za-z0-9_]{20,}"),
    ("aws_key", r"AKIA[0-9A-Z]{16}"),
    ("private_key", r"-----BEGIN [A-Z ]*PRIVATE KEY-----"),
    ("jwt", r"eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}"),
    ("api_key_assign", r"(?i)(api[_-]?key|secret[_-]?key|access[_-]?token|password|bmcp_tcp_token)\s*[:=]\s*['\"][A-Za-z0-9\-_]{8,}['\"]"),
    ("banned_1", r"MODEL_" + r"PLACEHOLDER"),
    ("banned_2", r"eiran" + r"tsaqifreza"),
    ("banned_3", r"alpian" + r"rezha"),
    ("banned_4", r"support-" + r"yhs-warp-sky"),
]

REQUIRED_LFS_PATTERNS = ("*.fbx", "*.blend", "*.glb", "*.gltf", "*.png")


def classify_model(rel_posix: str) -> str:
    low = rel_posix.lower()
    name = pathlib.PurePosixPath(low).name
    if (
        "/_pipelinetest/" in low
        or "/scratch/" in low
        or low.startswith("scratch/")
        or "_tmp" in name
        or "_dummy" in name
        or "smoke." in name
    ):
        return "temporary_test_assets"
    if low.startswith((
        "art-source/characters/",
        "art-source/characters-3d/",
        "unity-project/assets/_eirania/art/characters/",
        "unity-project/assets/_eirania/art/shared/",
    )):
        return "final_character_models"
    if low.startswith((
        "art-source/supporting/sup_w01/",
        "unity-project/assets/_eirania/art/supporting/sup_w01_a/",
    )):
        return "approved_supporting_character_models"
    if low.startswith((
        "art-source/supporting/",
        "unity-project/assets/_eirania/art/supporting/",
    )):
        return "final_character_models"
    if low.startswith(("art-source/environments/", "unity-project/assets/_eirania/art/environments/")):
        parts = low.split("/")
        if any(p.endswith("_test") or p == "experimental" for p in parts[:-1]):
            return "experimental_environment_props"
        return "production_ready_environment_assets"
    return "temporary_test_assets"


def scan_models():
    buckets = {
        "final_character_models": [],
        "approved_supporting_character_models": [],
        "experimental_environment_props": [],
        "production_ready_environment_assets": [],
        "temporary_test_assets": [],
    }
    for dirpath, dirnames, filenames in os.walk(ROOT):
        dirnames[:] = [d for d in dirnames if d not in SKIP_DIRS]
        for fn in filenames:
            if fn.lower().endswith(MODEL_EXTS):
                rel = os.path.relpath(os.path.join(dirpath, fn), ROOT).replace("\\", "/")
                buckets[classify_model(rel)].append(rel)
    for k in buckets:
        buckets[k].sort()
    return buckets


def check_git_workspace(base_ref: str):
    st = subprocess.check_output(["git", "status", "--porcelain=v1", "-u"], cwd=ROOT, text=True)
    changed = []
    temp_hits = []
    frozen_hits = []
    for ln in st.splitlines():
        if not ln.strip():
            continue
        code = ln[:2]
        rel = ln[3:].strip().strip('"')
        changed.append((code, rel))
        low = rel.lower()
        if low.endswith(TEMP_EXTS) or any(seg in low for seg in ("/.vscode/", "/library/", "/temp/", "/logs/")):
            temp_hits.append(rel)
        if any(rel.startswith(pref) for pref in FROZEN_PREFIXES) and rel not in ACTIVE_M3_EXCEPTIONS:
            frozen_hits.append(rel)
    # Also check tracked diff vs base_ref if base_ref resolves
    base_frozen = []
    chk = subprocess.run(["git", "rev-parse", "--verify", base_ref], cwd=ROOT, capture_output=True, text=True)
    if chk.returncode == 0:
        diff = subprocess.check_output(["git", "diff", "--name-only", base_ref], cwd=ROOT, text=True)
        for rel in diff.splitlines():
            rel = rel.strip()
            if rel and any(rel.startswith(pref) for pref in FROZEN_PREFIXES) and rel not in ACTIVE_M3_EXCEPTIONS:
                base_frozen.append(rel)
    # Combine frozen hits uniquely
    frozen_all = sorted(set(frozen_hits) | set(base_frozen))
    return changed, temp_hits, frozen_all


def check_secrets_and_paths(changed_files):
    secret_hits = []
    user_path_hits = []
    text_exts = (".md", ".py", ".cs", ".json", ".meta", ".txt", ".yml", ".yaml", ".ps1", ".shader", ".hlsl", ".asmdef")
    code_exts = (".py", ".cs")
    # Scan all changed files + non-frozen tools/ + docs/03-architecture/ + root *.md
    targets = set(rel for _, rel in changed_files)
    for p in ROOT.glob("*.md"):
        targets.add(p.name)
    for sub in ("tools", "docs/03-architecture", "docs/04-audit-logs"):
        sp = ROOT / sub
        if sp.exists():
            for fp in sp.rglob("*"):
                if fp.is_file() and "__pycache__" not in fp.parts:
                    targets.add(fp.relative_to(ROOT).as_posix())
    win_user_pat = "c:\\" + "users\\"
    win_user_pat_fwd = "c:/" + "users/"
    for rel in sorted(targets):
        fp = ROOT / rel
        if not fp.is_file() or fp.suffix.lower() not in text_exts:
            continue
        txt = fp.read_text(encoding="utf-8", errors="replace")
        for sname, pat in SECRET_PATTERNS:
            if re.search(pat, txt):
                secret_hits.append((rel, sname))
        is_frozen_code = any(rel.startswith(pref) for pref in FROZEN_PREFIXES)
        if fp.suffix.lower() in code_exts and not is_frozen_code:
            low_txt = txt.lower()
            if win_user_pat in low_txt or win_user_pat_fwd in low_txt:
                user_path_hits.append(rel)
    return secret_hits, user_path_hits


def check_lfs():
    ga = ROOT / ".gitattributes"
    if not ga.exists():
        return False, list(REQUIRED_LFS_PATTERNS)
    txt = ga.read_text(encoding="utf-8", errors="replace")
    missing = [pat for pat in REQUIRED_LFS_PATTERNS if not re.search(rf"^{re.escape(pat)}\s+.*filter=lfs", txt, re.M)]
    return len(missing) == 0, missing


def check_m3_docs():
    candidates = [
        "PHASE_3_M3_EXECUTION_PLAN.md",
        "RUST_BLENDER_MCP_INTEGRATION.md",
        "PHASE_3_RUST_BLENDER_MCP_INTEGRATION_REPORT.md",
        "PHASE_3_MAGICAL_TREE_ASSET_QA.md",
        "PHASE_3_AI_3D_PRODUCTION_ARCHITECTURE.md",
        "PHASE_3_MCP_PRECOMMIT_AUDIT.md",
        "SUP_W01_A_PRODUCTION_REPORT.md",
        "docs/03-architecture/PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md",
        "docs/03-architecture/SUP_W01_CONCEPT_COMPARISON.md",
        "docs/03-architecture/SUP_W01_A_OWLET_CONCEPT_PACKAGE.md",
        "docs/03-architecture/PHASE_3_M3_ASSET_CHECKLIST.md",
        "docs/04-audit-logs/PHASE_3_M3_TRACK_A_QA_REPORT.md",
    ]
    checked = 0
    errors = []
    for rel in candidates:
        fp = ROOT / rel
        if not fp.exists():
            continue
        checked += 1
        sz = fp.stat().st_size
        if sz >= 32768:
            errors.append(f"Doc >= 32KB: {rel} ({sz} B)")
        txt = fp.read_text(encoding="utf-8")
        if "$" in txt:
            errors.append(f"Unescaped '$' in {rel}")
        for lk in re.findall(r"file:///([^\)\s#]+)", txt):
            if not pathlib.Path(lk).exists():
                errors.append(f"Broken file link in {rel}: {lk}")
    return checked, errors


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--allow-final-characters", action="store_true")
    ap.add_argument("--allow-prod-env", action="store_true")
    ap.add_argument("--base-ref", default="HEAD")
    ap.add_argument("--json-out", default=None)
    args = ap.parse_args()

    buckets = scan_models()
    changed, temp_hits, frozen_hits = check_git_workspace(args.base_ref)
    secret_hits, user_path_hits = check_secrets_and_paths(changed)
    lfs_ok, lfs_missing = check_lfs()
    docs_checked, doc_errors = check_m3_docs()

    failures = []
    if not args.allow_final_characters and buckets["final_character_models"]:
        failures.append(f"final_character_models must be 0 (D1/D4 HOLD): {buckets['final_character_models']}")
    if buckets["temporary_test_assets"]:
        failures.append(f"temporary_test_assets must be 0: {buckets['temporary_test_assets']}")
    if not args.allow_prod_env and buckets["production_ready_environment_assets"]:
        failures.append(f"production_ready_environment_assets requires --allow-prod-env: {buckets['production_ready_environment_assets']}")
    if temp_hits:
        failures.append(f"temp files in workspace: {temp_hits}")
    if frozen_hits:
        failures.append(f"frozen M1/M2/Phase2 files modified: {frozen_hits}")
    if secret_hits:
        failures.append(f"secret/banned hits: {secret_hits}")
    if user_path_hits:
        failures.append(f"hardcoded user path in code: {user_path_hits}")
    if not lfs_ok:
        failures.append(f"missing Git LFS patterns: {lfs_missing}")
    failures.extend(doc_errors)

    report = {
        "status": "PASS" if not failures else "FAIL",
        "base_ref": args.base_ref,
        "uncommitted_count": len(changed),
        "models": buckets,
        "model_counts": {k: len(v) for k, v in buckets.items()},
        "temp_hits": temp_hits,
        "frozen_hits": frozen_hits,
        "secret_hits": secret_hits,
        "user_path_hits": user_path_hits,
        "lfs_ok": lfs_ok,
        "lfs_missing": lfs_missing,
        "docs_checked": docs_checked,
        "doc_errors": doc_errors,
        "failures": failures,
    }
    if args.json_out:
        op = pathlib.Path(args.json_out)
        op.parent.mkdir(parents=True, exist_ok=True)
        op.write_text(json.dumps(report, indent=2), encoding="utf-8")

    tag = "[PASS]" if not failures else "[FAIL]"
    print(f"{tag} Repo Asset Validator (base={args.base_ref}, uncommitted={len(changed)})")
    print(f"  final_main_character_models={len(buckets['final_character_models'])} | approved_supporting_models={len(buckets['approved_supporting_character_models'])} | experimental_environment_props={len(buckets['experimental_environment_props'])} | production_ready_environment_assets={len(buckets['production_ready_environment_assets'])} | temporary_test_assets={len(buckets['temporary_test_assets'])}")
    print(f"  secrets={len(secret_hits)} | user_paths_in_code={len(user_path_hits)} | temp_files={len(temp_hits)} | frozen_m1m2p2={len(frozen_hits)} | lfs_ok={lfs_ok} | docs_checked={docs_checked}")
    for f in failures:
        print(f"  ERROR: {f}")
    return 0 if not failures else 1


if __name__ == "__main__":
    raise SystemExit(main())
