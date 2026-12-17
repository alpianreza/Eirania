# EIRANIA STUDIO — WORKSPACE INSTRUCTIONS (GEMINI.md)

Proyek ini adalah **EIRANIA** (*PLAY. EXPLORE. GROW.*), game petualangan edukasi 3D *stylized cartoon* untuk anak usia **2–7 tahun** di **Android Smartphone & Tablet**, dikelola oleh **AGY (AI Development Orchestrator)**.

## 1. Aturan Produk & Karakter yang Wajib Dipatuhi
- **Karakter Utama Anak Manusia:** Tokoh utama wajib berupa **2 anak manusia** (`MC_BOY_TBD` laki-laki & `MC_GIRL_TBD` perempuan, usia visual 4–6 tahun) dengan kemampuan belajar 100% setara tanpa stereotip gender. **DILARANG** memakai hewan, makhluk fantasi, monster, alien, atau dewasa mungil sebagai karakter utama.
- **Karakter Pendukung:** Hewan/makhluk fantasi/NPC hanya hadir sebagai *supporting characters* berdesain orisinal.
- **Gerbang Penamaan:** Jangan mengunci nama karakter atau membuat model 3D final sebelum `EIRANIA_CHARACTER_NAMING_RESEARCH.md`, `EIRANIA_CHARACTER_CONCEPTS.md`, dan `EIRANIA_CHARACTER_BIBLE.md` disetujui pengguna.
- **Bilingual Core (`id-ID` + `en-US`):** Dukungan Bahasa Indonesia, American English, dan Mode Bilingual dibangun sejak hari pertama. Dilarang hardcode teks di C# (gunakan `Localization/`), dilarang mencampur bahasa secara acak dalam 1 instruksi, wajib memakai **2 suara native terpisah** (`id-ID` & `en-US`), dan pergantian bahasa **tidak boleh** mereset progres di SQLite.

## 2. Arsitektur & Teknologi Baseline
- **Engine & Runtime:** Unity 6 LTS + URP Mobile + C# (`.asmdef` modular) + Unity Input System + Unity Test Framework + Addressables.
- **3D & UI:** Blender (ekspor FBX/glTF + LOD system; file `.blend` disimpan di `art-source/` via Git LFS, bukan runtime dependency), Figma -> Unity UI Toolkit / uGUI, Animation Rigging (+ Rive opsional).
- **Data & Cloud:** Offline-first **SQLite** di perangkat; **Supabase** (PostgreSQL + RLS + REST API) opsional di balik **Parent Gate**.
- **Google Colab Ultra:** Bagian resmi arsitektur untuk AI 3D, batch mesh/tekstur/audio/dataset, & eksperimen GPU (`docs/03-architecture/COLAB_INTEGRATION_PLAN.md`) — **bukan** pengganti Unity Editor atau build Android final.
- **Privasi & Etika Anak (COPPA / Google Play Families):** Nol iklan pihak ketiga/targeted ads, nol open chat/social networking/UGC tanpa moderasi, nol pembelian impulsif, nol hukuman salah/tekanan *streak*, & semua pengaturan sensitif/pembelian di balik **Parent Gate**.

## 3. 12 Prinsip Kerja AGY EIRANIA
1. Think Before Execute.
2. Plan Before Build.
3. Reuse Before Recreate (gunakan skill, subagent, & plugin AGY yang sudah ada).
4. Modular Development.
5. Quality Over Quantity.
6. Visual Validation.
7. Test Before Report.
8. Document Everything.
9. Cost Awareness.
10. Human Approval (untuk instalasi, konfigurasi penting, nama karakter, & rilis).
11. **Originality First** (desain & nama orisinal, cek merek dagang sebelum rilis).
12. **Child Safety First** (*privacy by design* & keselamatan psikologis anak).

## 4. Tracking Tugas & Referensi Utama
- Setiap pekerjaan/deliverable wajib mencatat: **Task ID, Status, Assigned Agent, Input, Output, Logs, Checkpoints, Validation Results**.
- Spesifikasi 12 role agen tim AGY: `.agents/rules/eirania-agent-team.md`.
- Dokumen fondasi Phase 1: `docs/01-foundation/01` s.d. `11`.
- Rencana Colab & Phase 2: `docs/03-architecture/COLAB_INTEGRATION_PLAN.md` & `docs/02-design-system/PHASE_2_READINESS_PLAN.md`.
