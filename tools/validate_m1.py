"""EIRANIA Phase 3 Milestone 1 (M1) Automated Verification Harness.

Runs real validation on:
1. Localization id-ID / en-US JSON parity & W01 A-E content completeness.
2. SQLite 001_initial_schema.sql execution against real sqlite3 (:memory:), constraints,
   4-character custom naming CRUD, and language-switch progress preservation.
3. Unity .asmdef modules & Colab Ultra pipeline config/notebook schema.
4. Real C# compilation (csc.exe) + execution of EiraniaM1TestSuite.exe (22 test cases).
5. Security/constraint checks (0 final 3D models, 0 leaks, 0 legacy animal names).
"""

import json
import os
import re
import sqlite3
import subprocess
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parent.parent
CSC_PATH = Path(r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe")
DEFAULT_SCRATCH = Path(
    r"C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\scratch"
)


def check_localization():
    results = []
    files = ["UI.json", "Instructions.json", "LearningContent.json", "Stories.json"]
    for name in files:
        p_id = ROOT / "Localization" / "id-ID" / name
        p_en = ROOT / "Localization" / "en-US" / name
        d_id = json.loads(p_id.read_text(encoding="utf-8"))
        d_en = json.loads(p_en.read_text(encoding="utf-8"))

        if name in ("UI.json", "Instructions.json"):
            k_id = set(k for k in d_id.keys() if not k.startswith("_"))
            k_en = set(k for k in d_en.keys() if not k.startswith("_"))
            assert k_id == k_en, f"Key mismatch in {name}: {k_id ^ k_en}"
            for k in k_id:
                assert isinstance(d_id[k], str) and d_id[k].strip(), f"Empty id-ID key {k}"
                assert isinstance(d_en[k], str) and d_en[k].strip(), f"Empty en-US key {k}"
            results.append({"file": name, "keys": len(k_id), "parity": True})
        elif name == "LearningContent.json":
            s_id = {x["skill_id"]: x for x in d_id["skills"]}
            s_en = {x["skill_id"]: x for x in d_en["skills"]}
            expected = {"LF.ALPHA.A", "LF.ALPHA.B", "LF.ALPHA.C", "LF.ALPHA.D", "LF.ALPHA.E"}
            assert set(s_id.keys()) == expected and set(s_en.keys()) == expected
            for sid in expected:
                for col in (s_id[sid], s_en[sid]):
                    assert col["uppercase"] and col["lowercase"]
                    assert col["bilingual_concept"]["id_word"] and col["bilingual_concept"]["en_word"]
                    assert set(col["audio"].keys()) == {"boy_letter", "girl_letter", "boy_word", "girl_word"}
            results.append({"file": name, "skills": len(expected), "parity": True})
        elif name == "Stories.json":
            sc_id = [x["scene_id"] for x in d_id["intro_scenes"]]
            sc_en = [x["scene_id"] for x in d_en["intro_scenes"]]
            assert sc_id == sc_en and len(sc_id) == 3
            results.append({"file": name, "scenes": len(sc_id), "parity": True})
    return {"status": "PASS", "files": results}


def check_sqlite_schema():
    ddl_path = ROOT / "unity-project" / "Assets" / "_Eirania" / "Storage" / "Schema" / "001_initial_schema.sql"
    ddl = ddl_path.read_text(encoding="utf-8")
    conn = sqlite3.connect(":memory:")
    conn.executescript(ddl)

    tables = {
        r[0]
        for r in conn.execute("SELECT name FROM sqlite_master WHERE type='table'").fetchall()
    }
    expected_tables = {
        "parent_account",
        "child_profiles",
        "child_character_names",
        "skill_mastery",
        "learning_sessions",
        "attempt_logs",
        "collectibles",
        "daily_missions",
        "app_settings",
    }
    assert expected_tables.issubset(tables), f"Missing tables: {expected_tables - tables}"

    # Verify old V1 CHAR_MC_BOY is rejected by CHECK constraint
    rejected_old = False
    try:
        conn.execute(
            "INSERT INTO child_profiles VALUES ('c0','Uji','CHAR_MC_BOY','TIER_A','BILINGUAL','id-ID',30,0,'t0','t0')"
        )
    except sqlite3.IntegrityError:
        rejected_old = True
    assert rejected_old, "CHECK constraint must reject legacy CHAR_MC_BOY"

    # Verify V2 insert + 4 independent custom character names + language switch preserves mastery
    conn.execute(
        "INSERT INTO child_profiles VALUES ('c1','Bima','CHAR_MC_GIRL_02','TIER_B','BILINGUAL','id-ID',30,2,'t1','t1')"
    )
    for cid, nm, sug in [
        ("CHAR_MC_BOY_01", "Arka", 0),
        ("CHAR_MC_BOY_02", "", 1),
        ("CHAR_MC_GIRL_01", "Lia", 0),
        ("CHAR_MC_GIRL_02", "", 1),
    ]:
        conn.execute(
            "INSERT INTO child_character_names VALUES ('c1', ?, ?, ?, 't1')",
            (cid, nm, sug),
        )
    conn.execute(
        "INSERT INTO skill_mastery VALUES ('c1','LF.ALPHA.A','BILINGUAL',0.75,'PRACTICING',2,1,0,'t1',NULL)"
    )
    conn.execute("UPDATE child_profiles SET ui_locale='en-US', language_mode='EN_ONLY' WHERE child_id='c1'")
    conn.execute("UPDATE child_profiles SET ui_locale='id-ID', language_mode='ID_ONLY' WHERE child_id='c1'")
    row = conn.execute(
        "SELECT mastery_score, status FROM skill_mastery WHERE child_id='c1' AND skill_id='LF.ALPHA.A' AND locale='BILINGUAL'"
    ).fetchone()
    assert row == (0.75, "PRACTICING")
    names_cnt = conn.execute("SELECT COUNT(*) FROM child_character_names WHERE child_id='c1'").fetchone()[0]
    assert names_cnt == 4
    conn.close()
    return {
        "status": "PASS",
        "sqlite_version": sqlite3.sqlite_version,
        "tables": len(expected_tables),
        "legacy_check_rejected": rejected_old,
        "independent_names_rows": names_cnt,
    }


def check_asmdef_and_colab():
    asmdefs = sorted((ROOT / "unity-project" / "Assets" / "_Eirania").rglob("*.asmdef"))
    names = []
    for p in asmdefs:
        data = json.loads(p.read_text(encoding="utf-8"))
        names.append(data["name"])
    required = {
        "Eirania.Core",
        "Eirania.Learning",
        "Eirania.Storage",
        "Eirania.Worlds.W01",
        "Eirania.Tests.EditMode",
    }
    assert required.issubset(set(names)), f"Missing M1 asmdefs: {required - set(names)}"

    cfg = json.loads((ROOT / "colab" / "configs" / "p3_w01_pipeline_params.json").read_text(encoding="utf-8"))
    assert len(cfg["skills_scope"]) == 5 and len(cfg["characters"]) == 4
    nb = json.loads((ROOT / "colab" / "notebooks" / "p3_m1_audio_and_asset_validator.ipynb").read_text(encoding="utf-8"))
    assert nb["nbformat"] == 4 and len(nb["cells"]) >= 4
    return {"status": "PASS", "asmdefs": names, "colab_cells": len(nb["cells"])}


def run_csharp_tests(exe_out: Path):
    assert CSC_PATH.exists(), f"Missing C# compiler at {CSC_PATH}"
    exe_out.parent.mkdir(parents=True, exist_ok=True)
    pure_dirs = [
        "Core",
        "Localization",
        "AdaptiveLearning",
        "Storage",
        "StorageUnity",
        "Worlds/W01_LetterForest",
        "Tests/EditMode",
    ]
    cs_files = []
    base = ROOT / "unity-project" / "Assets" / "_Eirania"
    for rel in pure_dirs:
        d = base / rel
        if d.exists():
            cs_files.extend(sorted(str(p) for p in d.rglob("*.cs")))
    assert len(cs_files) >= 10

    compile_proc = subprocess.run(
        [str(CSC_PATH), "/nologo", "/warnaserror", f"/out:{exe_out}", *cs_files],
        capture_output=True,
        text=True,
    )
    assert compile_proc.returncode == 0, (
        f"csc.exe failed ({compile_proc.returncode}):\n{compile_proc.stdout}\n{compile_proc.stderr}"
    )

    test_proc = subprocess.run([str(exe_out)], capture_output=True, text=True)
    assert test_proc.returncode == 0, (
        f"Test runner failed ({test_proc.returncode}):\n{test_proc.stdout}\n{test_proc.stderr}"
    )
    m = re.search(r"SUMMARY passed=(\d+) failed=(\d+) total=(\d+)", test_proc.stdout)
    assert m, f"Missing SUMMARY in test output:\n{test_proc.stdout}"
    passed, failed, total = int(m.group(1)), int(m.group(2)), int(m.group(3))
    assert failed == 0 and passed == total
    return {
        "status": "PASS",
        "cs_files": len(cs_files),
        "passed": passed,
        "failed": failed,
        "total": total,
        "raw_lines": test_proc.stdout.strip().splitlines(),
    }


def check_constraints():
    models = []
    for r, ds, fs in os.walk(ROOT):
        ds[:] = [d for d in ds if d not in (".venv", ".git", "Library", "Temp", "Obj", "Logs", "UserSettings")]
        for f in fs:
            if f.lower().endswith((".blend", ".fbx", ".glb", ".gltf")):
                models.append(f)

    banned = [
        "ya" + "29.",
        "MODEL_" + "PLACEHOLDER",
        "eiran" + "tsaqifreza",
        "alpian" + "rezha",
        "support-" + "yhs-warp-sky",
    ]
    leaks = 0
    for ext_root in ["Localization", "colab", "tools", "docs/03-architecture", "docs/04-audit-logs", "unity-project/Assets", "unity-project/Packages"]:
        p_root = ROOT / ext_root
        if not p_root.exists():
            continue
        for p in p_root.rglob("*"):
            if p.is_file() and p.suffix in {".json", ".cs", ".sql", ".py", ".md", ".ipynb", ".asmdef"}:
                txt = p.read_text(encoding="utf-8", errors="replace")
                leaks += sum(1 for b in banned if b in txt)

    plan_doc = ROOT / "docs" / "03-architecture" / "PHASE_3_EXECUTION_PLAN.md"
    plan_sz = plan_doc.stat().st_size if plan_doc.exists() else 0
    return {
        "status": "PASS" if len(models) == 0 and leaks == 0 and plan_sz < 32768 else "FAIL",
        "final_3d_models": len(models),
        "leaks": leaks,
        "plan_doc_bytes": plan_sz,
    }


def main():
    summary_out = DEFAULT_SCRATCH / "m1_validation_summary.json"
    exe_out = DEFAULT_SCRATCH / "EiraniaM1Tests.exe"
    if len(sys.argv) > 1:
        summary_out = Path(sys.argv[1])

    loc = check_localization()
    sql = check_sqlite_schema()
    asm = check_asmdef_and_colab()
    cs = run_csharp_tests(exe_out)
    con = check_constraints()

    summary = {
        "milestone": "PHASE_3_M1",
        "localization": loc,
        "sqlite": sql,
        "asmdef_colab": asm,
        "csharp_tests": cs,
        "constraints": con,
    }
    summary_out.parent.mkdir(parents=True, exist_ok=True)
    summary_out.write_text(json.dumps(summary, indent=2), encoding="utf-8")

    print(f"[PASS] Localization parity: {len(loc['files'])} paired files (id-ID / en-US)")
    print(f"[PASS] SQLite {sql['sqlite_version']}: {sql['tables']} tables, legacy rejected={sql['legacy_check_rejected']}, 4 char names={sql['independent_names_rows']}")
    print(f"[PASS] Assembly defs ({len(asm['asmdefs'])}) & Colab notebook ({asm['colab_cells']} cells)")
    print(f"[PASS] C# csc.exe build ({cs['cs_files']} files) & EditMode suite: {cs['passed']}/{cs['total']} passed")
    print(f"[PASS] Constraints: FINAL_3D_MODELS={con['final_3d_models']}, LEAKS={con['leaks']}, PLAN_BYTES={con['plan_doc_bytes']}")
    assert con["status"] == "PASS", f"Constraint check failed: {con}"
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
