# EIRANIA — PHASE 3 MILESTONE 2 (M2) QA & DELIVERY REPORT
## Playable Greybox: `W01_LETTER_FOREST` (Huruf A–E)

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M2-QA` |
| **Status** | `DONE_PENDING_USER_APPROVAL` |
| **Assigned Agent** | AGY Director + Unity Developer + Learning Designer + QA Engineer |
| **Tanggal** | 2026-12-17 |
| **Input** | [PHASE_3_M2_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_3_M2_EXECUTION_PLAN.md), baseline M1 commit `5f02bcd`, instalasi Unity `6000.3.30f1` LTS + Android SDK/NDK/OpenJDK |
| **Output** | Unity 6 LTS URP Mobile project di `unity-project/`, 7 scene `.unity`, modul M2 (`Localization`, `StorageUnity`, `UI`, `App`, `Editor`, `Tests`), [validate_m2.py](file:///c:/Users/REZA/Documents/Eirania/tools/validate_m2.py), & laporan QA ini |
| **Logs** | Scratch (di luar repo): `unity_build_scenes.log`, `utf_reports/editmode.xml`, `utf_reports/playmode.xml`, `m2_validation_summary.json` |
| **Checkpoints** | CP-1 M1 push (`5f02bcd`) DONE; CP-2 Plan DONE; CP-3 Unity 6 LTS + Android DONE; CP-4 Bootstrap & compile (0 error/0 warning) DONE; CP-5 7 scene DONE; CP-6 QA 10-poin DONE (8 PASS, 2 PARTIAL, 0 FAIL, 0 BLOCKED) |
| **Validation Results** | Unity compile `0 error / 0 warning`; UTF EditMode `6/6 PASS`; UTF PlayMode `7/7 PASS`; `csc.exe` M1 `22/22 PASS` & M2 `10/10 PASS`; `FINAL_3D_MODELS=0`; `LEAKS=0`; `PHASE2_CHANGED=0`; belum ada commit/push M2 |

---

## 1. Verifikasi Git Milestone 1 (Selesai & Di-push)

- **Commit Message:** `feat(phase3): complete M1 core domain engine and localization foundation`
- **Commit SHA (full):** `5f02bcd89d6c4c131418f58ece43587f7eb97072` (`5f02bcd`)
- **Remote `origin/main`:** `5f02bcd89d6c4c131418f58ece43587f7eb97072` (cocok 100%)
- **Jumlah File:** `30` file baru (`2.763` insertions), total terlacak: `104` file (`74 + 30`)
- **Pemeriksaan Keamanan:** `EXACT_MATCH_COUNT=30`, `M1_IGNORED=0`, `SECRET_HITS=0`, `STATUS_AFTER=0`, dokumen Phase 2 & arsip V1 tidak diubah.

Daftar 30 file M1 yang masuk pada commit `5f02bcd`:
1. `Localization/en-US/{Instructions,LearningContent,Stories,UI}.json` (4 file)
2. `Localization/id-ID/{Instructions,LearningContent,Stories,UI}.json` (4 file)
3. `colab/configs/p3_w01_pipeline_params.json`, `colab/notebooks/p3_m1_audio_and_asset_validator.ipynb` (2 file)
4. `docs/03-architecture/PHASE_3_EXECUTION_PLAN.md` (1 file)
5. `docs/04-audit-logs/PHASE_3_M1_QA_REPORT.md`, `docs/04-audit-logs/m1_verification_evidence.jpg` (2 file)
6. `tools/validate_m1.py` (1 file)
7. `unity-project/Assets/_Eirania/AdaptiveLearning/{AdaptiveLearningEngine.cs,Eirania.Learning.asmdef,SkillMasteryModel.cs}` (3 file)
8. `unity-project/Assets/_Eirania/Core/{CharacterDisplayNameResolver.cs,CharacterRoster.cs,Eirania.Core.asmdef,GameFlowStateMachine.cs,ParentGateService.cs}` (5 file)
9. `unity-project/Assets/_Eirania/Storage/{Eirania.Storage.asmdef,IProgressRepository.cs,InMemoryProgressRepository.cs,Schema/001_initial_schema.sql}` (4 file)
10. `unity-project/Assets/_Eirania/Tests/EditMode/{Eirania.Tests.EditMode.asmdef,EiraniaM1TestSuite.cs}` (2 file)
11. `unity-project/Assets/_Eirania/Worlds/W01_LetterForest/{Eirania.Worlds.W01.asmdef,LetterForestMiniGameController.cs}` (2 file)

---

## 2. Spesifikasi Host & Versi Lingkungan Unity Terpasang

**Cek Host Sebelum & Sesudah Instalasi:**
- **OS:** Windows 11 Enterprise LTSC (`10.0.26100`)
- **CPU:** Intel Core i7-3770 @ 3.40 GHz (4 core / 8 thread)
- **RAM:** `15.95 GB` total (`6.20 GB` bebas saat cek awal)
- **GPU:** NVIDIA GeForce GT 610 (`2048 MB` VRAM, driver `388.13`, Fermi, DX11 only — tanpa Vulkan)
- **Disk `C:`:** `348.93 GB` bebas sebelum instalasi -> `324.95 GB` bebas setelah instalasi Unity & Android SDK/NDK/OpenJDK

**Versi Resmi Terpasang (Stabil / Non-Beta, Terverifikasi `unity editors verify 6000.3.30f1`):**

| Komponen | Versi Lengkap | Status |
|---|---|---|
| **Unity Hub** | `4.0.3.65535` (MSIX via `winget`) | `ok` |
| **Unity CLI** | `1.3.0` (`win32-x64`, pengganti headless CLI di Hub 4.x) | `ok` |
| **Unity 6 LTS Editor** | `6000.3.30f1` (`x86_64`, default, `f`-channel LTS) | `ok` |
| **Android Build Support** | `android` (`6000.3.30f1`) | `ok` |
| **OpenJDK** | `Temurin-17.0.21+9` (2026-10-20) | `ok` |
| **Android NDK** | `r27c` | `ok` |
| **CMake** | `3.22.1` | `ok` |
| **Android SDK Build Tools** | `36.0.0` | `ok` |
| **Android SDK Platform Tools** | `37.0.1` | `ok` |
| **Android SDK Platforms** | `android-34`, `android-35`, `android-36`, `android-37.0` | `ok` |
| **Android SDK Command Line Tools** | `21.0` | `ok` |
| **URP (`com.unity.render-pipelines.universal`)** | `17.3.0` (builtin) | `ok` |
| **Input System (`com.unity.inputsystem`)** | `1.20.1` (registry) | `ok` |
| **uGUI (`com.unity.ugui`)** | `2.0.0` (builtin) | `ok` |
| **Addressables (`com.unity.addressables`)** | `2.10.3` (registry) | `ok` |
| **Unity Test Framework (`com.unity.test-framework`)** | `1.6.0` (builtin) | `ok` |

*Catatan:*
1. Lisensi **Unity Personal** terverifikasi aktif (`Assigned`).
2. `Unity 6000.7.0f1` (dengan modul Web) juga terpasang melalui onboarding Unity Hub saat login; proyek EIRANIA tetap dipin ke **`6000.3.30f1`** (LTS 30 patch, `default: true`).
3. `unity terms status` untuk `6000.3.30f1` masih `not-accepted` (`Terms-ab226874cee4cd78578595cfff049e48`). Mode headless `-batchmode` berjalan penuh, namun saat membuka **Unity Editor berjendela** pertama kali Anda perlu menyetujui dialog Terms (atau menjalankan `unity terms accept 6000.3.30f1` setelah meninjau `https://unity.com/legal/editor-terms-of-service/software`).

---

## 3. Deliverable Milestone 2 (Belum Di-commit/Push)

1. **Rencana Eksekusi:** [PHASE_3_M2_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_3_M2_EXECUTION_PLAN.md) (`24.205` byte).
2. **Unity 6 LTS URP Mobile Project (`unity-project/`):**
   - Di-bootstrap dari template resmi `com.unity.template.3d-cross-platform-17.0.14.tgz` (`Packages/`, `ProjectSettings/`, `Assets/Settings/` berisi `Mobile_RPAsset`, `PC_RPAsset`, `Mobile_Renderer`, `PC_Renderer`).
   - Dikonfigurasi oleh [EiraniaProjectConfigurator.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Editor/EiraniaProjectConfigurator.cs): `ActiveTarget=Android`, `com.eirania.studio.app`, IL2CPP ARM64, minSdk API 26, targetSdk Auto, Linear color space, Landscape Left/Right AutoRotation, `renderOutsideSafeArea = true`, `runInBackground = true`.
3. **7 Scene Playable Greybox (terdaftar di `EditorBuildSettings`):**
   - `0`: `Assets/_Eirania/Scenes/Bootstrap.unity` (`7.143 B`)
   - `1`: `Assets/_Eirania/Scenes/MainMenu.unity` (`9.469 B`)
   - `2`: `Assets/_Eirania/Scenes/CharacterSelection.unity` (`9.489 B`)
   - `3`: `Assets/_Eirania/Scenes/ParentGate.unity` (`7.135 B`)
   - `4`: `Assets/_Eirania/Scenes/WorldMap.unity` (`7.131 B`)
   - `5`: `Assets/_Eirania/Scenes/W01_LetterForest.unity` (`9.487 B`)
   - `6`: `Assets/_Eirania/Scenes/Settings.unity` (`7.131 B`)
4. **12 Assembly Definitions (`.asmdef`):**
   - Pure C# (`noEngineReferences: true`): `Eirania.Core`, `Eirania.Localization`, `Eirania.Learning`, `Eirania.Storage`, `Eirania.Storage.Unity`, `Eirania.Worlds.W01`, `Eirania.Tests.EditMode`.
   - Unity-referencing: `Eirania.UI`, `Eirania.App`, `Eirania.Editor`, `Eirania.Tests.UnityEditMode`, `Eirania.Tests.PlayMode`.
5. **Localization & Zero Hardcoded Strings:**
   - `Localization/{id-ID,en-US}/UI.json` diperluas menjadi **97 key per locale** (paritas 100%, `86` referensi key di C# terverifikasi `0` missing) dan disinkronkan ke `unity-project/Assets/_Eirania/Resources/Localization/` (`8` file).
   - [LetterForestMiniGameController.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Worlds/W01_LetterForest/LetterForestMiniGameController.cs) memuat prompt dari `ILocalizationService` (`Instructions.json` & `LearningContent.json`), nol string gameplay hardcoded, anchor `LetterObjectMatch` sesuai locale (`id-ID` vs `en-US`), pilihan teracak deterministik.
6. **Penyimpanan Lokal Offline-First:**
   - `SqliteProgressRepository` + `NativeSqlite3` mengeksekusi `001_initial_schema.sql` dan migrasi aditif `002_add_last_streak_day.sql` (`PRAGMA foreign_keys = ON`, WAL mode, query terparameter).
   - `JsonFileProgressRepository` fallback atomic tersedia jika binary native `sqlite3` tidak ada.
   - Di Unity `6000.3.30f1` Editor runtime, `ProgressRepositoryFactory` otomatis memilih **native `SQLite 3.39.2`** tanpa plugin berbayar.
7. **Karakter V2 (Placeholder Greybox Only):**
   - `GreyboxAvatarFactory` merakit stand-in primitif Unity setinggi `1.00 m` dengan penanda siluet khas (`IB1` goggles, `IB3` peci navy, `IG1` kuncir kuda satu + pita kuning, `IG3` bergo mustard). **Nol model 3D final (`.blend`, `.fbx`, `.glb`, `.gltf`).**
8. **Harness Verifikasi:** [validate_m2.py](file:///c:/Users/REZA/Documents/Eirania/tools/validate_m2.py) (baru) dan [validate_m1.py](file:///c:/Users/REZA/Documents/Eirania/tools/validate_m1.py) (cakupan pure-C# diperbarui agar tetap jalan berdampingan dengan assembly Unity).

---

## 4. Hasil Pengujian QA 10-Poin (Status Jujur)

| # | Area QA | Status | Bukti & Catatan Pengujian Nyata |
|---|---|---|---|
| 1 | Compile seluruh C# melalui Unity | **`PASS`** | Unity `6000.3.30f1` batchmode (`BuildAllAndConfigure`, EditMode, PlayMode): `0` error, `0` warning pada seluruh 12 assembly (`EIRANIA_CS_DIAG=0`). |
| 2 | Unity Test Framework | **`PASS`** | EditMode: **`6/6` PASS** (`0.42s`, `editmode.xml`). PlayMode: **`7/7` PASS** (`12.83s`, `playmode.xml`). Tambahan `csc.exe /platform:x64 /warnaserror`: M1 `22/22` PASS + M2 `10/10` PASS. |
| 3 | Seluruh 7 scene & transisi | **`PASS`** | 7/7 `.unity` terverifikasi ada & berurutan di `EditorBuildSettings` (`Bootstrap` index 0). PlayMode memverifikasi `Bootstrap -> MainMenu`, `MainMenu -> CharacterSelection -> WorldMap -> W01_LetterForest`, dan `Settings -> ParentGate -> Settings`. |
| 4 | Gameplay `W01` A–E | **`PASS`** | PlayMode `FullMiniGameAERound_HintsStarsCollectiblesAndRestart` menyelesaikan seluruh 5 huruf (`UpperLowerMatch`, `PhonicsSoundMatch`, `LetterObjectMatch`), memicu 3 salah berturut-turut (`0` pengurangan bintang, hint `0->1->2` + fade), memperoleh `9` bintang (`1` guided + `8` unguided), membuka `5/5` koleksi `COL_LF_A..E`, dan mencapai `Celebration`. |
| 5 | Penyimpanan & pemulihan progress | **`PASS`** | PlayMode menghancurkan & menginisialisasi ulang `AppContext` terhadap folder yang sama pada **SQLite `3.39.2`**: `9` bintang & `5` koleksi pulih utuh. `validate_m2.py` memverifikasi hal sama pada **SQLite `3.45.1`** + migrasi `002` + `CHECK` constraint + `JsonFileProgressRepository`. *(Lihat catatan ARM64 di Bagian 6.)* |
| 6 | Ketiga mode bahasa | **`PASS`** | `BILINGUAL`, `ID_ONLY`, `EN_ONLY` terverifikasi di EditMode & PlayMode (`Let's Play!` / `Ayo Bermain!` / `id-ID` bridge + klip VO `id-ID/girl/lf_alpha_*.ogg` & `en-US/girl/vocab_*.ogg`). Pergantian bahasa mempertahankan seluruh bintang & progres. |
| 7 | 4 karakter & custom naming | **`PASS`** | PlayMode `FourCharactersAndCustomNaming_IndependentAndValidated` + EditMode `TC-01..TC-07`: 4 nama diubah independen, nama `>16` karakter ditolak, fallback 3 tingkat bekerja (`Raka`, `Danis`, `Nana`, `Sahabat`/`Friend`), ID internal tidak berubah (`CHAR_MC_GIRL_02`). |
| 8 | Parent Gate | **`PASS`** | PlayMode `SettingsScene_RedirectsToParentGate_WhenLocked`: akses langsung `Settings` dialihkan ke `ParentGate`, jawaban salah ditolak, jawaban benar membuka `Settings`. `HOLD_3S` (`2999 ms` ditolak, `3000 ms` lulus) teruji di `TC-09`. Nol iklan/pembelian/tautan eksternal di area anak. |
| 9 | Resolusi & orientasi layar Android | **`PARTIAL`** | `PlayerSettings` Landscape-only AutoRotation, `CanvasScaler` `1920x1080` (`match=0.5`), dan unit test `SafeAreaFitter` pada 20:9 (`2400x1080`), 16:9 (`1920x1080`), & 4:3 (`2048x1536`) **PASS**. Belum diuji visual langsung pada perangkat/emulator Android (APK belum dibangun di M2). |
| 10 | Performa & penggunaan memori | **`PARTIAL`** | Snapshot PlayMode (`-nographics`, `MainMenu -> W01_LetterForest` + start round): `EditorTotalAllocated=173 MB`, `EditorTotalReserved=497 MB`, `EditorMonoUsed=792 MB` (termasuk domain Mono Editor), **`SceneDelta=+1 MB`** (`791 -> 792 MB`). Profiling FPS/GPU/memori standalone Android APK belum dilakukan (GPU host GT 610 tanpa Vulkan; APK target M3). |

---

## 5. Daftar Bug Ditemukan & Perbaikan

| ID | Lokasi | Gejala | Perbaikan | Status |
|---|---|---|---|---|
| `M2-BUG-01` | `tools/validate_m2.py`, `NativeSqlite3.cs` | `csc.exe` default 32-bit (`anycpu32bitpreferred`) memicu `AccessViolationException` saat `sqlite3_open_v2` | Tambahkan `/platform:x64` di `validate_m2.py` dan `sqlite3_initialize()` di `NativeSqlite3.IsAvailable()` | `RESOLVED` |
| `M2-BUG-02` | `EiraniaM2PlayModeTests.cs` | `CS0104` ambiguitas `AppContext` (`Eirania.App.AppContext` vs `System.AppContext`) | Tambahkan alias `using AppContext = Eirania.App.AppContext;` | `RESOLVED` |
| `M2-BUG-03` | `AppContext.cs` | `AddComponent<AppContext>()` memanggil `Awake()` secara sinkron dengan `null` sehingga `overrideStorageDir` diabaikan saat test (DB masuk `LocalLow`) | Tambah `_pendingOverrideStorageDir` (`try/finally`) sebelum `AddComponent`, bersihkan DB sisa di `LocalLow` (`LEAKED_DB_AFTER=False`) | `RESOLVED` |
| `M2-BUG-04` | `EiraniaM2PlayModeTests.cs` | Assertion `GC.GetTotalMemory < 256 MB` gagal (`794 MB`) karena mengukur seluruh domain Mono Unity Editor | Ubah ke pengukuran delta `MainMenu -> W01_LetterForest` (`SceneDeltaMB < 128`, aktual `+1 MB`) + log angka penuh Editor | `RESOLVED` |
| `M2-BUG-05` | `EiraniaM2PlayModeTests.cs` | `sqlite3_prepare_v2 failed (21)` di `RuntimeMemoryAndBackend_Snapshot` karena `SceneRouter` tidak me-reload `W01_LetterForest` yang tersisa dari test sebelumnya | Force-load `MainMenu` lalu `W01_LetterForest` via `SceneManager.LoadScene` di test | `RESOLVED` |

---

## 6. Risiko & Catatan Untuk Milestone 3 (Audio, Aset & APK Android)

1. **Native `libsqlite3.so` ARM64 untuk Android:** Di Windows Editor, Unity `6000.3.30f1` sudah menyediakan `sqlite3` `3.39.2`. Untuk Android API 24+ (pembatasan linker namespace sistem), bundel binary `sqlite.org` *public domain* `libsqlite3.so` (`arm64-v8a`) ke `Assets/Plugins/Android/` sebelum build APK M3 agar tidak jatuh ke `JsonFileProgressRepository`.
2. **GPU Lokal GT 610 (Fermi, driver `388.13`):** Batchmode `-nographics` bekerja mulus. Jika membuka Unity Editor berjendela di mesin ini, gunakan flag `-force-d3d11` bila diperlukan, dan lakukan validasi visual/FPS akhir langsung pada APK Android (MuMuPlayer / perangkat fisik).
3. **Unity Editor Software Terms:** Jalankan `unity terms accept 6000.3.30f1` (atau klik *Accept* saat pertama kali membuka Unity Editor berjendela).
4. **Upgrade UI Font & Audio VO:** M2 memakai `LegacyRuntime.ttf` dan `AudioVoStub` (nada sintetis + log key VO universal). Di M3, upgrade ke TextMeshPro SDF (Nunito/Fredoka/Quicksand) dan produksi file audio `.ogg` native `id-ID` & `en-US` via Google Colab Ultra / pipeline audio.
5. **Visual Capture / Screenshot:** Karena `-nographics` (GPU GT 610 & Terms Editor belum diterima untuk sesi berjendela), screenshot in-game belum diambil di M2 dan akan diambil setelah Terms diterima / pada build Android M3.
