# EIRANIA STUDIO — WORKSPACE INSTRUCTIONS (GEMINI.md)

Proyek ini adalah **EIRANIA** (*PLAY. EXPLORE. GROW.*), game petualangan edukasi 3D *stylized cartoon* untuk anak usia **2–7 tahun** di **Android Smartphone & Tablet**, dikelola oleh **AGY (AI Development Orchestrator)**.

## 1. Aturan Produk & Karakter yang Wajib Dipatuhi
- **Karakter Utama Anak Indonesia (4 Pilihan Setara):** Tokoh utama wajib berupa **4 anak manusia Indonesia** usia visual 4–6 tahun dengan tinggi setara (`1.00 m` / `1:2.8`), *shared base rig*, & kemampuan belajar 100% setara tanpa stereotip gender: **`CHAR_MC_BOY_01`** (`IB1` — adaptasi `B2`, goggles & rompi biru tenun), **`CHAR_MC_BOY_02`** (`IB3` — peci navy kasual & koko hijau meadow), **`CHAR_MC_GIRL_01`** (`IG1` — non-hijab **kuncir kuda satu** pita kuning Nusantara & jaket koral-berry), serta **`CHAR_MC_GIRL_02`** (`IG3` — **berhijab instan *bergo* kuning-mustard** & tunik teal). **DILARANG** memakai hewan, makhluk fantasi, monster, alien, atau dewasa mungil sebagai karakter utama.
- **Karakter Pendukung:** Hewan/makhluk fantasi/NPC hanya hadir sebagai *supporting characters* berdesain orisinal.
- **Custom Character Naming (10 Aturan Wajib — V2):** Acuan karakter V2 aktif adalah `docs/02-design-system/EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md` (`DRAFT`). Nama tampilan dikonfigurasi oleh orang tua: (1) **Daru** (`CHAR_MC_BOY_01`), **Danis** (`CHAR_MC_BOY_02`), **Kinasih** (`CHAR_MC_GIRL_01`), dan **Shafia** (`CHAR_MC_GIRL_02`) hanyalah *suggested name* opsional (saran V1 *Narelo/Talina* diarsipkan); (2) orang tua dapat memasukkan nama kustom saat onboarding; (3) nama dapat diubah kapan saja via **Parent Dashboard** di balik **Parent Gate**; (4) nama keempat karakter diatur secara independen; (5) nama tidak pernah mengubah internal ID (`CHAR_MC_BOY_01..CHAR_MC_GIRL_02`); (6) tersimpan lokal di SQLite (`child_character_names`) & sinkron online saat terhubung; (7) tampil konsisten di UI, subtitle, profil, & dialog teks (`{active_char_name}`); (8) validasi input ketat (1–16 karakter, huruf Latin + spasi/`-`/`'`, filter kata tak pantas `id-ID`/`en-US`, imbauan privasi COPPA memakai *nickname* bukan nama asli anak); (9) input kosong atau panjang maksimum tidak boleh merusak layout UI (`Auto Size + Ellipsis`); (10) fallback berurutan: nama kustom valid -> saran opsional (*Daru/Danis/Kinasih/Shafia*) -> fallback universal lokal (`"Sahabat"` / `"Friend"`). Jangan membuat model 3D final sebelum disetujui pengguna.
- **Indonesia-First + Belajar Bahasa Inggris (`id-ID` + `en-US`) & 2 Profil VO Universal Offline:** Fokus utama ke keluarga Indonesia (`ui_locale = 'id-ID'`, mode bawaan **`BILINGUAL` — Indonesia Utama + Belajar Inggris**) dengan tetap mendukung mode `ID_ONLY` & `EN_ONLY`. Dilarang hardcode teks di C# (`Localization/`), dilarang mencampur bahasa secara acak dalam 1 instruksi, wajib memakai **2 suara native terpisah** (`id-ID` & `en-US`) dalam **2 profil VO universal offline** (`BOY` untuk `CHAR_MC_BOY_01/02` & `GIRL` untuk `CHAR_MC_GIRL_01/02` tanpa hardcode nama karakter & tanpa live online TTS), dan pergantian bahasa **tidak boleh** mereset progres di SQLite.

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
