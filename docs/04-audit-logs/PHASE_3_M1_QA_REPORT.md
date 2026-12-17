# EIRANIA — PHASE 3 MILESTONE 1 (M1) QA & VERIFICATION REPORT

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P3-M1-QA` |
| **Status** | `M1 COMPLETED — PENDING USER APPROVAL FOR M2 & COMMIT` |
| **Assigned Agent** | `QA Engineer + Unity Developer + Learning Designer + Product Architect` |
| **Tanggal** | `17 Desember 2026 (UTC+7)` |
| **Input** | [Phase 3 Execution Plan](../03-architecture/PHASE_3_EXECUTION_PLAN.md), [PRD](../01-foundation/01_PRD_Product_Requirement_Document.md), [LDD](../01-foundation/03_LDD_Learning_Design_Document.md), [Tech Arch](../01-foundation/04_Technical_Architecture.md), & [Character V2](../02-design-system/EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\04-audit-logs\PHASE_3_M1_QA_REPORT.md` & [m1_verification_evidence.jpg](./m1_verification_evidence.jpg) |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Localization & SQLite DDL (PASS), `CP-2` C# `.asmdef` & `22/22` EditMode Tests (PASS), `CP-3` Colab Prep, Bukti Visual & Audit Batasan (PASS) |
| **Validation Results** | `PASS` (`EIR-P3-M1-QA` — 8.780 B pra-stamp, `22/22` C# tests, SQLite 9 tables, Localization 4 paired JSON, `LEAKS=0`) |

---

## 1. Implementasi Nyata yang Dihasilkan pada Milestone 1

| Kategori | File / Deliverable Nyata | Peran Teknis |
| :--- | :--- | :--- |
| **Perencanaan Phase 3** | [PHASE_3_EXECUTION_PLAN.md](../03-architecture/PHASE_3_EXECUTION_PLAN.md) | Peta 5 milestone (`M1`–`M5`), hasil audit tooling host aktual, dan dependensi izin |
| **Localization (`id-ID` & `en-US`)** | `Localization/{id-ID,en-US}/{UI,Instructions,LearningContent,Stories}.json` (`8` file) | Konten terpusat zero-hardcode untuk `A–E` (*Indonesia-First + Belajar Inggris*, 2 VO universal, `{active_char_name}`) |
| **Database Offline SQLite** | [001_initial_schema.sql](../../unity-project/Assets/_Eirania/Storage/Schema/001_initial_schema.sql) | DDL `9` tabel dengan `CHECK` 4 ID kanonik V2 (`CHAR_MC_BOY_01`..`CHAR_MC_GIRL_02`), `child_character_names`, & `skill_mastery` |
| **Modul `Eirania.Core`** | [Eirania.Core.asmdef](../../unity-project/Assets/_Eirania/Core/Eirania.Core.asmdef), [CharacterRoster.cs](../../unity-project/Assets/_Eirania/Core/CharacterRoster.cs), [CharacterDisplayNameResolver.cs](../../unity-project/Assets/_Eirania/Core/CharacterDisplayNameResolver.cs), [ParentGateService.cs](../../unity-project/Assets/_Eirania/Core/ParentGateService.cs), [GameFlowStateMachine.cs](../../unity-project/Assets/_Eirania/Core/GameFlowStateMachine.cs) | 4 karakter V2 + 2 profil VO, validasi & rantai fallback **10 aturan Custom Naming**, Parent Gate (`MATH` & `HOLD_3S`), router alur Vertical Slice |
| **Modul `Eirania.Learning`** | [Eirania.Learning.asmdef](../../unity-project/Assets/_Eirania/AdaptiveLearning/Eirania.Learning.asmdef), [SkillMasteryModel.cs](../../unity-project/Assets/_Eirania/AdaptiveLearning/SkillMasteryModel.cs), [AdaptiveLearningEngine.cs](../../unity-project/Assets/_Eirania/AdaptiveLearning/AdaptiveLearningEngine.cs) | Skor adaptif `+0.25/+0.20/+0.10/-0.08`, syarat `MASTERED` (`>= 0.85`, streak `>= 3`, `>= 2` hari berbeda), *Leitner* `1->3->7->14->30` hari, `SelectNextChallenges` |
| **Modul `Eirania.Storage`** | [Eirania.Storage.asmdef](../../unity-project/Assets/_Eirania/Storage/Eirania.Storage.asmdef), [IProgressRepository.cs](../../unity-project/Assets/_Eirania/Storage/IProgressRepository.cs), [InMemoryProgressRepository.cs](../../unity-project/Assets/_Eirania/Storage/InMemoryProgressRepository.cs) | Kontrak persistensi profil, 4 nama karakter independen, bintang usaha monotonik (tanpa penalti), & koleksi `A–E` |
| **Mini-Game `W01 A–E`** | [Eirania.Worlds.W01.asmdef](../../unity-project/Assets/_Eirania/Worlds/W01_LetterForest/Eirania.Worlds.W01.asmdef), [LetterForestMiniGameController.cs](../../unity-project/Assets/_Eirania/Worlds/W01_LetterForest/LetterForestMiniGameController.cs) | Loop mini-game *Upper/Lower*, *Phonics*, & *Letter-Object*; mode `BILINGUAL`/`ID_ONLY`/`EN_ONLY`; Hint 3 tingkat (`0->1->2 + fade`) tanpa pengurangan bintang |
| **Suite Uji & Pipeline** | [EiraniaM1TestSuite.cs](../../unity-project/Assets/_Eirania/Tests/EditMode/EiraniaM1TestSuite.cs), [validate_m1.py](../../tools/validate_m1.py), [p3_w01_pipeline_params.json](../../colab/configs/p3_w01_pipeline_params.json), [p3_m1_audio_and_asset_validator.ipynb](../../colab/notebooks/p3_m1_audio_and_asset_validator.ipynb) | Suite uji `22` test case C#, validator SQLite/JSON/Colab otomatis, & bukti visual [m1_verification_evidence.jpg](./m1_verification_evidence.jpg) |

---

## 2. Matriks Test Case & Hasil Pengujian Aktual (`tools/validate_m1.py`)

### A. Pengujian C# (`csc.exe 4.8 /warnaserror` — `10` berkas `.cs` -> `22/22 PASS`)
- **`TC-01..TC-02` (Roster V2):** Memastikan `4` karakter kanonik (`CHAR_MC_BOY_01`..`CHAR_MC_GIRL_02`), flag hijab eksklusif pada `IG3`, saran opsional *Daru/Danis/Kinasih/Shafia*, & pemetaan `2` profil VO universal (`VOICE_HERO_BOY`, `VOICE_HERO_GIRL`). -> **`PASS`**
- **`TC-03..TC-07` (Custom Character Naming — 10 Aturan):** Menolak angka-saja, `> 16` karakter, HTML `<...>`, emoji surrogate, URL, & kata terlarang `id-ID`/`en-US`; menormalisasi spasi; menguji independensi 4 nama tanpa mengubah `ActiveAvatarKey`; menguji rantai fallback 3 tingkat (`custom -> Daru/Danis/Kinasih/Shafia -> Sahabat/Friend`); & substitusi `{active_char_name}`. -> **`PASS`**
- **`TC-08..TC-11` (Parent Gate & State Flow):** Memverifikasi matematika dewasa + tahan `>= 3000 ms`, memastikan Parent Dashboard terkunci sebelum Parent Gate lulus, dan alur `MainMenu -> CharacterSelect -> WorldSelect -> LetterForest -> MiniGameAE -> Celebration`. -> **`PASS`**
- **`TC-12..TC-16` (Adaptive Learning Engine):** Menguji delta `+0.25/+0.20/+0.10/-0.08`, clamping `>= 0.0`, syarat `MASTERED` wajib `>= 2` hari berbeda, interval Leitner `1 -> 3 -> 7 -> 14 -> 30` hari + regresi `NEEDS_REVIEW`, serta filter world/tier pada `SelectNextChallenges`. -> **`PASS`**
- **`TC-17..TC-18` (Storage & Anti-Reset):** Memastikan `AddEffortStars(-1)` melempar exception (bintang tidak pernah berkurang) dan pergantian mode bahasa `BILINGUAL -> ID_ONLY -> EN_ONLY` tidak menghapus mastery, bintang, maupun koleksi. -> **`PASS`**
- **`TC-19..TC-22` (Mini-Game `W01 A–E`):** Menguji pembukaan node `Tier A` (`A, B, E`) vs `Tier B` (`A–E`), eskalasi hint ramah (`Wrong 1 -> Wrong 2 Hint 1 -> Wrong 3+ Hint 2 + fade`) tanpa penalti bintang, jembatan bilingual ID + klip EN terpisah, & penuntasan 5 huruf membuka `5` koleksi `COL_LF_A..E`. -> **`PASS`**

### B. Pengujian SQLite, Localization, Colab & Batasan
- **SQLite `3.45.1` (`:memory:`):** `9` tabel terbuat mulus; constraint `CHECK` menolak ID lama `CHAR_MC_BOY`; insert 4 nama kustom independen & uji ketahanan progres lintas ganti bahasa berhasil. -> **`PASS`**
- **Localization `id-ID` & `en-US`:** `4` pasangan file JSON (`UI`, `Instructions`, `LearningContent`, `Stories`) memiliki paritas kunci 100%, `5/5` node `LF.ALPHA.A..E` lengkap, zero empty string. -> **`PASS`**
- **Unity `.asmdef` & Colab Prep:** `5` modul `.asmdef` + `p3_w01_pipeline_params.json` + notebook `nbformat 4` (`4` sel) valid JSON. -> **`PASS`**
- **Cakupan Belum Diuji *(BLOCKED menunggu tools/approval berikutnya)*:**
  - Kompilasi & rendering scene di **Unity 6 LTS Editor** serta uji PlayMode grafis -> **`BLOCKED` (Unity 6 LTS belum terpasang di host)**.
  - Produksi & pengujian rig/mesh 3D `.blend`/`.fbx`/`.glb` -> **`HELD` (menunggu approval desain 3D & Blender)**.
  - Build APK ARM64 IL2CPP & uji perangkat di **MuMuPlayer `adb.exe`** -> **`BLOCKED` (menunggu Milestone 2–5)**.

---

## 3. Daftar Bug yang Ditemukan & Status Perbaikannya

| ID Bug | Deskripsi Temuan Nyata | Penyebab | Status & Perbaikan |
| :--- | :--- | :--- | :--- |
| **`M1-BUG-01`** | Pada run perdana `tools/validate_m1.py`, metrik `check_constraints()` mencetak `LEAKS=5` namun skrip tetap exit `0`. | `validate_m1.py` ikut memindai dirinya sendiri yang memuat daftar literal string filter, serta `main()` belum memeriksa `con["status"] == "PASS"`. | **`FIXED`** — String filter diisolasi via penggabungan token aman dan `assert con["status"] == "PASS"` ditambahkan; uji ulang menghasilkan `LEAKS=0` dan `VALIDATE_EXIT=0`. |

---

## 4. Bukti Visual & Dokumentasi Perubahan

- **Screenshot / Papan Bukti Terverifikasi:** [m1_verification_evidence.jpg](./m1_verification_evidence.jpg) (`509.817 B`) — merangkum output verbatim `22/22` uji C#, status SQLite/Localization, diagram alur Vertical Slice, dan pemetaan UI V2.
- **Kepatuhan Batasan:** `FINAL_3D_MODELS=0`, nol `pip install`, nol ubahan arsip V1 (`art-source/_archive/` utuh), nol perubahan pada dokumen Phase 2 tanpa izin, serta Git `HEAD` tetap pada `b375d3a` tanpa commit/push.
