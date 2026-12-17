# EIRANIA — PHASE 3 AI 3D PRODUCTION AGENT ARCHITECTURE
## Pemetaan Pipeline 3D ke 12 Role Agen AGY (Tanpa Duplikasi)

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-MCP-DOC04` |
| **Status** | `DONE — VERIFIED (UNCOMMITTED EXPERIMENT)` |
| **Assigned Agent** | AGY Director + Product Architect + Art Director |
| **Tanggal** | 2026-12-17 |
| **Input** | [eirania-agent-team.md](file:///c:/Users/REZA/Documents/Eirania/.agents/rules/eirania-agent-team.md), [RUST_BLENDER_MCP_INTEGRATION.md](file:///c:/Users/REZA/Documents/Eirania/RUST_BLENDER_MCP_INTEGRATION.md), [PHASE_3_M3_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_3_M3_EXECUTION_PLAN.md) |
| **Output** | Arsitektur operasional produksi aset 3D AI-assisted, pemetaan role, *quality gates*, & aturan batasan |
| **Logs** | Seluruh 5 peran pipeline dipetakan ulang dari 12 role agen EIRANIA yang sudah ada |
| **Checkpoints** | CP-1 Audit 12 role eksisting; CP-2 Pemetaan 1:1 tanpa duplikasi agen; CP-3 Uji alur nyata pada `PROP_W01_MAGICAL_TREE_TEST` |
| **Validation Results** | `PASS` (0 agen duplikat dibuat; gerbang `D1: HOLD` & `D4: PENDING` tetap terkunci) |

---

## 1. Prinsip Reuse (Prinsip #3 EIRANIA)
Sesuai instruksi **Reuse Before Recreate** dan spesifikasi [eirania-agent-team.md](file:///c:/Users/REZA/Documents/Eirania/.agents/rules/eirania-agent-team.md), EIRANIA **tidak membuat definisi agen baru yang tumpang tindih**. Kelima peran produksi 3D pada arsitektur target langsung memetakan dan memperluas **6 role eksisting** dari 12 tim agen AGY (ditambah **Colab Engineer** untuk batch GPU dan **Animator** untuk rigging/animasi saat Track B dibuka).

```mermaid
flowchart TD
    ORCH["AGY ORCHESTRATOR (Role #1: AGY Director)"]
    ORCH --> AD["ART DIRECTOR (Role #5: Art Director)"]
    ORCH --> DES["3D ASSET DESIGNER (Role #6: Character Designer + Role #5)"]
    ORCH --> BA["BLENDER ARTIST (Role #7: 3D Artist)"]
    ORCH --> AQA["ASSET QA (Role #12: QA Engineer)"]
    ORCH --> UI["UNITY INTEGRATION (Role #9: Unity Developer)"]

    BA --> MCP["Rust Blender MCP v0.5.7 (guarded)"]
    BA --> BPY["Python bpy Fallback + Colab Ultra (Role #11)"]
    MCP --> BL["Blender 4.5.10 LTS"]
    BPY --> BL

    AQA --> MV["Mesh, Polycount & Scale Validator (measure check + validate_eirania_rig)"]
    AQA --> VI["Visual Inspection (hero, 8 angles, wireframe, face orientation)"]

    UI --> U6["Unity 6000.3.30f1 (URP Mobile)"]
    U6 --> PP["EiraniaModelImportPostprocessor"]
    PP --> EV["EiraniaAssetValidator"]
    EV --> UTF["Unity Test Framework (EditMode + PlayMode)"]
```

---

## 2. Matriks Pemetaan Role (Tanpa Duplikasi)

| Peran Pipeline 3D Target | Role Eksisting di `eirania-agent-team.md` | Tanggung Jawab Inti | Input Utama | Output Wajib | Tool & Skill Aktif |
|---|---|---|---|---|---|
| **AGY Orchestrator** | **#1 AGY Director** | Menjaga urutan milestone `M1–M5`, gate persetujuan user (`D1`, `D4`, Git push), & pembagian tugas | Brief user, status QA, kontrak JSON | Keputusan gate, laporan terverifikasi | `update_steps`, `run_workflow`, `manage_subagents` |
| **Art Director** | **#5 Art Director** | Menjaga arah visual *stylized cartoon* ramah anak 2–7 thn, palet HEX, siluet, & kohesi 6 dunia | [ENVIRONMENT_BIBLE.md](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/ENVIRONMENT_BIBLE.md), [eirania_color_tokens.json](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/eirania_color_tokens.json) | *Sign-off* visual & catatan revisi artistik | `read_file` (inspeksi render), `image-generator`, `brand` |
| **3D Asset Designer** | **#6 Character Designer** *(karakter & supporting)* + **#5 Art Director** *(prop & environment)* | Menentukan spesifikasi bentuk, siluet, proporsi, tinggi meter, material, & budget polycount sebelum modeling | Concept sheet, `shared_rig_contract.json`, Bible | Spesifikasi aset terukur (bukan file 3D) | `image-generator`, `design`, `read_file` |
| **Blender Artist** | **#7 3D Artist** *(dibantu **#8 Animator** utk rig/anim & **#11 Colab Engineer** utk batch GPU)* | Membangun mesh, UV, modifier, material, render diagnostik, `.blend`, & ekspor `.fbx`/`.glb` | Spesifikasi aset yang lolos desain | `.blend` (`art-source/`), `.fbx` (`unity-project/`), render 8 sudut/wireframe/face orientation | **Rust Blender MCP `v0.5.7` (`guarded`)**, Blender `4.5.10 LTS`, skrip `tools/blender/*.py` |
| **Asset QA** | **#12 QA Engineer** | Memeriksa geometri, normal, n-gon, polycount, skala, pivot, UV, kualitas visual jujur, & keamanan | Output `.blend`/`.fbx` + 4 lembar render + log MCP | Laporan QA (`PASS`/`PARTIAL`/`BLOCKED`/`NOT TESTED`) | `measure check (game)`, `uv audit`, `validate_eirania_rig.py`, `read_file`, `verify-and-stop` |
| **Unity Integration** | **#9 Unity Developer** | Mengimpor FBX ke Unity `6000.3.30f1`, memastikan `AssetPostprocessor`, validasi otomatis, & regresi UTF | `.fbx` lolos Asset QA | `.fbx.meta` terkelola, log `EiraniaAssetValidator`, XML EditMode/PlayMode | Unity CLI `6000.3.30f1`, `EiraniaModelImportPostprocessor`, `EiraniaAssetValidator`, `using-unity` |

---

## 3. Alur Eksekusi & 5 Gerbang Kualitas (*Quality Gates*)

1. **Gate 1 — Design & Approval Gate (Role #1 + #5 + #6):**
   - Tidak ada modeling final tanpa spesifikasi bentuk, palet HEX, tinggi meter, dan budget segitiga.
   - **Karakter utama (`IB1`, `IB3`, `IG1`, `IG3`):** wajib menunggu **`D1: APPROVE`** dari user sebelum modeling/rigging/skinning/blendshape/animasi.
   - **Karakter pendukung (`SUP_W01`):** wajib menunggu **`D4`** (pilihan A/B/C) & riset nama orisinal.
2. **Gate 2 — Modeling & Export Gate (Role #7 via MCP `guarded`):**
   - Purging objek startup default (`Cube`, `Camera`, `Light`).
   - Material memakai konversi sRGB -> linear RGB sesuai token HEX.
   - Operasi terstruktur memakai `batch (atomic: true)`.
   - Ekspor `.fbx` memakai `preset: "unity"` dan `verify_reimport: true`.
3. **Gate 3 — Automated Geometry & Security Gate (Role #12):**
   - `measure check (profile="game")`: `0` error, target `0` warning (`0` n-gon, *watertight* bila memungkinkan).
   - `uv audit`: `0` temuan fatal, seluruh UV di dalam `[0..1]`.
   - `0` port TCP terbuka, `guarded` aktif, `0` kebocoran token/credential.
4. **Gate 4 — Visual Validation Gate (Role #5 + #12):**
   - Wajib memeriksa secara visual minimal 4 keluaran via `read_file`: **hero preview**, **8-angle turntable** (`labels: false`), **wireframe**, dan **face orientation** (100% biru = 0 normal terbalik).
   - Dilarang mengklaim kualitas profesional hanya karena ekspor berhasil; klasifikasikan jujur (*greybox*, *prototype / blockout-plus*, atau *production-ready*).
5. **Gate 5 — Unity Import & Regression Gate (Role #9 + #12):**
   - `EiraniaModelImportPostprocessor` otomatis mengonfigurasi:
     - `Art/Environments/**` -> `AnimationType.None`, `importAnimation = false`, `isReadable = false`, `importCameras/Lights = false`.
     - `Art/Characters/**` & `Art/Supporting/**` -> `AnimationType.Generic`, `Standard` 4 bone/vertex, *blendshapes* aktif.
   - `EiraniaAssetValidator` (`ValidatePropAsset` untuk prop; `ValidateModelAsset` untuk karakter rig 37 bone + 18 blendshape).
   - Uji regresi **Unity Test Framework** (EditMode + PlayMode) setelah setiap perubahan skrip pipeline M3.

---

## 4. Kontrak M3 Track B (Terkunci Menunggu `D1`)
Seluruh fondasi teknis Track B siap tanpa mengubah desain V2:
- **4 karakter anak Indonesia (`1.00 m`, `1:2.8`):** `CHAR_MC_BOY_01` (`IB1`), `CHAR_MC_BOY_02` (`IB3`), `CHAR_MC_GIRL_01` (`IG1`), `CHAR_MC_GIRL_02` (`IG3`).
- **1 Shared Rig (`D3: A`):** `37` *core deform bones*, maksimal `4` *optional secondary bones*, `18` *blendshapes*, `11` *animation states* (`AC_Eirania_SharedCharacter.controller`).
- **Skrip pemeliharaan:** [shared_rig_contract.json](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Resources/Contracts/shared_rig_contract.json), [validate_m3.py](file:///c:/Users/REZA/Documents/Eirania/tools/validate_m3.py) (mengunci `CHAR_3D_MODELS == 0` selama `D1: HOLD`).
