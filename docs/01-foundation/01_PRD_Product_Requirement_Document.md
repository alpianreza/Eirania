# EIRANIA — PRODUCT REQUIREMENT DOCUMENT (PRD)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-001` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Product Architect` |
| **Tanggal** | 17 Desember 2026 (Rev 1.1 — Master Init & Bilingual Core) |
| **Input** | Master Project Initialization (Bagian 1–18), Bilingual System, & [Audit Rev 1.2](../../EIRANIA_STUDIO_INITIAL_AUDIT.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\01_PRD_Product_Requirement_Document.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Visi & Persona (OK), `CP-2` Scope & FR/NFR (OK), `CP-3` Monetisasi, Privacy & KPI (OK) |
| **Validation Results** | PASS (Rev 1.1) — 13.681 bytes pra-finalisasi, 147 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [GDD](./02_GDD_Game_Design_Document.md) | [LDD](./03_LDD_Learning_Design_Document.md) | [Tech Arch](./04_Technical_Architecture.md) | [Visual](./05_Visual_Direction_Document.md) | [Brand](./06_Brand_Identity_Document.md) | [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [ID Curr](./08_INDONESIAN_CURRICULUM.md) | [EN Curr](./09_ENGLISH_CURRICULUM.md) | [Bilingual Guide](./10_BILINGUAL_CONTENT_GUIDELINES.md) | [Audio/Voice](./11_AUDIO_AND_VOICE_DIRECTION.md)

---

## 1. Ringkasan Eksekutif & Visi Produk

**EIRANIA** *(nama kerja proyek; tagline: **PLAY. EXPLORE. GROW.**)* adalah game petualangan edukasi 3D *stylized cartoon* untuk anak usia **2–7 tahun** di platform **Android Smartphone dan Tablet** yang dirancang sebagai ekosistem IP (game, animasi, cerita interaktif, dan merchandise). Berbeda dari aplikasi kuis sekolah konvensional, EIRANIA menghadirkan dunia fantasi hidup bersama **4 karakter utama anak Indonesia ekspresif** dengan pendekatan **Voice-First**, **Story-Based Learning**, **Indonesia-First + Belajar Inggris (`id-ID` + `en-US`)**, **Adaptive Learning**, **Reward Sehat**, dan **Offline-First**.

### Pilar Produk Utama
1. **Play-First Learning:** Belajar menyatu ke dalam eksplorasi, interaksi objek 3D, cerita, dan mini-game.
2. **Voice-First & Zero-Reading Friendly:** Anak usia 2–4 tahun memahami seluruh alur lewat suara hangat, animasi karakter, dan demo visual.
3. **Adaptive Tanpa Hukuman:** Kesulitan menyesuaikan penguasaan aktual per keterampilan; salah dijawab dengan petunjuk lembut, bukan penalti nyawa/bintang.
4. **Offline-First & Family-Safe:** Berjalan penuh tanpa internet via SQLite lokal, nol iklan, nol chat publik, dan kontrol penuh orang tua di balik **Parent Gate**.

---

## 2. Target Pengguna & Persona

| Persona | Segmen | Kebutuhan Utama | Implikasi Produk |
| :--- | :--- | :--- | :--- |
| **Tier A — Little Explorer** | Anak 2–3 tahun | Stimulasi warna, bentuk, suara, hewan, objek, angka dasar, motorik halus | 100% *voice-first* & demo tangan visual; tanpa membaca; tombol `>= 72–96 dp`; *single-tap* & seret magnetik |
| **Tier B — Curious Adventurer** | Anak 3–5 tahun | Mengenal huruf A–Z, phonics, suku kata, berhitung, pola, logika awal | Instruksi suara + label visual; tombol `>= 64 dp`; mini-game *tracing*, sortir, & mencocokkan |
| **Tier C — Young Pathfinder** | Anak 5–7 tahun | Membaca kata/kalimat, tambah/kurang/perkalian awal, logika, Bahasa Inggris dasar | *Voice-assisted* + teks pendek; tombol `>= 56 dp`; tantangan bertahap & cerita interaktif |
| **Orang Tua / Wali** | Pengambil keputusan & pembayar (24–42 thn) | Aplikasi aman tanpa iklan/manipulasi, bukti perkembangan belajar yang mudah dipahami, kontrol durasi layar | Parent Dashboard (ringkasan *mastery* bahasa awam, batas waktu harian, Parent Gate, manajemen langganan) |

---

## 3. Scope Matrix (Vertical Slice vs v1.0 vs Post-Launch)

| Kapabilitas / Konten | Phase 3 — Vertical Slice | Phase 5/7 — Release v1.0 | Post-Launch (v1.1+) |
| :--- | :--- | :--- | :--- |
| **Dunia Pembelajaran** | 1 zona kecil `W01_LETTER_FOREST` *(kandidat utama)* | **6 Dunia Lengkap** (`W01`–`W06`) | Event tematik musiman & sub-area ekspansi |
| **Karakter Utama & Pendukung** | **4 Karakter Utama Anak Indonesia (`CHAR_MC_BOY_01` `IB1`, `CHAR_MC_BOY_02` `IB3`, `CHAR_MC_GIRL_01` `IG1` kuncir kuda, `CHAR_MC_GIRL_02` `IG3` berhijab)**, tinggi `1.00 m` *shared rig* *(saran nama opsional: Daru, Danis, Kinasih, Shafia)*; kemampuan belajar setara | **4 Karakter Utama Anak Indonesia (`CHAR_MC_BOY_01..CHAR_MC_GIRL_02`)** dengan nama kustom per profil menjelajahi seluruh 6 dunia + *Supporting Characters* orisinal tiap dunia | Kostum/aksesori edukatif tanpa RNG/lootbox |
| **Mini-Game & Aktivitas** | 1 mini-game (*Akar Huruf* `A–E`) | 18+ mini-game modular (3 per dunia) + cerita interaktif | Mode kreasi baru & paket cerita lanjutan |
| **Adaptive Learning Engine** | Rule engine dasar 5 *skill node* (`A–E`) | Penuh lintas 6 dunia + *spaced repetition* Leitner | Kalibrasi kurva adaptif berbasis data agregat anonim |
| **Penyimpanan & Sync** | SQLite lokal (1 profil uji) | Multi-profil SQLite lokal + **Parent Dashboard** lengkap | Cloud sync opsional Supabase (di balik Parent Gate) |
| **Audio & Bahasa** | **Indonesia-First + Belajar Inggris:** default `id-ID` pengantar utama + modul kata `en-US` untuk `A–E`, dengan **2 profil VO universal offline terpisah** (ID & EN) + subtitle | Penuh **3 Mode (`ID_ONLY`, `BILINGUAL [ID+EN Default]`, `EN_ONLY`)** di 6 dunia, audio offline, & subtitle sinkron | Paket bahasa tambahan tanpa ubah arsitektur inti |
| **Monetisasi** | Tidak ada (demo gate saja) | **Freemium Zero-Ads** via Google Play Billing + Parent Gate | Paket keluarga / institusi PAUD (jika relevan) |

---

## 4. Functional Requirements

| ID | Fitur | Deskripsi Kebutuhan | Prioritas | Fase |
| :---: | :--- | :--- | :---: | :---: |
| **FR-01** | **Onboarding & Pemilih Profil** | Buat/pilih hingga 4 profil anak (nama panggilan + pilih 1 dari **4 karakter Indonesia** `CHAR_MC_BOY_01`..`CHAR_MC_GIRL_02` termasuk opsi berhijab, **kustomisasi 4 nama secara independen** dengan saran opsional *Daru/Danis/Kinasih/Shafia*, validasi 1–16 karakter, & kelompok usia awal) dalam alur terkendali orang tua tanpa wajib email. | `MUST` | Ph. 4 |
| **FR-02** | **Adventure Map 3D & Hub** | Peta petualangan interaktif menampilkan 6 dunia dengan status eksplorasi, misi harian lembut, dan transisi ke zona belajar. | `MUST` | Ph. 4 |
| **FR-03** | **6 Learning Worlds** | Implementasi dunia `W01`–`W06` sesuai kurikulum LDD, masing-masing memiliki visual, companion, ambient life, & 3 aktivitas interaktif. | `MUST` | Ph. 3–5 |
| **FR-04** | **Voice-First Guidance & 2 VO Universal Offline** | Setiap instruksi, umpan balik, dan tombol inti memakai **2 profil VO universal offline** (laki-laki & perempuan, `id-ID` & `en-US` native terpisah tanpa hardcode nama karakter & tanpa live online TTS), animasi tunjuk (*visual cue*), serta subtitle dinamis (`{active_char_name}`). | `MUST` | Ph. 3 |
| **FR-05** | **Adaptive Learning Engine** | Catat percobaan di SQLite, hitung `mastery_score` deterministik, sesuaikan tingkat kesulitan, & jadwalkan pengulangan materi lemah. | `MUST` | Ph. 3–4 |
| **FR-06** | **Reward & Personal Collection** | Pemberian bintang usaha (*effort stars*), lencana pencapaian (*achievements*), & koleksi objek dunia (buku stiker/taman koleksi). | `MUST` | Ph. 4 |
| **FR-07** | **Parent Gate** | Gerbang pelindung (tantangan perkalian/tahan 3 detik acak untuk dewasa) sebelum akses Parent Dashboard, billing, tautan luar, atau hapus data. | `MUST` | Ph. 3–4 |
| **FR-08** | **Parent Dashboard** | Tampilkan progres per domain dalam bahasa awam (Bahasa Indonesia utama), riwayat belajar, rekomendasi materi, **pengaturan/ubah nama 4 karakter (`CHAR_MC_BOY_01..CHAR_MC_GIRL_02`) secara independen** beserta fallback aman, batas durasi, kontrol bahasa/konten, & langganan di balik Parent Gate. | `MUST` | Ph. 4 |
| **FR-09** | **Session Time Limiter** | Saat batas waktu harian tercapai, karakter mengantar sesi selesai secara lembut (*sleep/rest animation*), bukan memutus paksa di tengah game. | `SHOULD` | Ph. 4 |
| **FR-10** | **Offline Asset Packs** | Base APK/AAB ramping; dunia tambahan dapat diunduh lewat Play Asset Delivery / Addressables lalu dimainkan 100% offline. | `SHOULD` | Ph. 4–5 |
| **FR-11** | **Indonesia-First + Belajar Inggris (`id-ID` + `en-US`)** | Default `ui_locale = 'id-ID'` & mode `BILINGUAL` (*Indonesia Utama + Belajar Inggris*), mendukung pula `ID_ONLY` dan `EN_ONLY` lewat sistem lokalisasi terpusat, suara native terpisah, subtitle, demo visual, & progres persisten tanpa reset saat ganti bahasa. | `MUST` | Ph. 3–5 |
| **FR-12** | **Optional Cloud Backup** | Sinkronisasi progres lintas perangkat via Supabase PostgreSQL khusus akun orang tua terautentikasi di balik Parent Gate. | `COULD` | Ph. 4+ |

---

## 5. Non-Functional Requirements & Kepatuhan

| Kategori | Spesifikasi Target |
| :--- | :--- |
| **Performa & Frame Rate** | Minimum **30 FPS stabil** (target **60 FPS** di skena ringan) pada Android kelas menengah acuan (setara Snapdragon 680 / Helio G85, RAM 4 GB, layar 1080p); *cold start* `<= 5 detik`; transisi antar dunia `<= 2,5 detik`. |
| **Ukuran Aplikasi** | Base Play Store AAB **<= 150 MB**; unduhan ekspansi per dunia target **<= 60–90 MB** melalui kompresi tekstur ASTC dan audio OGG Vorbis. |
| **Orientasi & Layar** | **Landscape locked** (`AutoRotation` kiri/kanan saja) dengan dukungan *safe area* poni/notch dan rasio aspek 16:9 hingga 21:9 (ponsel & tablet). |
| **Offline Reliability** | 100% gameplay inti, progres SQLite, dan audio narasi berjalan tanpa koneksi internet; nol *crash* saat perangkat berpindah offline/online. |
| **Aksesibilitas Anak** | Hitbox sentuh minimal `56–96 dp` sesuai tier usia; kontras teks UI `>= 4.5:1`; dukungan visual ganda (warna + bentuk/ikon) untuk buta warna; subtitle opsional. |
| **Privasi & Keamanan (COPPA & Google Play Families)** | **Nol iklan pihak ketiga / targeted ads**, **nol open chat / komunikasi publik / social networking anak / UGC tanpa moderasi**, **nol pembelian impulsif**, dan **nol pengumpulan PII anak sensitif** (*privacy by design*). Semua SDK pihak ketiga wajib lolos *Play Families Policy*. |

---

## 6. Alur Pengguna Utama (User Flows)

```text
[ALUR ANAK]
Buka App -> Splash (<= 2s) -> Pilih Mode Bahasa (`id-ID` / `en-US` / `Bilingual`) & Profil Anak
   │
   ▼
Adventure Map (3D Dunia + Misi Harian Lembut)
   ├──> Masuk Dunia (mis. Letter Forest) -> Eksplorasi Ambient & Tap Objek
   │       └──> Mini-Game Edukasi (Audio Native + Subtitle + Demo Visual)
   │               ├──> Benar -> Selebrasi Karakter + Effort Star -> Catat SQLite per Locale
   │               └──> Salah -> Hint Ramah (max 3 tingkat) -> Coba Lagi -> Berhasil
   ├──> Lihat Koleksi Pribadi (Stiker/Artefak Dunia)
   └──> Batas Waktu Habis -> Karakter Pamit Tidur Lembut -> Kunci Hingga Besok / Parent Gate

[ALUR ORANG TUA]
Ketuk Ikon Gembok/Orang Tua -> [PARENT GATE: Tantangan Dewasa]
   └──> Parent Dashboard
           ├──> Ringkasan Kemampuan ("[Anak]: Huruf A-E Dikuasai (id-ID) & Vocab Apple/Cat (Bilingual)")
           ├──> Atur Batas Waktu, Bahasa, Audio, & Filter Dunia
           ├──> Kelola Langganan (Google Play Billing)
           └──> Backup / Sync Cloud Opsional (Supabase Auth)
```

---

## 7. Model Monetisasi (Baseline Assumption — Dapat Disesuaikan)

Mengadopsi **Freemium Zero-Ads** agar ramah orang tua, transparan, dan 100% patuh pada *Google Play Families Policy*:
- **Gratis (Starter Pack):** 1 profil anak, akses bebas penuh ke bagian pembuka `W01_LETTER_FOREST` (3+ aktivitas) serta pratinjau zona hub dunia lain sehingga orang tua & anak dapat mencoba kualitas penuh tanpa risiko.
- **Paket Berbayar (di balik Parent Gate, via Google Play Billing):**
  - **EIRANIA Pass (Bulanan / Tahunan):** Membuka seluruh 6 dunia, 18+ aktivitas, hingga 4 profil anak, laporan progres detail, dan sync cloud opsional.
  - **Lifetime Explorer (Sekali Beli):** Opsi pembelian permanen untuk orang tua yang menghindari langganan berulang.
- **Larangan Keras Monetisasi:** Tidak ada iklan video/banner, tidak ada tombol beli di dalam layar anak, tidak ada mekanik *loot box/gacha*, dan tidak ada *timer* kelangkaan manipulatif.

---

## 8. KPI Keberhasilan

| Dimensi | Metrik | Target v1.0 (90 Hari Pasca-Rilis) |
| :--- | :--- | :--- |
| **Efektivitas Belajar** | *Skill Mastery Progression* (% anak naik status dari `INTRODUCED` ke `MASTERED` dalam 14 hari) | `>= 65%` pada aktivitas yang dicoba >= 3x |
| **Engagement Sehat** | *Completion Rate* mini-game (selesai tanpa keluar frustrasi) | `>= 80%` |
| **Retensi** | Day-7 / Day-30 Retention organik *(tanpa streak pressure)* | D7 `>= 25%` \| D30 `>= 12%` |
| **Stabilitas Teknis** | *Crash-Free Sessions* & ANR Rate | `>= 99,5%` Crash-Free \| ANR `< 0,3%` |
| **Bisnis & Kepuasan** | Konversi *Free-to-Paid* & Rating Google Play | Konversi `3–5%` \| Rating `>= 4,5 / 5,0` |

---

## 9. Risiko Produk, Asumsi Terbuka & Gate 1 Checklist

### Asumsi Baseline yang Dikunci (Sesuai Master Init & Bilingual System)
1. **Indonesia-First + Belajar Bahasa Inggris:** Pengantar UI & onboarding berpusat pada **Bahasa Indonesia (`id-ID`)** dengan mode bawaan **`BILINGUAL` (*Indonesia + Belajar Inggris `en-US`*)** secara terstruktur, plus opsi `ID_ONLY` dan `EN_ONLY` (lihat [07_BILINGUAL_LANGUAGE_ARCHITECTURE.md](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md)).
2. **4 Karakter Utama Indonesia & Vertical Slice Phase 3:** **4 karakter anak Indonesia (`CHAR_MC_BOY_01` `IB1`, `CHAR_MC_BOY_02` `IB3` kopiah, `CHAR_MC_GIRL_01` `IG1` kuncir kuda satu, `CHAR_MC_GIRL_02` `IG3` berhijab; saran opsional *Daru, Danis, Kinasih, Shafia*)** berkerangka tulang sama di **`W01_LETTER_FOREST`** dengan mini-game **`A–E`** (`EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md` DRAFT; model 3D final menunggu persetujuan pengguna). *(Konsep hewan lama didepresiasi di [Change & Decision Report](../../EIRANIA_CHANGE_AND_DECISION_REPORT.md)).*
3. **Model Bisnis:** Freemium Zero-Ads (starter gratis + langganan/pembelian sekali di balik Parent Gate tanpa pembelian impulsif).
4. **Merek Dagang:** Nama `EIRANIA` dan kandidat nama karakter wajib melalui pemeriksaan merek dagang (DJKI/WIPO) dan domain sebelum rilis komersial.

### Pertanyaan Terbuka untuk Konfirmasi Gate 1
- Apakah cakupan MVP 6 dunia untuk v1.0 ditargetkan rilis serentak, atau rilis bertahap (*Batch 1*: Dunia 1–3, *Batch 2*: Dunia 4–6) demi mempercepat peluncuran komersial?
- Apakah orang tua dapat memindahkan mode bahasa langsung dari layar anak lewat Parent Gate singkat selain dari Parent Dashboard?
