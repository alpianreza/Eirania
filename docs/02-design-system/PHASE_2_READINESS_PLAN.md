# EIRANIA — PHASE 2 READINESS PLAN (DESIGN SYSTEM)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-000` |
| **Status** | `READY FOR APPROVAL (Gate 2 Entry)` |
| **Assigned Agent** | `AGY Director & Character Designer` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Master Project Initialization (Bagian 6–8, 16, 18), Bilingual System, & Phase 1 Docs |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\PHASE_2_READINESS_PLAN.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Gate Masuk (OK), `CP-2` Daftar Deliverable Wajib (OK), `CP-3` Gerbang Stop Sebelum 3D Final (OK) |
| **Validation Results** | PASS — 3.915 bytes pra-finalisasi, 44 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Change & Decision Report](../../EIRANIA_CHANGE_AND_DECISION_REPORT.md) | [Visual Direction](../01-foundation/05_Visual_Direction_Document.md) | [Brand Identity](../01-foundation/06_Brand_Identity_Document.md)

---

## 1. Syarat Masuk Phase 2 (*Entry Gate*)

Phase 2 **belum dijalankan otomatis** sebelum pengguna menyetujui:
1. Laporan rekonsiliasi Phase 1 (`EIRANIA_CHANGE_AND_DECISION_REPORT.md`).
2. Persetujuan memulai riset penamaan & desain **2 karakter utama anak manusia** (`MC_BOY_TBD` & `MC_GIRL_TBD`) serta *supporting characters*.
3. *(Opsional paralel)* Persetujuan `git commit` awal & pemasangan paket Python `.venv` / plugin Figma & Google Drive.

---

## 2. Urutan Eksekusi & Daftar Deliverable Phase 2

| Urutan | Deliverable File | Agent Penanggung Jawab | Kriteria Wajib (Master Init) |
| :---: | :--- | :--- | :--- |
| **2.1** | `docs/02-design-system/EIRANIA_CHARACTER_NAMING_RESEARCH.md` | **Character Designer** | Minimal **15 kandidat nama anak laki-laki** & **15 kandidat nama anak perempuan** (maks. 3 suku kata, mudah diucapkan anak, unik internasional). Cek 9 sumber: Google Search, Play Store, App Store, YouTube, DJKI Indonesia, WIPO Global Brand, animasi, game, merchandise + variasi ejaan/fonetik. **Dilarang** mengklaim bebas merek hanya dari Google. |
| **2.2** | `docs/02-design-system/EIRANIA_CHARACTER_CONCEPTS.md` | **Character Designer & Art Director** | Konsep visual 2 anak manusia (usia visual 4–6 tahun, siluet ikonik, *modern adventure outfit*, aksesori, identitas warna tanpa stereotip gender, kemampuan setara) + konsep *supporting characters* orisinal 6 dunia (dilengkapi konsep 2D *Nano Banana*). |
| **2.3** | **GERBANG PERSETUJUAN USER (Mandatory Stop)** | **AGY Director -> User** | **WAJIB berhenti dan meminta persetujuan pengguna atas nama & konsep sebelum menyusun Bible final atau membuat model 3D final apa pun.** |
| **2.4** | `docs/02-design-system/EIRANIA_CHARACTER_BIBLE.md` + Reference Sheets | **Character Designer & Art Director** | Termasuk *Front View, Side View, Back View, Expression Sheet, Outfit Design, Color Palette, Character Proportion Guide*, serta profil suara dual-native (`id-ID` & `en-US`). |
| **2.5** | `docs/02-design-system/ENVIRONMENT_BIBLE.md` | **Art Director** | Panduan visual, landmark, & ambient life untuk 6 dunia (`W01`–`W06`). |
| **2.6** | `docs/02-design-system/COLOR_SYSTEM.md` & `UI_DESIGN_SYSTEM.md` | **Art Director** | Token warna final, `assets/design-tokens.json`, tipografi *single-storey* `a`/`g` berlisensi aman, komponen UI anak (`56–96 dp`) & Parent Dashboard, layout bilingual (`id-ID` & `en-US`), **Figma** spec. |
| **2.7** | `docs/02-design-system/ANIMATION_GUIDE.md` & `ASSET_SPECIFICATION.md` | **Animator & 3D Artist** | 10+ state animasi minimum, aturan *lip-sync* bilingual, budget poligon (`6k–10k tris` + LOD), ASTC, & konvensi ekspor Blender -> Unity. |

---

## 3. Aturan Keras Phase 2
- **DILARANG** membuat model 3D final sebelum nama karakter dan `EIRANIA_CHARACTER_BIBLE.md` disetujui oleh pengguna.
- **DILARANG** mengganti tokoh utama dari 2 anak manusia menjadi hewan/makhluk fantasi.
