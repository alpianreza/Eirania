# EIRANIA — PHASE 3 MILESTONE 3 TRACK A QA REPORT
## Shared Rig & Character Asset Pipeline (Pre-Approval)

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-QA-A` |
| **Status** | `DONE_PENDING_USER_APPROVAL` |
| **Assigned Agent** | AGY Director + Technical Artist + Unity Developer + Character Designer + QA Engineer |
| **Tanggal** | 2026-12-17 |
| **Input** | Keputusan user `D1: HOLD`, `D2: APPROVE`, `D3: A`, `D4: D`, `D5: APPROVE`; [PHASE_3_M3_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_3_M3_EXECUTION_PLAN.md); baseline M2 `2f065b0` |
| **Output** | Blender `4.5.10 LTS`, 4 JSON kontrak, `AC_Eirania_SharedCharacter.controller`, driver & interface C#, `AssetPostprocessor`, `EiraniaAssetValidator`, 3 script `bpy`, Colab audit notebook, 3 konsep `SUP_W01` + papan perbandingan, & laporan ini |
| **Logs** | Scratch (di luar repo): `utf_reports_m3/m3_pipeline_build.log`, `editmode.xml`, `playmode.xml`, `dummy_blender_report.json`, `SK_DUMMY_RIG_TEST.fbx` |
| **Checkpoints** | CP-1 Blender `4.5.10 LTS` + `bpy` OK; CP-2 11 deliverable Track A terintegrasi ke Unity; CP-3 Dummy FBX round-trip Blender -> Unity OK (`1.000 m`, `37` bone, `18` shapes); CP-4 UTF EditMode `11/11` & PlayMode `8/8` OK; CP-5 Paket visual review siap |
| **Validation Results** | Unity compile `0 error / 0 warning`; UTF EditMode `11/11 PASS`; UTF PlayMode `8/8 PASS`; `validate_m1/m2/m3.py` exit `0`; `FINAL_3D_MODELS=0`; `LEAKS=0`; `PHASE2_CHANGED=0`; belum ada commit/push M3 |

---

## 1. Instalasi Blender LTS (`D2: APPROVE`)

| Parameter | Hasil Aktual | Status |
|---|---|---|
| **Versi Blender** | **`Blender 4.5.10 LTS`** (`blender-v4.5-release`, Windows `Release`) | `PASS` |
| **Build Info** | `2026-05-19 01:33:42`, commit hash `6dc0b208d1b5` | `PASS` |
| **Sumber Instalasi** | `winget` (`BlenderFoundation.Blender.LTS.4.5`, hash terverifikasi) | `PASS` |
| **Path Binary** | `C:\Program Files\Blender Foundation\Blender 4.5\blender.exe` | `PASS` |
| **Python API `bpy`** | `4.5.10 LTS` · Python `3.11.11` · `FBX_ADDON = True` | `PASS` |
| **Sisa Disk `C:`** | `318.88 GB` bebas | `PASS` |

---

## 2. Uji Round-Trip Blender -> FBX -> Unity `6000.3.30f1` (Objek Dummy)

Pengujian memakai **silinder geometris murni** (`SK_DUMMY_RIG_TEST.fbx`, **bukan** model karakter final) yang dibuat oleh [create_dummy_rig_fbx.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/create_dummy_rig_fbx.py) dari `shared_rig_contract.json`:

1. **Blender Pre-Export Validator (`validate_eirania_rig.py`):**
   - `passed = true`, `deform_bones = 37`, `triangles_lod0 = 196`, `materials = ["M_DUMMY_PIPE_TEST"]`, `blendshapes = 18`, `height_m = 1.0`, `min_z_m = 0.0`, `non_manifold_edges = 0`, `uv_oob_loops = 0`, `errors = []`, `warnings = []`.
   - Ekspor FBX 7.4 Binary (`mode=both`, `315.500 B`) selesai dalam **`0.1363 dtk`**.
2. **Unity `6000.3.30f1` Import & Validation (`BuildAndValidateDummyPipeline`):**
   - `EiraniaModelImportPostprocessor` otomatis menerapkan preset (`Generic`, `4` skin weights, `Read/Write OFF`, `MeshCompression Medium`, `cameras/lights OFF`).
   - `EiraniaAssetValidator` melaporkan: **`PASS tris=196 bones=37 shapes=18 mats=1 height=1.000m`**.
3. **Kebersihan Repo (`D1: HOLD`):** File sementara `Assets/_Eirania/Art/_PipelineTest/SK_DUMMY_RIG_TEST.fbx` langsung dihapus setelah lulus uji (salinan bukti tetap di scratch di luar repo) sehingga `FINAL_3D_MODELS = 0` di dalam repositori.

---

## 3. Matriks Hasil Pengujian M3 Track A (Status Jujur)

| # | Deliverable / Area Uji | Status | Bukti Nyata |
|---|---|---|---|
| 1 | Blender `4.5.10 LTS` + `bpy` + `FBX_ADDON` | **`PASS`** | `--background --python-expr` mencetak `BPY_OK 4.5.10 LTS PY 3.11.11 FBX_ADDON True`. |
| 2 | Shared Rig JSON Contract (`shared_rig_contract.json`) | **`PASS`** | `37` core bones, `4` optional secondary (`IG1`/`IG3`), `18` blendshapes, `1.00 m`, `4` karakter V2; lulus `M3_ContractsExistAndLoadCleanly` & `validate_m3.py`. |
| 3 | Animation States Contract + `AC_Eirania_SharedCharacter.controller` | **`PASS`** | Dibangun otomatis di `Assets/_Eirania/Art/Shared/` dengan tepat **`11` state** & **`11` parameter** + transisi; lulus `M3_SharedAnimatorController_Has11StatesAnd11Parameters`. |
| 4 | Character Avatar Interface & `CharacterAnimatorDriver` | **`PASS`** | Terintegrasi ke `GreyboxAvatarFactory`, `MainMenuController`, `CharacterSelectionController`, & `LetterForestSceneController`. Lulus EditMode & PlayMode (`Talking -> Sad -> Interaction -> Happy`). |
| 5 | `LipSyncDriver` stub + `IVoiceOverService` | **`PASS`** | Mendukung 6 channel viseme + parsing JSON timeline + fallback amplitudo; terhubung ke event `AudioVoStub.OnVoiceStarted/Ended`. |
| 6 | Unity `AssetPostprocessor` & `EiraniaAssetValidator` | **`PASS`** | Terpicu otomatis saat import `SK_DUMMY_RIG_TEST.fbx` & lulus validasi penuh (`tris=196, bones=37, shapes=18, mats=1, height=1.000m`). |
| 7 | Blender Python Scripts (`validate`, `export`, `create_dummy`) | **`PASS`** | 3/3 script lulus `py_compile` & dieksekusi nyata di Blender `4.5.10 LTS`. |
| 8 | Colab Turntable & Polycount Audit | **`PARTIAL`** | Notebook `p3_m3_turntable_and_polycount_audit.ipynb` (`nbformat 4`, `5` sel) & config `p3_m3_asset_audit_params.json` (`8` sudut, `4` pose ekstrem) valid secara skema; script Blender intinya lulus uji lokal. Eksekusi langsung pada runtime GPU Colab Ultra **belum dijalankan** (`NOT TESTED` di cloud sampai ada `.blend` Track B / sesi Colab UI). |
| 9 | `SUP_W01` 3 Concept Sheets + Comparison Board | **`PASS`** | 3/3 lembar (`sup_w01_{a_owlet,b_firefly,c_squirrel}.jpg`) + papan perbandingan `sup_w01_3concepts_comparison.jpg` diverifikasi visual via `read_file` (0 teks, 0 outline 2D, 0 crop bocor setelah trim 4 px pada Opsi C). |
| 10 | Manifest VO `W01` A–E & Viseme Metadata Contract | **`PASS`** | `w01_vo_manifest.json` dihasilkan deterministik dari `Localization/`: **`102` klip** (`id-ID: 48`, `en-US: 54`, `VOICE_HERO_BOY: 51`, `VOICE_HERO_GIRL: 51`), **0 nama karakter hardcoded**, seluruhnya `.ogg`. |
| 11 | Kompilasi Unity & Unity Test Framework | **`PASS`** | `EIRANIA_CS_DIAG=0` (`0` error, `0` warning); **EditMode `11/11 PASS`** (`0.70s`); **PlayMode `8/8 PASS`** (`14.24s`). |
| 12 | Regresi M1 & M2 + Batasan Repo | **`PASS`** | `validate_m1.py` (`22/22`), `validate_m2.py` (`M1 22/22`, `M2 10/10`, `SQLite 3.45.1`), `validate_m3.py` exit `0`; `FINAL_3D_MODELS=0`; `LEAKS=0`; `PHASE2_CHANGED=0`. |
| 13 | Modeling/Rigging/Animasi 3D Final (Track B) | **`NOT TESTED`** | Sengaja belum dikerjakan karena **`D1: HOLD`** dan **`D4`** menunggu pilihan konsep final. |

---

## 4. Bug / Perbaikan Kecil Selama Track A
- **`M3-BUG-01` (Papan perbandingan `SUP_W01`):** Pemanggilan awal `New-Object Rectangle` dengan ekspresi `x + 18` di PowerShell memicu error parsing argumen; diperbaiki dengan `[System.Drawing.Rectangle]::new(...)` & fungsi `DrawFit` penjaga rasio aspek, lalu rasio potong `halfW` disesuaikan `0.48 -> 0.455` untuk memotong 4 px ujung cakar turnaround pada kartu Opsi C. Diverifikasi visual bersih.
