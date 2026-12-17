# EIRANIA — PHASE 3 EXECUTION PLAN (`W01_LETTER_FOREST` VERTICAL SLICE)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P3-PLAN` |
| **Status** | `ACTIVE — MILESTONE 1 IN PROGRESS` |
| **Assigned Agent** | `AGY Director + Product Architect + Unity Developer + Learning Designer + QA Engineer` |
| **Tanggal** | `17 Desember 2026 (UTC+7)` |
| **Input** | [PRD](../01-foundation/01_PRD_Product_Requirement_Document.md), [GDD](../01-foundation/02_GDD_Game_Design_Document.md), [LDD](../01-foundation/03_LDD_Learning_Design_Document.md), [Tech Arch](../01-foundation/04_Technical_Architecture.md), [Character V2](../02-design-system/EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md), [Environment Bible](../02-design-system/ENVIRONMENT_BIBLE.md), [Color System](../02-design-system/COLOR_SYSTEM.md), [UI System](../02-design-system/UI_DESIGN_SYSTEM.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\03-architecture\PHASE_3_EXECUTION_PLAN.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Audit Tooling Host Aktual (DONE), `CP-2` Peta Dependensi & 5 Milestone (DONE), `CP-3` Eksekusi Langsung Milestone 1 + QA (IN PROGRESS) |
| **Validation Results** | `PASS` (Rencana terkalibrasi terhadap kondisi tool aktual host) |

---

## 1. Sasaran Vertical Slice Phase 3

Membangun prototipe **Vertical Slice yang benar-benar dapat dimainkan dan diuji** untuk dunia **`W01_LETTER_FOREST`** dengan cakupan:
- **Alur Layar Lengkap:** `MainMenu` -> `CharacterSelect` (4 pilihan karakter V2 Indonesia) -> `WorldSelect` -> `W01_LetterForest` -> **Mini-Game Huruf `A–E`** -> `Celebration / Effort Stars` -> `ParentGate` (`MATH` / `HOLD_3S`) -> `ParentDashboard`.
- **Kurikulum `A–E`:** Pengenalan huruf besar & kecil (`A/a`–`E/e`), bunyi fonik (`id-ID` utama + `en-US` terstruktur), pencocokan huruf ke objek, adaptivitas deterministik (`mastery_score`, `Leitner 1->3->7->14->30`), & penyimpanan progres offline SQLite.
- **4 Karakter V2 & Custom Naming:** `CHAR_MC_BOY_01` (`IB1`), `CHAR_MC_BOY_02` (`IB3`), `CHAR_MC_GIRL_01` (`IG1` kuncir kuda), `CHAR_MC_GIRL_02` (`IG3` berhijab *bergo*), saran opsional *Daru/Danis/Kinasih/Shafia* via Parent Dashboard, *fallback* `"Sahabat"`/`"Friend"`, serta **2 profil VO universal offline** (`VOICE_HERO_BOY` & `VOICE_HERO_GIRL`).
- **Gerbang Produksi 3D:** **Tidak membuat model 3D final (`.blend`/`.fbx`/`.glb`)** sebelum desain karakter disetujui user untuk produksi 3D; persiapan `.asmdef`, skema, rig spec, dan pipeline tetap berjalan.

---

## 2. Hasil Probe Integrasi Alat & Lingkungan Host Aktual

| Komponen Arsitektur | Hasil Inspeksi Host | Status | Kebutuhan / Catatan |
| :--- | :--- | :---: | :--- |
| **Git & GitHub** | `git` terpasang; branch `main` sinkron dgn `origin/main` pada `b375d3a` | `READY` | Gunakan untuk diff/verifikasi; commit/push hanya setelah izin user |
| **Google Colab Ultra + Drive** | Plugin `gdrive` (`30720 GB` / 30 TB) aktif; `COLAB_INTEGRATION_PLAN.md` tersedia | `READY` (Bridge) | Siapkan `.ipynb` & `colab/configs/`; jalankan via Drive/Colab UI saat GPU batch dibutuhkan |
| **C# Compiler (`.NET Framework 4.8`)** | `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` tersedia | `READY` (Domain C#) | Dipakai di M1 untuk kompilasi & menjalankan EditMode unit tests secara nyata |
| **Python & SQLite Lokal** | `.venv` Python `3.11.9` + `sqlite3 3.45.1` stdlib | `READY` | Validasi JSON, uji DDL SQLite nyata, & skrip QA otomatis |
| **Audio Pipeline (`FFmpeg`)** | `ffmpeg.exe` terpasang di WinGet Links | `READY` | Siap untuk normalisasi `-16 LUFS` / `-26 LUFS` VO & BGM di M4 |
| **Android Emulator & ADB** | `MuMuPlayer` bundled `adb.exe` ada di `C:\Program Files\Netease\MuMuPlayer\nx_main\adb.exe` | `PARTIAL` | Siap untuk M5 begitu Android SDK & build APK tersedia |
| **Unity 6 LTS & Unity Hub** | Tidak ditemukan di `PATH` maupun folder standar `C:\Program Files\Unity` | `MISSING` | **Memerlukan izin user** untuk instalasi Unity 6 LTS + Android Build Support sebelum M2 |
| **Blender** | Tidak ditemukan di `PATH` maupun `C:\Program Files\Blender Foundation` | `MISSING` | **Memerlukan izin user** & persetujuan produksi 3D sebelum M3 |

---

## 3. Rencana 5 Milestone & Urutan Dependensi

| Milestone | Ruang Lingkup Konkret | Dependensi & Gerbang Izin | Target Verifikasi / Bukti |
| :--- | :--- | :--- | :--- |
| **M1 — Fondasi Kode C#, Lokalisasi, SQLite & Colab Prep** *(Aktif Sekarang)* | 8 berkas `Localization/{id-ID,en-US}/*.json`, DDL `001_initial_schema.sql`, 5 modul `.asmdef` (`Core`, `Learning`, `Storage`, `Worlds.W01`, `Tests.EditMode`), `EiraniaM1TestSuite.cs`, `colab/configs/` & `.ipynb`, `tools/validate_m1.py` | **0 dependensi berbayar/eksternal** (memakai `csc.exe`, `Python`, `sqlite3` lokal) | Kompilasi `csc.exe` bersih + eksekusi nyata semua test case C#/SQLite/JSON + screenshot bukti + laporan `PHASE_3_M1_QA_REPORT.md` |
| **M2 — Bootstrap Unity 6 LTS URP & Greybox Playable** | Inisialisasi proyek `unity-project/` (Unity 6 LTS + URP Mobile + Input System + TMP + Addressables), binding `MonoBehaviour` UI/HUD, greybox `W01_LETTER_FOREST`, konektor SQLite C#, & scene `MainMenu`..`MiniGame A–E` | **Butuh izin user pasang Unity 6 LTS Editor** (+ Android Build Support) | Unity Batchmode / EditMode + PlayMode tests lulus + *Game View screencap* playable alur `A–E` |
| **M3 — Produksi Aset 3D, Shared Rig & Integrasi Colab** | *Shared rig* (`35–45 bone`), model `IB1/IB3/IG1/IG3` (`<= 10k tris`), prop `W01` + pohon/sungai *shader*, AO/turntable batch via Colab Ultra -> Blender -> Unity | **Butuh approval user untuk mulai produksi 3D final** & izin pasang Blender | `<= 60k–90k tris`, `<= 65 draw calls`, turntable check, 11 state animasi berjalan |
| **M4 — Audio Offline 2 Profil VO, Subtitle & Polish UI** | Normalisasi FFmpeg (`-16 LUFS` VO / `-26 LUFS` BGM), rekaman uji 2 profil VO `id-ID`/`en-US`, 18 blendshapes lip-sync, partikel perayaan & uji kontras | Memerlukan aset/konsep M2–M3 | Audit 10-poin QA Bilingual, 0 hardcoded text, 0 potongan teks di 20:9 & 4:3 |
| **M5 — Android ARM64 APK Build & Uji MuMuPlayer / ADB** | Build `.apk` ARM64 IL2CPP (`<= 150 MB` base), pasang via `adb.exe` ke MuMuPlayer/HP fisik, cek mode pesawat offline & profil FPS/memori | Android SDK/NDK terpasang bersama Unity Hub | `>= 30 FPS`, `<= 900 MB PSS`, `0` exception logcat, bukti `adb exec-out screencap` |
