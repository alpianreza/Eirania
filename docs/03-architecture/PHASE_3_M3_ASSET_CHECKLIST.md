# EIRANIA — PHASE 3 M3 ASSET CHECKLIST & PRODUCTION REQUIREMENTS

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-CHK` |
| **Status** | `ACTIVE — TRACK A COMPLETE / TRACK B LOCKED` |
| **Assigned Agent** | 3D Artist + Animator + Technical Artist |
| **Tanggal** | 2026-12-17 |
| **Input** | [PHASE_3_M3_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_3_M3_EXECUTION_PLAN.md), `shared_rig_contract.json` |
| **Output** | Daftar cek produksi aset M3 (Karakter Utama, `SUP_W01`, Shared Rig, & Prop `W01`) |
| **Logs** | Diverifikasi otomatis oleh `tools/validate_m3.py` & `EiraniaAssetValidator` |
| **Checkpoints** | Track A (kontrak/pipeline/konsep) selesai; Track B menunggu `D1: APPROVE` & `D4` final |
| **Validation Results** | `FINAL_3D_MODELS = 0` (Track B terkunci sesuai aturan) |

---

## 1. Track A — Pipeline & Kontrak (Pre-Approval)

| # | Aset / Artefak | Lokasi | Status |
|---|---|---|---|
| 1 | Shared Rig JSON Contract (`37` core bones, `18` blendshapes) | `unity-project/Assets/_Eirania/Resources/Contracts/shared_rig_contract.json` | `DONE` |
| 2 | Animation States Contract (`11` states, `11` params) | `unity-project/Assets/_Eirania/Resources/Contracts/animation_states_contract.json` | `DONE` |
| 3 | Viseme Metadata Contract (`6` channels + sample) | `unity-project/Assets/_Eirania/Resources/Contracts/viseme_metadata_contract.json` | `DONE` |
| 4 | VO Manifest `W01` A–E (`102` clips, 0 hardcoded names) | `unity-project/Assets/_Eirania/Resources/Contracts/w01_vo_manifest.json` | `DONE` |
| 5 | Shared Animator Controller placeholder | `unity-project/Assets/_Eirania/Art/Shared/AC_Eirania_SharedCharacter.controller` | `DONE` |
| 6 | Avatar & VO Interfaces (`ICharacterAvatarView`, `IVisemeConsumer`, `IVoiceOverService`) | `unity-project/Assets/_Eirania/Core/` | `DONE` |
| 7 | Drivers (`CharacterAnimatorDriver`, `LipSyncDriver`, `AudioVoStub`) | `unity-project/Assets/_Eirania/App/` | `DONE` |
| 8 | Unity `AssetPostprocessor` & `EiraniaAssetValidator` | `unity-project/Assets/_Eirania/Editor/` | `DONE` |
| 9 | Blender `bpy` Validator, FBX Exporter, & Dummy Rig Smoke-Test | `tools/blender/` | `DONE` |
| 10 | Colab Ultra Turntable & Polycount Audit Notebook + Config | `colab/notebooks/`, `colab/configs/` | `DONE` |
| 11 | `SUP_W01` 3 Concept Sheets + Comparison Board | `art-source/supporting/sup_w01/` | `DONE` |

## 2. Track B — Aset 3D Final (TERKUNCI Menunggu `D1: APPROVE`)

| # | Asset ID | Target Poly (`LOD0`) | Target Rig / Blendshape | Tekstur | Status |
|---|---|---|---|---|---|
| 1 | `EIR_CHAR_SharedRig` | Master armature | `37` core + `4` opt secondary | — | `LOCKED (D1)` |
| 2 | `SK_CHAR_MC_BOY_01` (`IB1`) | `6.000–10.000 tris` + `LOD1/2` | `37` bone, `18` shapes, goggles socket | `1024` ASTC 6x6 | `LOCKED (D1)` |
| 3 | `SK_CHAR_MC_BOY_02` (`IB3`) | `6.000–10.000 tris` + `LOD1/2` | `37` bone, `18` shapes, peci socket | `1024` ASTC 6x6 | `LOCKED (D1)` |
| 4 | `SK_CHAR_MC_GIRL_01` (`IG1`) | `6.000–10.000 tris` + `LOD1/2` | `39` bone (`+2` single ponytail), `18` shapes | `1024` ASTC 6x6 | `LOCKED (D1)` |
| 5 | `SK_CHAR_MC_GIRL_02` (`IG3`) | `6.000–10.000 tris` + `LOD1/2` | `39` bone (`+2` bergo drape), `18` shapes | `1024` ASTC 6x6 | `LOCKED (D1)` |
| 6 | `ANIM_Shared_<11 States>` | — | 11 klip 30 fps Generic shared | — | `LOCKED (D1)` |
| 7 | `SK_SUP_W01` (pilihan A/B/C) | `<= 3.500 tris` + `LOD1` | `12–22` bone, 6 animasi | `512` ASTC 6x6 | `LOCKED (D4)` |
| 8 | `W01` Modular Clearing Kit | `150–4.000 tris`/obj | Statis + vertex wind shader | `512` ASTC 8x8 | `LOCKED (D1)` |
