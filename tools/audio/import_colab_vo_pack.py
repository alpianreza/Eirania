"""Extracts and verifies the Colab-generated M4 102-clip VO zip into Unity Resources/Audio."""

import argparse
import json
import pathlib
import sys
import zipfile

REPO_ROOT = pathlib.Path(__file__).resolve().parents[2]
MANIFEST = REPO_ROOT / "unity-project/Assets/_Eirania/Resources/Contracts/w01_vo_manifest.json"
AUDIO_DIR = REPO_ROOT / "unity-project/Assets/_Eirania/Resources/Audio"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("zip_path", help="Path to eirania_m4_w01_vo_102_pack.zip downloaded from Colab")
    ap.add_argument("--id-only", action="store_true", help="Only extract id-ID VO + viseme files")
    args = ap.parse_args()

    zp = pathlib.Path(args.zip_path).resolve()
    if not zp.is_file():
        raise SystemExit(f"Zip not found: {zp}")

    extracted = 0
    with zipfile.ZipFile(zp, "r") as zf:
        for info in zf.infolist():
            if info.is_dir():
                continue
            rel = pathlib.PurePosixPath(info.filename.replace("\\", "/"))
            if rel.is_absolute() or ".." in rel.parts:
                raise SystemExit(f"Unsafe zip entry: {info.filename}")
            if not rel.suffix.lower() in (".ogg", ".json"):
                continue
            if args.id_only and "id-ID" not in rel.parts:
                continue
            dst = AUDIO_DIR.joinpath(*rel.parts)
            dst.parent.mkdir(parents=True, exist_ok=True)
            dst.write_bytes(zf.read(info))
            extracted += 1

    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    missing_vo, missing_vis = [], []
    for cl in manifest["clips"]:
        if not (AUDIO_DIR / "VO" / cl["clip_key"]).is_file():
            missing_vo.append(cl["clip_key"])
        if not (AUDIO_DIR / "Visemes" / cl["viseme_sidecar"]).is_file():
            missing_vis.append(cl["viseme_sidecar"])

    print(f"[IMPORT] extracted={extracted} missing_vo={len(missing_vo)} missing_vis={len(missing_vis)}")
    if missing_vo:
        print("  MISSING VO (first 5):", missing_vo[:5])
    if missing_vis:
        print("  MISSING VISEME (first 5):", missing_vis[:5])
    if missing_vo or missing_vis:
        sys.exit(1)
    print("[PASS] All 102/102 native VO (.ogg) and 102/102 viseme (.viseme.json) verified!")


if __name__ == "__main__":
    main()
