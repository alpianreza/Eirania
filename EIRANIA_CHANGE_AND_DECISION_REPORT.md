# EIRANIA STUDIO — CHANGE & DECISION REPORT

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-REC-001` |
| **Status** | `READY FOR USER APPROVAL` |
| **Assigned Agent** | `AGY Director (Orchestrator)` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Master Project Initialization (Bagian 1–18), Bilingual System Spec (Bagian 1–11), & Audit Awal |
| **Output** | `c:\Users\REZA\Documents\Eirania\EIRANIA_CHANGE_AND_DECISION_REPORT.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Rekonsiliasi Dokumen 01–06 & Audit (OK), `CP-2` Pembuatan Dokumen 07–11 & Colab Plan (OK), `CP-3` Bootstrap Lokal Phase 0.5 & Phase 2 Plan (OK) |
| **Validation Results** | PASS — 10.024 bytes pra-finalisasi, 85 baris, < 32 KB, 0 kebocoran sensitif. |

---

## 1. Ringkasan Eksekutif Perubahan

Laporan ini mendokumentasikan sinkronisasi menyeluruh antara draf awal Phase 1 dengan instruksi **`MASTER PROJECT INITIALIZATION`** serta **`EIRANIA — BILINGUAL MULTILINGUAL SYSTEM (id-ID + en-US)`**, sekaligus menyelesaikan **Phase 0.5 — Workspace Bootstrap** secara lokal dan aman tanpa menghapus file lama maupun mengubah konfigurasi global sistem.

### 5 Perubahan Arsitektural Terbesar
1. **Pergeseran Tokoh Utama ke Dua Anak Manusia:** Seluruh referensi karakter utama hewan dari brief awal resmi **didepresiasi** dan diganti menjadi **2 karakter utama anak manusia (`MC_BOY_TBD` & `MC_GIRL_TBD`, usia visual 4–6 tahun, kemampuan belajar setara)** yang dapat menjelajahi seluruh 6 dunia. Karakter hewan/fantasi/NPC kini hanya berstatus **Supporting Characters** orisinal per dunia.
2. **Bilingual Core (`id-ID` + `en-US`) Sejak Awal:** Dihapusnya asumsi *"Indonesia dulu, English belakangan"*. Kini 3 mode (`Indonesian`, `English`, `Bilingual`), lokalisasi JSON terpusat (`Localization/`), suara penutur asli terpisah, subtitle + demo visual, dan kunci komposit `(child_id, skill_id, locale)` di SQLite menjadi inti desain hari pertama.
3. **Integrasi Resmi Google Colab Ultra + Google Drive:** Ditambahkan dokumen khusus [COLAB_INTEGRATION_PLAN.md](./docs/03-architecture/COLAB_INTEGRATION_PLAN.md) yang mengaudit kesiapan Colab/Drive secara nyata, mendefinisikan 10 beban kerja cloud, jembatan 8 kapabilitas AGY–Colab, serta menegaskan Colab bukan pengganti Unity Editor.
4. **Ekspansi Tim Agen & Prinsip Kerja:** Tim diperluas dari 10 menjadi **12 role** (+**Character Designer** & **Colab Engineer**) dalam [eirania-agent-team.md](./.agents/rules/eirania-agent-team.md), dan prinsip kerja menjadi **12 prinsip** (+**11. Originality First** & **12. Child Safety First**) dalam [GEMINI.md](./GEMINI.md).
5. **Penyelarasan Teknis & Kurikulum:** Menambahkan `Unity Input System`, `Unity Test Framework`, `LOD system`, `Animation Rigging`, `Unity UI Toolkit atau uGUI`, trait merek ke-8 (**Trustworthy**), ekosistem IP, `Vocabulary` (W1), serta 5 aktivitas eksplisit tiap dunia.

---

## 2. Tabel Depresiasi Konsep Karakter Lama

Untuk memenuhi instruksi Bagian 18 (*"Pastikan tidak ada referensi karakter Kiko, Bubu, Lala, dan Momo yang masih dianggap sebagai karakter final"*), nama-nama dari konsep awal berikut **telah dihapus bersih dari seluruh dokumen fondasi dan audit**:

| Konsep Lama (Dihapus / Didepresiasi) | Status Baru | Pengganti Resmi Saat Ini |
| :--- | :---: | :--- |
| **Kiko** (Kelinci — *Letter Forest*) | `DEPRECATED` | Main Character dipilih pemain (`MC_BOY_TBD` / `MC_GIRL_TBD`); `W01` punya *Supporting Character* hutan orisinal (`TBC Phase 2`). |
| **Bubu** (Panda — *Number Island*) | `DEPRECATED` | Main Character sama; `W02` punya *Supporting Character* pulau orisinal (`TBC Phase 2`). |
| **Lala** (Gajah — *Color Village*) | `DEPRECATED` | Main Character sama; `W03` punya *Supporting Character* desa orisinal (`TBC Phase 2`). |
| **Momo** (Beruang — *Puzzle Mountain*) | `DEPRECATED` | Main Character sama; `W05` & `W04` punya *Supporting Character* orisinal masing-masing (`TBC Phase 2`). |

---

## 3. Matriks Dokumen yang Direkonsiliasi & Dibuat Baru

| File | Task ID | Status | Ringkasan Cakupan |
| :--- | :---: | :---: | :--- |
| [EIRANIA_STUDIO_INITIAL_AUDIT.md](./EIRANIA_STUDIO_INITIAL_AUDIT.md) | `EIR-P0-001` | `COMPLETED` (Rev 1.2) | Audit AGY, hardware/GT 610, Google AI Ultra, 12 role, + audit Colab & Drive. |
| [01_PRD_Product_Requirement_Document.md](./docs/01-foundation/01_PRD_Product_Requirement_Document.md) | `EIR-P1-001` | `DRAFT` (Rev 1.1) | Visi IP, 2 anak manusia, Bilingual Core `id-ID`+`en-US`, zero-ads, anti-impulsive purchase. |
| [02_GDD_Game_Design_Document.md](./docs/01-foundation/02_GDD_Game_Design_Document.md) | `EIR-P1-002` | `DRAFT` (Rev 1.1) | Core loop, 5 aktivitas/dunia, 3 mode bilingual, Vertical Slice `MC_BOY`+`MC_GIRL` di `W01` (`A–E`). |
| [03_LDD_Learning_Design_Document.md](./docs/01-foundation/03_LDD_Learning_Design_Document.md) | `EIR-P1-003` | `DRAFT` (Rev 1.1) | Fokus usia Master Init, progresi ID & EN terpisah, adaptive mastery per `locale`. |
| [04_Technical_Architecture.md](./docs/01-foundation/04_Technical_Architecture.md) | `EIR-P1-004` | `DRAFT` (Rev 1.1) | Unity 6 LTS, Input System, Test Framework, LOD, Animation Rigging, SQLite `locale`, Colab/CI. |
| [05_Visual_Direction_Document.md](./docs/01-foundation/05_Visual_Direction_Document.md) | `EIR-P1-005` | `DRAFT` (Rev 1.1) | Panduan karakter anak manusia usia 4–6 tahun, supporting chars, LOD, & visual clarity. |
| [06_Brand_Identity_Document.md](./docs/01-foundation/06_Brand_Identity_Document.md) | `EIR-P1-006` | `DRAFT` (Rev 1.1) | 8 kepribadian (`+Trustworthy`), ekosistem IP, dual-voice ID/EN, & pra-komersial. |
| [07_BILINGUAL_LANGUAGE_ARCHITECTURE.md](./docs/01-foundation/07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | `EIR-P1-007` | `DRAFT` (Baru) | 3 mode belajar, `Localization/{id-ID,en-US}/*.json`, kontrak `VOCAB_001`, 10-poin QA Bilingual. |
| [08_INDONESIAN_CURRICULUM.md](./docs/01-foundation/08_INDONESIAN_CURRICULUM.md) | `EIR-P1-008` | `DRAFT` (Baru) | Kurikulum asli `id-ID` lintas 3 usia & 6 dunia + Vertical Slice `A–E`. |
| [09_ENGLISH_CURRICULUM.md](./docs/01-foundation/09_ENGLISH_CURRICULUM.md) | `EIR-P1-009` | `DRAFT` (Baru) | Kurikulum `en-US` independen + guardrail tidak memaksa baca EN sebelum L1 siap. |
| [10_BILINGUAL_CONTENT_GUIDELINES.md](./docs/01-foundation/10_BILINGUAL_CONTENT_GUIDELINES.md) | `EIR-P1-010` | `DRAFT` (Baru) | Aturan anti *random code-mixing*, transisi terstruktur, panduan usia, Do/Don't. |
| [11_AUDIO_AND_VOICE_DIRECTION.md](./docs/01-foundation/11_AUDIO_AND_VOICE_DIRECTION.md) | `EIR-P1-011` | `DRAFT` (Baru) | Aturan 2 suara native terpisah (`id-ID` vs `en-US`), profil vokal konsisten, mixing `-16 LUFS`. |
| [COLAB_INTEGRATION_PLAN.md](./docs/03-architecture/COLAB_INTEGRATION_PLAN.md) | `EIR-P0.5-002` | `DRAFT` (Baru) | Audit CLI/Drive/Marketplace Colab + jembatan 8 kapabilitas + tata kelola CCU/keamanan. |
| [PHASE_2_READINESS_PLAN.md](./docs/02-design-system/PHASE_2_READINESS_PLAN.md) | `EIR-P2-000` | `READY` (Baru) | Peta deliverable Phase 2 + gerbang stop wajib sebelum 3D final. |

---

## 4. Ringkasan Phase 0.5 — Workspace Bootstrap (Selesai Secara Lokal & Aman)

Struktur lokal yang sudah disiapkan di `c:\Users\REZA\Documents\Eirania\` (tanpa menyentuh konfigurasi global, tanpa `pip install`, dan tanpa `git commit`):
- **Version Control:** `git init -b main`, `git lfs install --local`, [`.gitignore`](./.gitignore) (Unity/Blender/`.venv`/secrets), [`.gitattributes`](./.gitattributes) (LFS biner).
- **Memori & Agent AGY:** [`GEMINI.md`](./GEMINI.md) (aturan permanen workspace) & [`.agents/rules/eirania-agent-team.md`](./.agents/rules/eirania-agent-team.md) (12 role × 8 atribut).
- **Struktur Folder Modular:** `docs/{01-foundation,02-design-system,03-architecture,04-audit-logs}`, `art-source/`, `audio-source/`, `colab/{notebooks,configs}`, `tools/`, `backend/`, `unity-project/`, `Localization/{id-ID,en-US}/`.
- **Python Environment Lokal:** Virtual environment `.venv` dibuat menggunakan **Python 3.11.9** yang sudah terpasang, bersama daftar paket di [`tools/requirements.txt`](./tools/requirements.txt) (belum diinstal).

---

## 5. Daftar Keputusan & Persetujuan Pengguna (*Pending User Approvals*)

Sesuai prinsip *Human Approval* dan *Originality First*, mohon konfirmasi keputusan berikut sebelum AGY melanjutkan:

1. **Mulai Phase 2 (Riset Penamaan & Konsep Karakter):** Apakah AGY disetujui memulai Phase 2 langkah 2.1–2.2 untuk menyusun `EIRANIA_CHARACTER_NAMING_RESEARCH.md` (15+ kandidat nama anak laki-laki & 15+ perempuan + audit 9 sumber merek/toko aplikasi) dan `EIRANIA_CHARACTER_CONCEPTS.md`? *(Tidak ada model 3D final yang dibuat sebelum nama & konsep Anda setujui.)*
2. **Instalasi Paket Python `.venv`:** Apakah diizinkan menjalankan `.venv\Scripts\pip.exe install -r tools\requirements.txt` (untuk `nbformat`, `papermill`, `google-api-python-client`, `gdown`, `pillow`, `pydub`, `trimesh`, `google-genai`, `jsonschema`, `pytest`)?
3. **Commit Git Pertama & Remote GitHub:** Apakah Anda ingin saya melakukan `git add` + `git commit` awal atas seluruh dokumen fondasi & konfigurasi Phase 0.5 ini (dan apakah akan dihubungkan ke repository GitHub baru)?
4. **Plugin Marketplace & Software Tahap Berikutnya:**
   - **Plugin Google Drive (`antigravity-plugins-official/plugin/gdrive`) sudah terpasang & terhubung** (kuota `30720.0 GB` / 30 TB dan folder `Colab Notebooks` terverifikasi aktif). Tambahkan plugin lain sesuai kesiapan (`unity`, `figma`, `supabase`, `android-cli-plugin`, `gemini-api`).
   - Persetujuan instalasi `gh` CLI (dan nanti di Phase 3: Unity Hub + Unity 6 LTS + Android Build Support, serta Blender).
5. **Strategi Hardware GUI Phase 3:** Konfirmasi apakah tetap memakai kombinasi **Colab Ultra + GitHub Actions** saja sambil menyiapkan GPU bekas ringan (GTX 1050 Ti / 1650) atau cloud Windows VM untuk Unity Editor & Blender GUI di Phase 3.
6. **Keamanan AGY & Package ID:** Konfirmasi kapan ingin menurunkan preset AGY dari `TURBO` sebelum Phase 3/key management, serta nama studio/penerbit untuk Android Package ID (`com.<studio>.eirania`).
