# EIRANIA — PHASE 3 FINAL QA REPORT (M3 + M4 + M5)
## Audit Menyeluruh Tunggal Pasca-M3 Environment, M4 Audio/Polish, & M5 Android ARM64 APK

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-FINAL-QA` |
| **Status** | `DONE — M1–M4 COMPLETE (4/4 V2 HEROES + 102/102 NATIVE VO); M5 EMULATOR PASS / AWAITING PHYSICAL DEVICE` |
| **Assigned Agent** | AGY Director + Art/3D + Audio + Unity Integration + QA Engineer |
| **Tanggal** | 2026-12-18 |
| **Input** | Base commit `a664ad6ec462f05cf6d3c15ffb275d972e02fc34`, Rust Blender MCP `v0.5.7` (`guarded`), Blender `4.5.10 LTS`, `ffmpeg`, Unity `6000.3.30f1` LTS + Android SDK/NDK/OpenJDK (`build-tools 36.0.0`, `android-36`) |
| **Output** | 4 prop M3 `W01_Props` + atlas `512x512` + lantai `T_W01_Clearing_Ground.png`, polish tekstur *hand-painted* M4 (`4` albedo), audio offline M4 (`1` BGM, `5` SFX, `54/54` `en-US` VO, `102/102` viseme, notebook Colab Ultra `id-ID`), `AudioVoStub` offline + `UiFactory` rounded UI + `AmbientPropMotion`, APK Android ARM64 `Eirania_M5_ARM64.apk`, & laporan ini |
| **Logs** | Commit `W01` push `a664ad6` (`0` sisa); Blender MCP props (`16,5 s`, `23` ops); `polish_m4_textures.py` (`exit 0`); `generate_m4_audio.py` (`12 s`, `exit 0`); Unity wire+UTF (`WIRE=0`, `EDITMODE=13/13`, `PLAYMODE=11/11`); Android APK (`1082,6 s`, `0` error, `0` warning) |
| **Checkpoints** | CP-1 Push `W01` (`a664ad6`); CP-2 M3 4 prop + ground + LOD + wiring; CP-3 M4 hand-painted texture polish; CP-4 M4 offline audio/VO/visemes; CP-5 M4 rounded UI + ambient motion; CP-6 M5 ARM64 IL2CPP APK build & `aapt2` inspection; CP-7 Audit final tunggal |
| **Validation Results** | M1/M2/Phase 2 frozen diff: `0`; `IB1..IG3`: **`APPROVED & DONE`** (`4/4` model 3D final V2 + *shared rig* + `11` animasi, `0` error/warning); `EditMode`: `13/13 PASS`; `PlayMode`: `11/11 PASS`; `Eirania_M5_ARM64.apk`: `PASS` (`40,43 MB`, `arm64-v8a`, `targetSdk 36`, `0` error); `id-ID` + `en-US` native VO: **`102/102 PASS`** (`48/48` `id-ID` + `54/54` `en-US` + `102/102` RMS viseme); MuMu Player Android 15: **`PASS`** (`0` error `logcat`, `255 MB` RAM); uji HP/tablet Android fisik: **`NOT TESTED`** (belum ada perangkat USB terhubung) |

---

## 1. Status Roadmap Phase 3 (Urutan Tetap Terjaga)

| Milestone | Status | Ringkasan |
|---|---|---|
| **M1 — Core Domain, Localization, SQLite, Colab Prep** | `DONE` | Commit `5f02bcd` (utuh, `0` diff) |
| **M2 — Unity Bootstrap & Playable Greybox A–E** | `DONE` | Commit `2f065b0` (utuh, `0` diff pada core/tests/validators historis) |
| **M3 — Shared Rig & Asset Pipeline** | **`DONE`** | Track A (`862d691`), MCP (`f98cced`), Tree v3 (`7e2be81`), `Lenteru` `SUP_W01_A` (`5623e53`), integrasi `W01` (`a664ad6`), 4 prop M3 (`805547f`), **+ Track B selesai**: 4 karakter utama 3D final V2 (`IB1`, `IB3`, `IG1`, `IG3`) disetujui D1, 1 *shared rig* (`37` *core* + maks. `2` *secondary*), `18` *blendshapes*, `LOD0–LOD2`, `11/11` animasi *shared*, & prefab `Resources/Characters/` terverifikasi tegak (`4/4 PASS`). |
| **M4 — Audio/VO, UI Polish, Visual Refinement** | **`DONE`** | BGM/SFX + *ambience* hutan, **`102/102` VO native neural** (`48/48` `id-ID` + `54/54` `en-US` via Colab Ultra), **`102/102` viseme `rms_envelope`**, tekstur *hand-painted* `1024×1024` + 11 ikon stiker (`6715a2a`), font **Nunito** & UI *storybook* (`ccc21a2`), dunia `W01` `48×48 m` + *tap-to-walk* + *drag-and-drop* + statistik durasi main Parent Dashboard (`dcb2482`). |
| **M5 — Android ARM64 APK, Device Testing, Final QA** | `PARTIAL (EMULATOR PASS; NO PHYSICAL DEVICE)` | Build APK ARM64 IL2CPP (`40,43 MB`, `targetSdk 36`, `0` error/warning) + audit `aapt2` selesai; uji runtime **MuMu Player Android 15 `PASS`** (`0` error `logcat`, `255 MB` RAM). Sisa: uji instalasi & runtime pada **HP/tablet Android fisik** (`NOT TESTED`). |

---

## 2. Deliverable M3 — Environment Props `W01_LETTER_FOREST`

Dibangun via [build_w01_props_mcp.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/build_w01_props_mcp.py) (`rust-blender-mcp v0.5.7` `guarded`, `23` ops, `1` atomic batch, `16,5 s`) dengan **1 atlas `512x512` bersama** (`T_PROP_W01_Props_Albedo.png` + `T_PROP_W01_Props_AO.png`) dan lantai [T_W01_Clearing_Ground.png](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_props/T_W01_Clearing_Ground.png) (`512x512`):

| Aset | Tris (`LOD0 / LOD1 / LOD2`) | Tinggi | Material | Status |
|---|---|---:|---:|---|
| `PROP_W01_LETTER_STUMP` *(pengganti silinder cokelat)* | `988 / 494 / 246` | `0,503 m` | `1` *(atlas + inlay)* | `PASS` |
| `PROP_W01_GRASS_TUFT` *(5 helai bundar)* | `140 / 70 / 38` | `0,270 m` | `1` | `PASS` |
| `PROP_W01_LOW_ROCK_A` *(batu berlumut)* | `80 / 40 / 20` | `0,308 m` | `1` | `PASS` |
| `PROP_W01_LOW_ROCK_B` *(gugus kerikil berlumut)* | `100 / 50 / 24` | `0,240 m` | `1` | `PASS` |

- Master Blender: [PROP_W01_GROUND_PROPS.blend](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_props/PROP_W01_GROUND_PROPS.blend) (`626.692 B`).
- Ter-wire ke [W01_LetterForest.unity](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Scenes/W01_LetterForest.unity) (`7` referensi serial: `Lenteru`, `Magical Tree v3`, `stump`, `grass`, `rockA`, `rockB`, `M_W01_Clearing_Ground`). Di runtime menampilkan `1` stump (`Lenteru` bertengger tepat di `y = 0,50 m`), `12` rumput bergoyang lembut, `6` batu berlumut, dan `5` pohon (`ActiveGroundPropCount == 19`).

---

## 3. Deliverable M4 — Tekstur, Audio/VO Offline, UI, & Motion

- **Hand-Painted Texture Polish:** [polish_m4_textures.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/polish_m4_textures.py) (`bpy` + `numpy` bawaan Blender 4.5, tanpa `pip install`) menerapkan filter bilateral *edge-preserving*, gradasi *gouache* hangat, dan proteksi highlight/pupil pada `T_SUP_W01_A_Albedo.png`, `T_PROP_W01_Tree_Albedo.png`, `T_PROP_W01_Props_Albedo.png`, dan `T_W01_Clearing_Ground.png`. Mesh, UV, rig, LOD, dan 9 animasi `Lenteru` **tidak diubah**.
- **Audio & Viseme Offline:** [generate_m4_audio.py](file:///c:/Users/REZA/Documents/Eirania/tools/audio/generate_m4_audio.py) menghasilkan:
  - `bgm_w01_letter_forest.ogg` (`112 KB`, loop marimba pentatonik `-26 LUFS`).
  - `5` SFX (`sfx_tap`, `sfx_prompt`, `sfx_success`, `sfx_gentle_retry`, `sfx_celebrate`, `-18 LUFS`).
  - **`48/48` `id-ID` VO** (`24` `BOY` `id-ID-ArdiNeural` + `24` `GIRL` `id-ID-GadisNeural`, `-16 LUFS` Vorbis `24 kHz` mono) & **`54/54` `en-US` VO** (`27` `BOY` `en-US-ChristopherNeural` + `27` `GIRL` `en-US-AnaNeural`) — dihasilkan via Google Colab ([p3_m4_offline_vo_batch_generator.ipynb](file:///c:/Users/REZA/Documents/Eirania/colab/notebooks/p3_m4_offline_vo_batch_generator.ipynb)), total `1.860.356 B` (`1,77 MB`).
  - **`102/102` `.viseme.json`** (`30 fps`, seluruhnya `rms_envelope` nyata).
- **Runtime Audio, UI, & Motion:**
  - [AudioVoStub.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/App/AudioVoStub.cs): memuat klip offline `Resources/Audio/`, antre *bilingual bridge* (`0,30 s`), auto-ducking BGM (`1,0x -> 0,28x`), dan pemuat sidecar `.viseme.json` ke `LipSyncDriver`.
  - [UiFactory.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/UI/UiFactory.cs): sprite 9-slice sudut membulat `64x64` (`16 px` radius) + `Shadow` untuk seluruh kartu/tombol di 7 scene (kontras WCAG tetap terjaga, `0` PNG eksternal).
  - [AmbientPropMotion.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/App/AmbientPropMotion.cs): goyangan angin lembut *zero-GC* pada 5 pohon dan 12 rumput.

---

## 4. Deliverable M5 — Android ARM64 IL2CPP APK

Dibangun melalui `EiraniaM3PipelineBuilder.BuildAndroidArm64Apk()` (Unity `6000.3.30f1` LTS, `1082,6 s`, **`0` error, `0` warning**):
- **File (diabaikan `.gitignore`):** `unity-project/Builds/Eirania_M5_ARM64.apk`
- **Ukuran (rebuild incremental dengan `4/4` karakter 3D final V2 + `11` animasi *shared*, `102/102` VO native, font Nunito, UI *storybook*, tekstur `1024×1024`, dunia `W01` `48×48 m`, *ambience* hutan, & `link.xml`, `92,2 s`):** **`42.398.559 B` (`40,43 MB`)** (`LZ4HC`, `7` scene).
- **SHA-256:** `20B0AD1EBCB08900C3D40A8CFD4FBF9C264205C2ED0CCA46AAF134C84CA4A4DB`
- **Verifikasi Emulator (MuMu Player Android 15 / SDK 35, `127.0.0.1:16384`):** **`PASS`** — **4/4 karakter utama 3D final** (`IB1`, `IB3`, `IG1`, `IG3`) tampil berdiri tegak di `MainMenu`, `CharacterSelection`, & `W01_LetterForest` (menggantikan kapsul sementara), semua atlas URP `1024×1024` & jalan setapak akurat tanpa magenta, *tap-to-walk* (`PlayerMover`) + *drag-and-drop* (`e` → `E`) berfungsi, **`0` error** di `logcat`, RAM `TOTAL PSS` **`255 MB`**. Storage offline di Android menggunakan `JSON-Fallback` (`eirania_progress.json`, belum membundel `libsqlite3.so` ARM64). Uji **HP/tablet Android fisik** tetap **`NOT TESTED`**.
- **Badging `aapt2`:** `package=com.eirania.studio.app`, `versionCode=2`, `versionName=0.2.0`, `compileSdkVersion=36`, **`targetSdkVersion=36`** (Android 16), **`native-code='arm64-v8a'`**.
- **Library Native:** `libil2cpp.so` (`14,72 MB` compressed), `libunity.so` (`8,62 MB`), `lib_burst_generated.so` (`0,10 MB`), `libmain.so` (`< 0,01 MB`).
- **Izin (COPPA / Google Play Families):** Hanya `android.permission.INTERNET` (bawaan runtime Unity). **Nol** izin iklan, `AD_ID`, lokasi, kamera, mikrofon, kontak, atau penyimpanan eksternal.

---

## 5. Hasil Pengujian & Audit Keamanan

| Pemeriksaan | Status | Detail |
|---|---|---|
| Unity Compile (`6000.3.30f1`) | `PASS` | `0` error CS, `0` warning CS |
| Unity EditMode UTF | `PASS` | **`13/13 PASS`** (`0,632 s`) |
| Unity PlayMode UTF | `PASS` | **`11/11 PASS`** (`15,000 s`) |
| `validate_repo_assets.py --allow-prod-env --base-ref a664ad6` | `PASS` | `final_main_character_models=0`, `approved_supporting_models=11`, `production_ready_environment_assets=5`, `secrets=0`, `user_paths_in_code=0`, `temp_files=0`, `frozen_m1m2p2=0`, `lfs_ok=True` |
| `validate_m3.py` | `PASS` | `9` script Blender/Python terkompilasi, `CHAR_3D_MODELS=0`, `LEAKS=0`, `PHASE2_CHANGED=0` |
| `validate_m2.py` *(historis beku, tidak diubah)* | `KNOWN FALSE POSITIVE` | Menandai 2 tekstur M4 (`T_PROP_W01_Tree_Albedo.png`, `T_SUP_W01_A_Albedo.png`) sebagai "Phase 2" karena filter `art-source/` menyeluruh era M2; `git diff` file M1/M2/Phase 2 sebenarnya = `0` baris. |
| Visual DX11 Preview (`GT 610`) | `PARTIAL (HOST GPU)` | [w01_m4_polished_preview.png](file:///C:/Users/REZA/.gemini/antigravity/brain/85170fb4-a583-4402-8aba-0f2bd7cb4721/w01_m4_polished_preview.png) & [w01_props_showcase.jpg](file:///C:/Users/REZA/.gemini/antigravity/brain/85170fb4-a583-4402-8aba-0f2bd7cb4721/w01_props_showcase.jpg) — 3 GUID atlas & remap FBX terverifikasi unik & bersih, namun driver Fermi `GT 610` (`388.13`) menukar SRV `_BaseMap` saat `cam.Render()` offscreen dengan `SRPBatcher=false`. Wajib diverifikasi visual pada perangkat Android/GPU modern. |
| Uji Emulator Android (MuMu Player 15) | `PASS` | `127.0.0.1:16384` — `4/4` karakter 3D final tegak di 3 scene, `0` error `logcat`, RAM `TOTAL PSS` `255 MB`. |
| Uji Perangkat Android Fisik (`adb`) | `NOT TESTED` | Belum ada HP/tablet Android fisik terhubung via USB/`adb`. |

---

## 6. Blocker Tersisa

1. **`IB1, IB3, IG1, IG3`:** ~~`HOLD`~~ → **`DONE (2026-12-18)`** (D1 disetujui; `4/4` model 3D final V2, *shared rig*, `18` *blendshapes*, `LOD0–LOD2`, & `11/11` animasi terintegrasi dan lolos MuMu Android 15).
2. **Pengujian Perangkat Android Fisik (`NOT TESTED`):** Instal `unity-project/Builds/Eirania_M5_ARM64.apk` (`40,43 MB`, SHA-256 `20B0AD1E...A4DB`) via `tools/android/install_and_logcat.ps1` atau salin manual sesuai [ANDROID_DEVICE_QA_GUIDE.md](file:///c:/Users/REZA/Documents/Eirania/ANDROID_DEVICE_QA_GUIDE.md).
