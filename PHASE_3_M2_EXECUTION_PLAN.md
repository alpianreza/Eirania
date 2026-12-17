# EIRANIA — PHASE 3 MILESTONE 2 (M2) EXECUTION PLAN
## Playable Greybox: `W01_LETTER_FOREST` (Huruf A–E)

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M2-PLAN` |
| **Status** | `IN_PROGRESS` |
| **Assigned Agent** | AGY Director + Product Architect + Unity Developer + Learning Designer + QA Engineer |
| **Tanggal** | 2026-12-17 |
| **Input** | Persetujuan user M2, baseline M1 commit `5f02bcd` (30 file, 22/22 test PASS), [PHASE_3_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/PHASE_3_EXECUTION_PLAN.md), [04_Technical_Architecture.md](file:///c:/Users/REZA/Documents/Eirania/docs/01-foundation/04_Technical_Architecture.md), [EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md), [UI_DESIGN_SYSTEM.md](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/UI_DESIGN_SYSTEM.md) |
| **Output** | Dokumen rencana ini (`PHASE_3_M2_EXECUTION_PLAN.md`), Unity 6 LTS URP Mobile project di `unity-project/`, 7 scene playable greybox, integrasi domain M1 + Localization + Storage lokal, & laporan QA `docs/04-audit-logs/PHASE_3_M2_QA_REPORT.md` |
| **Logs** | Log instalasi Unity, batchmode compile, & hasil Unity Test Framework disimpan di folder scratch AGY (di luar repo) |
| **Checkpoints** | CP-1: M1 pushed (`5f02bcd`) — DONE; CP-2: Plan dibuat; CP-3: Unity Hub + Unity 6 LTS + Android terpasang; CP-4: Project & modul kompilasi bersih; CP-5: 7 scene & gameplay A–E terbangun; CP-6: QA 10-poin selesai (tanpa commit/push M2 sebelum approval) |
| **Validation Results** | Menunggu eksekusi CP-3 s.d. CP-6 (status awal: `NOT TESTED`) |

---

## 1. Tujuan & Batasan Milestone 2

**Target Utama:** Menghasilkan prototype **EIRANIA `W01_LETTER_FOREST` (Huruf A–E)** yang benar-benar dapat dimainkan di **Unity 6 LTS** menggunakan greybox UI dan placeholder asset, dengan alur lengkap 7 scene, 4 karakter V2 Indonesia-First, custom naming independen, 3 mode bahasa (`BILINGUAL`, `ID_ONLY`, `EN_ONLY`), Parent Gate, Adaptive Learning Engine, dan penyimpanan progres lokal offline-first.

**Batasan Wajib (Freeze & Safety):**
1. **DILARANG** membuat model 3D final (`.blend`, `.fbx`, `.glb`, `.gltf`), rig karakter final, atau mengubah desain/proporsi 4 karakter V2 (`IB1`, `IB3`, `IG1` kuncir satu, `IG3` bergo). Hanya placeholder primitif/greybox yang digunakan.
2. **DILARANG** menginstal versi beta/experimental, software berbayar, atau mengubah konfigurasi sistem yang tidak perlu.
3. **DILARANG** melakukan `git commit` atau `git push` untuk perubahan M2 sebelum laporan M2 disetujui pengguna.
4. **DILARANG** menghapus atau mengubah dokumen Phase 2 maupun arsip V1 (`art-source/_archive/`, `EIRANIA_CHARACTER_*.md` lama).
5. **Privasi & Etika Anak (COPPA / Google Play Families):** Nol iklan pihak ketiga, nol open chat/UGC, nol pembelian/tautan eksternal di area anak, nol pengurangan bintang pada jawaban salah, nol tekanan streak.

---

## 2. Profil Host & Lingkungan Unity Target

Hasil pemeriksaan aktual sebelum instalasi (2026-12-17):

| Komponen | Hasil Aktual | Catatan Kesiapan |
|---|---|---|
| **OS** | Windows 11 Enterprise LTSC (`10.0.26100`) | READY |
| **Drive `C:`** | `348.93 GB` bebas / `953.14 GB` total | READY (kebutuhan Unity 6 + Android ~15–25 GB) |
| **Drive `D:`** | `99.68 GB` bebas / `1,863.01 GB` total | READY (cadangan) |
| **RAM** | `15.95 GB` total (`6.20 GB` bebas saat cek) | READY (tutup aplikasi berat saat compile/build) |
| **CPU** | Intel Core i7-3770 @ 3.40 GHz (4C/8T) | READY |
| **GPU** | NVIDIA GeForce GT 610 (2 GB VRAM, driver `388.13`) | **RISIKO** — Fermi lama, DX11 only (tanpa Vulkan); batchmode `-nographics` & `-force-d3d11` diprioritaskan |
| **Package Manager** | `winget v1.30.320` | READY (`Unity.UnityHub 4.0.3` MSIX tersedia) |
| **Android Emulator** | MuMuPlayer (`adb.exe` terbundel di folder instalasi) | PARTIAL (belum di `PATH`) |

**Target Instalasi (Stabil Only, Non-Beta):**
- **Unity Hub** (stabil terbaru via `winget` / official installer)
- **Unity 6 LTS Editor** (rilis `f`-channel stabil terbaru dari lini LTS `6000.0.x` atau `6000.3.x` sesuai ketersediaan Unity Hub)
- **Universal Render Pipeline (URP)** (paket `com.unity.render-pipelines.universal`)
- **Android Build Support** + **Android SDK & NDK Tools** + **OpenJDK**

Versi lengkap aktual (Editor, SDK, NDK, OpenJDK, URP) akan dicatat di `PHASE_3_M2_QA_REPORT.md` setelah instalasi selesai.

---

## 3. Arsitektur Unity Project & Assembly Definitions

Pemisahan lapisan menjaga agar logika domain murni tetap dapat diuji tanpa `UnityEngine` (cepat, deterministik, kompatibel `csc.exe` & Unity Test Framework), sementara lapisan presentasi/Unity hidup di assembly terpisah.

```text
+-------------------------------------------------------------------+
|  Eirania.Editor (Editor-only: SceneBuilder, Sync, Configurator)   |
+-------------------------------------------------------------------+
|  Eirania.App (BootstrapLoader, AppContext, SceneRouter, 7 Scene   |
|               Controllers, GreyboxAvatarFactory, AudioStub)       |
+-------------------------------+-----------------------------------+
|  Eirania.UI (SafeAreaFitter,  |  Eirania.Storage.Unity            |
|  EiraniaTheme, UiFactory,     |  (SqliteProgressRepository,       |
|  DebounceButton, Ellipsis)    |   JsonFileProgressRepository,     |
|                               |   ProgressRepositoryFactory)      |
+---------------+---------------+---------------+-------------------+
|               v                               v                   |
|  Eirania.Worlds.W01  --->  Eirania.Learning   Eirania.Storage     |
|  (LetterForestMiniGame)    (AdaptiveEngine)   (IProgressRepo)     |
+---------------+-------------------------------+-------------------+
|               v                               v                   |
|         Eirania.Localization  --------->  Eirania.Core            |
|         (SimpleJson, JsonLoc)             (Roster, NameResolver,  |
|                                            ParentGate, FSM,       |
|                                            ILocalizationService)  |
+-------------------------------------------------------------------+
  (Lapisan bawah: noEngineReferences = true, zero UnityEngine refs)
```

**Keputusan Teknis Kunci M2:**
1. **Zero Hardcoded Gameplay Strings:** `ILocalizationService` ditempatkan di `Eirania.Core`; implementasi `JsonLocalizationService` + parser `SimpleJson` (C# 5-compatible, nol dependensi luar) ditempatkan di `Eirania.Localization`. `LetterForestMiniGameController` direfaktor untuk memuat seluruh prompt dari `Instructions.json` dan memperbaiki `LetterObjectMatch` agar `EN_ONLY` menampilkan anchor `en-US` (`Apple/Ball/Cat/Duck/Egg`) secara benar, dengan tetap menjaga konstruktor 2-argumen agar 22 test M1 tetap lulus.
2. **Sinkronisasi Localization:** Folder root `Localization/{id-ID,en-US}/*.json` tetap menjadi *single source of truth*. Script `EiraniaLocalizationSync` (Editor) dan `tools/validate_m2.py` menyalinnya ke `unity-project/Assets/_Eirania/Resources/Localization/{id-ID,en-US}/` agar dapat dibaca sinkron & 100% offline baik di Editor maupun Android APK (migrasi ke **Addressables** dijadwalkan di M3 bersama aset audio VO & 3D).
3. **Penyimpanan Lokal Offline-First (SQLite):** `SqliteProgressRepository` mengeksekusi `001_initial_schema.sql` (plus migrasi aditif `002_add_last_streak_day.sql` untuk kolom `last_streak_day_at` yang dipakai `SkillMasteryRecord`) melalui P/Invoke `sqlite3` (nol plugin berbayar, `PRAGMA foreign_keys = ON`, WAL mode, query terparameter) di `Application.persistentDataPath/eirania.db`. `ProgressRepositoryFactory` memeriksa ketersediaan native library `sqlite3` di runtime dan menyediakan `JsonFileProgressRepository` (atomic write `.tmp` -> `.json`) hanya sebagai fallback transparan jika binary native belum tersedia (dicatat eksplisit di log & QA report).
4. **UI Greybox via uGUI + `LegacyRuntime.ttf`:** Menggunakan `UnityEngine.UI` (`CanvasScaler` Scale With Screen Size `1920x1080`, `matchWidthOrHeight = 0.5`) dan font bawaan Unity 6 `LegacyRuntime.ttf` agar build/test headless berjalan tanpa popup *Import TMP Essential Resources*. Warna mematuhi 100% pasangan terverifikasi WCAG 2.1 dari `eirania_color_tokens.json` (`#FFF9EF`, `#1F2D4D`, `#3AA6E8` + `#1F2D4D`, `#1B75B0` + `#FFFFFF`, `#FFB703` + `#1F2D4D`, `#52B788` + `#1F2D4D`, `#FFE08A` + `#1F2D4D`, `#C24D3A` + `#FFFFFF` hanya untuk alert orang tua). Upgrade ke TextMeshPro SDF dilakukan di M3.
5. **Alignment `GameFlowStateMachine` <-> 7 Scene:** `SceneRouter` memetakan state `GameScreenState` + flag overlay ke 7 scene target tanpa merusak kontrak API M1. Setiap scene memanggil `AppContext.EnsureInitialized()` sehingga dapat diuji langsung di Unity Editor Play Mode maupun dari `Bootstrap`.
6. **Multi-Profile & Input Safety:** `IProgressRepository` ditambah `IList<ChildProfile> GetAllProfiles()` untuk pemilihan/penambahan profil anak di `Settings`. Seluruh tombol anak menerapkan hitbox besar (`>= 88–120` unit referensi) dan debounce `250 ms` untuk mencegah double-tap anak usia 2–4 tahun.

---

## 4. Struktur Folder `unity-project/`

```text
Localization/                                  # Single source of truth (root repo)
├── id-ID/{UI,Instructions,LearningContent,Stories}.json
└── en-US/{UI,Instructions,LearningContent,Stories}.json

unity-project/
├── Packages/
│   └── manifest.json                          # URP, Input System, uGUI, Addressables, Test Framework
├── ProjectSettings/                           # Android target, IL2CPP ARM64, Landscape, Linear
└── Assets/
    ├── Settings/                              # URP Pipeline & Mobile Renderer asset (dari template)
    └── _Eirania/
        ├── Core/                              # Eirania.Core.asmdef (M1 + ILocalizationService, EiraniaSceneNames)
        ├── Localization/                      # Eirania.Localization.asmdef (SimpleJson, JsonLocalizationService)
        ├── AdaptiveLearning/                  # Eirania.Learning.asmdef (M1)
        ├── Storage/                           # Eirania.Storage.asmdef (M1 + Schema/001, 002)
        ├── StorageUnity/                      # Eirania.Storage.Unity.asmdef (NativeSqlite3, SqliteProgressRepository,
        │                                      #   JsonFileProgressRepository, ProgressRepositoryFactory)
        ├── Worlds/W01_LetterForest/           # Eirania.Worlds.W01.asmdef (LetterForestMiniGameController)
        ├── UI/                                # Eirania.UI.asmdef (EiraniaTheme, SafeAreaFitter, UiFactory,
        │                                      #   DebouncedButton, EllipsisLabel)
        ├── App/                               # Eirania.App.asmdef (AppContext, BootstrapLoader, SceneRouter,
        │                                      #   AudioVoStub, GreyboxAvatarFactory, 6 Scene Controllers)
        ├── Editor/                            # Eirania.Editor.asmdef (EiraniaLocalizationSync,
        │                                      #   EiraniaProjectConfigurator, EiraniaM2SceneBuilder)
        ├── Resources/Localization/            # Mirror sinkron otomatis dari repo root Localization/
        ├── Scenes/                            # 7 scene (.unity) dibuat deterministik oleh SceneBuilder
        │   ├── Bootstrap.unity                # Build Index 0
        │   ├── MainMenu.unity                 # Build Index 1
        │   ├── CharacterSelection.unity       # Build Index 2
        │   ├── ParentGate.unity               # Build Index 3
        │   ├── WorldMap.unity                 # Build Index 4
        │   ├── W01_LetterForest.unity         # Build Index 5
        │   └── Settings.unity                 # Build Index 6
        └── Tests/
            ├── EditMode/                      # Eirania.Tests.EditMode.asmdef (M1 + M2 unit & NUnit wrapper)
            └── PlayMode/                      # Eirania.Tests.PlayMode.asmdef (scene flow smoke tests)
```

---

## 5. Daftar 7 Scene & Alur Transisi

| # | Scene | `GameFlowStateMachine` State | Fungsi Utama (Greybox) | Transisi Keluar |
|---|---|---|---|---|
| 0 | `Bootstrap` | Init (`MainMenu` target) | Inisialisasi `AppContext` (`DontDestroyOnLoad`), muat localization, buka storage, seed profil default (`CHILD_DEFAULT`, `CHAR_MC_GIRL_02`, `TIER_B`, `BILINGUAL`, `id-ID`) + 4 nama saran opsional | `MainMenu` |
| 1 | `MainMenu` | `MainMenu` | Judul, tagline, badge offline-ready, preview nama & avatar aktif, 3 tombol utama (nol iklan/tautan luar) | `CharacterSelection`, `WorldMap`, `ParentGate` |
| 2 | `CharacterSelection` | `CharacterSelect` | 4 kartu karakter V2 (`CHAR_MC_BOY_01..CHAR_MC_GIRL_02`), avatar primitif `1.00 m` pembeda siluet (goggles, peci, kuncir satu, bergo), nama terselesaikan via `CharacterDisplayNameResolver`, simpan `ActiveAvatarKey` | `WorldMap`, `MainMenu` |
| 3 | `ParentGate` | `IsParentGateOpen = true` | Gerbang dewasa `ParentGateService`: mode `MATH` (default) & toggle `HOLD_3S` (tahan 3.000 ms), retry ramah tanpa hukuman | `Settings` (lulus), scene asal (batal) |
| 4 | `WorldMap` | `WorldSelect` | 6 kartu dunia: `W01_LETTER_FOREST` terbuka (tagline `{active_char_name}`, bintang & koleksi), `W02`–`W06` tampil terkunci lembut (*coming soon*) | `W01_LetterForest`, `CharacterSelection`, `ParentGate`, `MainMenu` |
| 5 | `W01_LetterForest` | `LetterForest` / `MiniGameAE` / `Celebration` | Clearing 3D greybox (tanah, pohon primitif, tunggul, kamera 3/4, avatar aktif `1.00 m`) + mini-game A–E (`UpperLowerMatch`, `PhonicsSoundMatch`, `LetterObjectMatch`), hint 3 tingkat, bridge `BILINGUAL`, stub VO universal, Effort Stars, layar perayaan | `WorldMap`, `ParentGate` |
| 6 | `Settings` | `IsParentDashboardOpen = true` | Guard: redirect ke `ParentGate` jika belum lulus. Pemilih/tambah profil anak, tier usia (`A/B/C`), ringkasan progres, **4 input nama karakter independen** + validasi + tombol saran + tip COPPA, **3 mode bahasa** (tanpa reset progres), slider batas waktu harian (`5–180` mnt) | Scene asal (`CloseOverlays`) |

---

## 6. Daftar Komponen & Script Baru/Diperbarui

### A. Pure C# (`noEngineReferences: true`)
- `Core/ILocalizationService.cs` *(baru)*: kontrak `Get`, `Format`, `GetSkillAnchorWord`, `GetBilingualPair`, `ResolveLocale`.
- `Core/EiraniaSceneNames.cs` *(baru)*: konstanta 7 nama scene & urutan build.
- `Localization/SimpleJson.cs` *(baru)*: parser/serializer JSON RFC 8259 ringan tanpa dependensi.
- `Localization/JsonLocalizationService.cs` *(baru)*: memuat `UI.json`, `Instructions.json`, `LearningContent.json` untuk `id-ID` & `en-US`, substitusi token, dan fallback locale aman.
- `Storage/IProgressRepository.cs` & `InMemoryProgressRepository.cs` *(update)*: tambah `GetAllProfiles()`.
- `Storage/Schema/002_add_last_streak_day.sql` *(baru)*: migrasi aditif kolom `last_streak_day_at` pada `skill_mastery`.
- `Worlds/W01_LetterForest/LetterForestMiniGameController.cs` *(update)*: injeksi `ILocalizationService` opsional, hapus seluruh string prompt hardcoded, tambahkan field `PromptKey`/`PromptLetter`/`PromptAnchorWord`, dan perbaiki anchor `EN_ONLY` pada `LetterObjectMatch`.

### B. Unity Runtime & Storage
- `StorageUnity/NativeSqlite3.cs` *(baru)*: P/Invoke aman `sqlite3` (deteksi ketersediaan runtime tanpa crash).
- `StorageUnity/SqliteProgressRepository.cs` *(baru)*: implementasi penuh `IProgressRepository` atas `001_initial_schema.sql` + `002_add_last_streak_day.sql`.
- `StorageUnity/JsonFileProgressRepository.cs` *(baru)*: fallback penyimpanan atomic JSON di `Application.persistentDataPath` jika library native belum terbundel.
- `StorageUnity/ProgressRepositoryFactory.cs` *(baru)*: memilih `SqliteProgressRepository` terlebih dahulu, fallback transparan ke `JsonFileProgressRepository` dengan properti `ActiveBackendName`.
- `UI/EiraniaTheme.cs` *(baru)*: palet warna terverifikasi WCAG 2.1 (`#FFF9EF`, `#1F2D4D`, `#3AA6E8`, `#1B75B0`, `#FFB703`, `#52B788`, `#FFE08A`, `#C24D3A`, warna 4 karakter).
- `UI/SafeAreaFitter.cs` *(baru)*: penyesuaian `RectTransform` terhadap `Screen.safeArea` untuk layar 20:9 s.d. 4:3 (re-apply saat resolusi/orientasi berubah).
- `UI/UiFactory.cs` *(baru)*: helper konstruksi Canvas, Panel, Button (`DebouncedButton` 250 ms), Text (`resizeTextForBestFit` + truncation), InputField, Slider, Toggle berbasis `LegacyRuntime.ttf` (plus `EventSystem`).
- `App/AppContext.cs` *(baru)*: service locator `DontDestroyOnLoad` + `EnsureInitialized()` + event `OnLocaleOrProfileChanged`.
- `App/SceneRouter.cs` *(baru)*: orkestrasi perpindahan 7 scene & penyimpanan `ReturnSceneName` untuk `ParentGate`/`Settings`.
- `App/AudioVoStub.cs` *(baru)*: memutar nada lembut sintetis (procedural `AudioClip` non-file) untuk feedback & mencatat kunci VO universal (`id-ID/girl/lf_alpha_a.ogg`, `en-US/girl/vocab_apple.ogg`) tanpa live TTS.
- `App/GreyboxAvatarFactory.cs` *(baru)*: membuat placeholder primitif Unity `1.00 m` yang membedakan 4 karakter V2 secara instan (tanpa aset 3D final).
- `App/BootstrapLoader.cs`, `MainMenuController.cs`, `CharacterSelectionController.cs`, `ParentGateController.cs`, `WorldMapController.cs`, `LetterForestSceneController.cs`, `SettingsController.cs` *(baru)*.

### C. Unity Editor & Tests
- `Editor/EiraniaLocalizationSync.cs` *(baru)*: sinkronisasi `Localization/` -> `Assets/_Eirania/Resources/Localization/` + menu item `EIRANIA/Sync Localization`.
- `Editor/EiraniaProjectConfigurator.cs` *(baru)*: konfigurasi `PlayerSettings` Android, `ScreenOrientation.AutoRotation` (LandscapeLeft/Right), Linear color space, `runInBackground = true`, URP mobile defaults.
- `Editor/EiraniaM2SceneBuilder.cs` *(baru)*: membangun & menyimpan seluruh 7 scene `.unity` secara deterministik dan mendaftarkannya ke `EditorBuildSettings.scenes` (`Bootstrap` index 0).
- `Tests/EditMode/EiraniaM2DomainTests.cs` & `EiraniaNUnitAdapter.cs` *(baru)*: pengujian `JsonLocalizationService`, `LetterForestMiniGameController` zero-hardcode + `EN_ONLY`, `JsonFileProgressRepository` save/restore, `SqliteProgressRepository` (saat native tersedia), dan adapter `[Test]` untuk Unity Test Framework (`#if UNITY_INCLUDE_TESTS`).
- `Tests/PlayMode/EiraniaM2PlayModeTests.cs` *(baru)*: smoke test loading 7 scene, Parent Gate lock, 4 karakter, dan 3 mode bahasa di runtime Unity.

---

## 7. Urutan Implementasi

1. **Sinkronisasi Localization & Domain Pure C#:** Lengkapi key UI M2 pada `Localization/{id-ID,en-US}/UI.json` (paritas 100%), tambahkan `ILocalizationService`, `EiraniaSceneNames`, `Eirania.Localization` (`SimpleJson` + `JsonLocalizationService`), `002_add_last_streak_day.sql`, `GetAllProfiles()`, dan refaktor `LetterForestMiniGameController`. Verifikasi via `csc.exe` (M1 22/22 + M2 domain tests).
2. **Instalasi Unity Hub & Unity 6 LTS + Android:** Pasang `Unity.UnityHub`, cek rilis LTS stabil terbaru, pasang Unity 6 LTS + `android` (`android-sdk-ndk-tools`, `android-open-jdk`). Catat versi lengkap & status auth/lisensi.
3. **Bootstrap Unity Project URP Mobile:** Buat scaffold URP bersih (tanpa menimpa `Assets/_Eirania/`), gabungkan `Packages/` + `ProjectSettings/` + `Assets/Settings/`, dan sinkronkan `Resources/Localization/`.
4. **Implementasi Layer StorageUnity, UI, & App:** Tulis `StorageUnity`, `UI`, `App`, `AudioVoStub`, `GreyboxAvatarFactory`, serta seluruh 7 controller.
5. **Implementasi Editor Builder & Generate 7 Scene:** Tulis `EiraniaLocalizationSync`, `EiraniaProjectConfigurator`, `EiraniaM2SceneBuilder`; jalankan di Unity batchmode untuk kompilasi, konfigurasi Android, dan pembuatan 7 scene `.unity`.
6. **Implementasi Test Suite & Eksekusi QA 10-Poin:** Jalankan `tools/validate_m1.py` (regresi), `tools/validate_m2.py`, Unity batchmode compile, EditMode UTF, PlayMode UTF (jika lisensi/GPU mendukung), dan tulis `docs/04-audit-logs/PHASE_3_M2_QA_REPORT.md`.

---

## 8. Rencana QA 10-Poin (Status Jujur: `PASS` / `PARTIAL` / `BLOCKED` / `NOT TESTED`)

| # | Area Pengujian | Metode & Kriteria Lulus |
|---|---|---|
| 1 | Compile seluruh C# di Unity | Unity batchmode compile seluruh assembly (`0` compile error, tidak masuk Safe Mode) |
| 2 | Unity Test Framework | EditMode (`unity -runTests -testPlatform EditMode`) & PlayMode (`-testPlatform PlayMode`) XML hasil `failed="0"` |
| 3 | Seluruh 7 scene & transisi | 7 file `.unity` ada di `EditorBuildSettings` (`Bootstrap` index 0) + PlayMode smoke test transisi semua scene |
| 4 | Gameplay `W01` A–E | Uji `UpperLowerMatch`, `PhonicsSoundMatch`, `LetterObjectMatch`, hint 0->1->2 + fade, Effort Stars monoton, koleksi `COL_LF_A..E`, Celebration |
| 5 | Penyimpanan & pemulihan progress | Save profil/mastery/stars/collectibles/4 nama -> instansiasi ulang repo (simulasi restart) -> seluruh data utuh |
| 6 | Ketiga mode bahasa | Uji `BILINGUAL`, `ID_ONLY`, `EN_ONLY`, paritas key JSON, nol string hardcoded di controller, ganti bahasa tidak mereset progres |
| 7 | 4 karakter & custom naming | Uji `CHAR_MC_BOY_01..CHAR_MC_GIRL_02`, ubah 4 nama independen, validasi batas 16/emoji/HTML/URL/profanity, fallback 3 tingkat, ID internal tidak berubah |
| 8 | Parent Gate | `Settings` menolak akses langsung sebelum lulus; `MATH` (salah ditolak, benar lulus) & `HOLD_3S` (`<3000ms` ditolak, `>=3000ms` lulus); nol iklan/tautan eksternal |
| 9 | Resolusi & orientasi Android | Verifikasi konfigurasi Landscape AutoRotation, `CanvasScaler`, `SafeAreaFitter` pada 20:9 (`2400x1080`), 16:9 (`1920x1080`), & 4:3 (`2048x1536`) |
| 10 | Performa & memori | Pengukuran memory snapshot/log saat runtime PlayMode atau status `BLOCKED` jika GPU/lisensi menghalangi profiling interaktif |

---

## 9. Definition of Done (DoD) M2

- [ ] `PHASE_3_M2_EXECUTION_PLAN.md` tersedia dan akurat (`< 32 KB`).
- [ ] Unity Hub, Unity 6 LTS stabil, URP, Android Build Support, SDK/NDK, dan OpenJDK terpasang dan tercatat versinya (atau status hambatan didokumentasikan jika ada gate eksternal).
- [ ] Seluruh 7 scene terbangun, terdaftar di `EditorBuildSettings`, dan dapat dimainkan dari `Bootstrap` hingga `Celebration` serta `Settings`.
- [ ] Zero hardcoded gameplay string pada controller `W01` dan UI M2; seluruh teks berasal dari `Localization/{id-ID,en-US}/*.json`.
- [ ] 4 karakter V2 & custom naming independen tersimpan lokal dan pulih setelah restart; `FINAL_3D_MODELS = 0`.
- [ ] Laporan `docs/04-audit-logs/PHASE_3_M2_QA_REPORT.md` selesai dengan status jujur 10-poin QA & daftar bug.
- [ ] Tidak ada perubahan M2 yang di-commit atau di-push sebelum persetujuan pengguna.

---

## 10. Risiko Teknis & Mitigasi

| Risiko | Dampak | Mitigasi |
|---|---|---|
| **Unity Editor memerlukan sign-in / aktivasi lisensi Personal & persetujuan Software Terms** | Batchmode Unity compile/UTF (`QA #1–#3, #10`) tertahan sampai user login & setuju terms | Jangan hang/paksa; selesaikan seluruh instalasi + kode M2 + verifikasi `csc.exe`/SQLite/JSON, lalu minta user login & konfirmasi sekali |
| **GPU GT 610 (Fermi, driver 388.13, tanpa Vulkan)** | Viewport Editor interaktif / PlayMode dengan grafis bisa lambat atau gagal init Vulkan/DX12 | Paksa `-nographics` untuk batchmode compile/EditMode & `-force-d3d11` untuk launch interaktif; target runtime tetap Android (URP Mobile) |
| **Native `sqlite3` binary di Editor Windows / Android ARM64** | `DllImport("sqlite3")` gagal jika `.dll`/`.so` belum ada di `Plugins/` | `SqliteProgressRepository` + `ProgressRepositoryFactory` mendeteksi ketersediaan runtime, fallback ke `JsonFileProgressRepository`, dan diuji langsung terhadap `sqlite3.dll` Windows 3.45.1 |
| **UAC / elevasi saat instalasi Unity Hub & Unity 6 LTS** | Installer bisa menunggu prompt administrator di Windows | Jalankan `winget` / Unity Hub CLI dengan parameter non-interaktif; jika terblokir UAC, laporkan segera agar user menyetujui prompt |
| **Ukuran download & waktu instalasi (~10–15 GB)** | Menunggu jaringan beberapa menit | Jalankan instalasi Unity di background sambil mengerjakan kode M2 independen (Localization, Storage, UI, App, SceneBuilder) secara paralel |
