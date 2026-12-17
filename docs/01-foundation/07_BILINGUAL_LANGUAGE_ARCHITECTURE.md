# EIRANIA — BILINGUAL LANGUAGE ARCHITECTURE

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-007` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Product Architect & Unity Developer` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Bilingual Multilingual System Spec (Bagian 1–11) & [Technical Architecture](./04_Technical_Architecture.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\07_BILINGUAL_LANGUAGE_ARCHITECTURE.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Bahasa & 3 Mode (OK), `CP-2` Struktur Localization & Kontrak JSON (OK), `CP-3` Persisten & QA Bilingual (OK) |
| **Validation Results** | PASS — 6.895 bytes pra-finalisasi, 117 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [PRD](./01_PRD_Product_Requirement_Document.md) | [LDD](./03_LDD_Learning_Design_Document.md) | [Tech Arch](./04_Technical_Architecture.md) | [ID Curr](./08_INDONESIAN_CURRICULUM.md) | [EN Curr](./09_ENGLISH_CURRICULUM.md) | [Bilingual Guide](./10_BILINGUAL_CONTENT_GUIDELINES.md) | [Audio/Voice](./11_AUDIO_AND_VOICE_DIRECTION.md)

---

## 1. Prinsip Arsitektur Bilingual Sejak Hari Pertama

Dukungan bilingual **bukan fitur terjemahan tambahan belakangan**, melainkan tulang punggung inti dari seluruh lapisan data, UI, audio, subtitle, hingga *Adaptive Learning Engine*:
1. **Bahasa Inti v1.0 (**Indonesia-First + Belajar Inggris**):**
   - **Bahasa Indonesia (Pengantar Utama / Default `ui_locale`):** kode `id-ID`, locale Indonesian, penutur asli (*native Indonesian speaker*) — dipakai pada seluruh UI, onboarding, instruksi pengantar, & Parent Dashboard secara bawaan.
   - **English (Pembelajaran Terstruktur & Opsi Penuh):** kode `en-US`, locale American English, penutur asli (*native American English speaker*) — dikenalkan terstruktur di mode default `BILINGUAL` (*ID + Belajar EN*) maupun penuh di mode `EN_ONLY`.
2. **Ekstensibilitas Bahasa Masa Depan:** Semua tabel lokalisasi dan `skill_mastery` diindeks memakai BCP-47 `locale` sehingga penambahan bahasa baru (mis. `ms-MY`, `ar-SA`, atau bahasa daerah) cukup menambah direktori JSON + paket audio tanpa merombak kode gameplay atau skema database.
3. **Zero Hardcoded Text:** Dilarang keras menulis string UI, instruksi, atau dialog langsung di skrip C# gameplay.

---

## 2. Pemilihan Bahasa & Tiga Mode Pembelajaran

Orang tua menggunakan default **`Indonesia-First + Belajar Inggris`** (`ui_locale = 'id-ID'`, `language_mode = 'BILINGUAL'`) saat *onboarding* serta dapat mengubahnya kapan saja di **Parent Dashboard** (atau lewat mekanisme cepat di layar anak yang **dilindungi Parent Gate**):

| Mode | Kode Internal | Bahasa UI & Narasi | Perilaku Pembelajaran & Transisi |
| :--- | :--- | :--- | :--- |
| **Mode A — Indonesia Utama + Belajar Inggris *(Default)*** | `BILINGUAL` *(UI `id-ID`)* | UI & instruksi pengantar `id-ID`; pengenalan kosakata/fonik/frasa `en-US` terstruktur | Anak Indonesia belajar nyaman dalam Bahasa Indonesia sambil mengenal & melafalkan **Bahasa Inggris (`en-US`)** secara bertahap lewat **audio native terpisah** (mis. *"Apel"* -> jeda -> *"Apple"*). **Dilarang mencampur dua bahasa secara acak dalam satu instruksi.** |
| **Mode B — Indonesian Only** | `ID_ONLY` | `id-ID` penuh | Instruksi, narasi, dan progres penuh kurikulum Bahasa Indonesia. |
| **Mode C — Full English** | `EN_ONLY` | `en-US` penuh | Instruksi, narasi, dan objektif pembelajaran English penuh sesuai usia. |

---

## 3. Struktur Folder & Kontrak Data Lokalisasi Terpusat

Seluruh teks, pemetaan audio, subtitle, dan konten edukasi dikelola terpusat di bawah `Localization/` (didistribusikan via Addressables agar konten dapat diperbarui tanpa merilis ulang logika gameplay):

```text
Localization/
├── locale_config.json            # Daftar bahasa aktif, fallback, font family per locale
├── id-ID/
│   ├── UI.json
│   ├── Instructions.json
│   ├── Stories.json
│   └── LearningContent.json
└── en-US/
    ├── UI.json
    ├── Instructions.json
    ├── Stories.json
    └── LearningContent.json
```

### Contoh Kontrak Data Terpadu (`LearningContent` / Kosakata Lintas Bahasa)

```json
{
  "content_id": "VOCAB_001",
  "category": "fruit",
  "translations": {
    "id-ID": {
      "text": "Apel",
      "audio": "apple_id.mp3",
      "subtitle": "Apel",
      "phonetic_hint": "A - pel"
    },
    "en-US": {
      "text": "Apple",
      "audio": "apple_en.mp3",
      "subtitle": "Apple",
      "phonetic_hint": "AE-puhl"
    }
  }
}
```

*(Catatan Unity: Di `audio-source/` master tersimpan sebagai WAV 48 kHz; file ekspor `.mp3` atau `.ogg` dimuat melalui Addressables `AudioClip` menggunakan pemetaan `audio` pada tabel JSON sehingga gameplay cukup memanggil `AudioService.PlayContent(contentId, locale)`).*

---

## 4. Kontrak Sistem Audio, Subtitle, Dynamic Naming & Offline Reliability

1. **Dua Voice Profile Terpisah:** Sistem menolak pengisian satu berkas audio yang sama untuk `id-ID` dan `en-US`; setiap bahasa memiliki validator pengisi suara terpisah.
2. **Triad Instruksi Wajib:** Setiap instruksi penting wajib memicu **Audio** + **Subtitle tersinkron** + **Demonstrasi Visual** secara bersamaan agar dapat dipahami anak usia 2–4 tahun yang belum bisa membaca.
3. **100% Offline setelah Unduh:** Paket audio dan JSON yang terpasang bersama dunia di-cache lokal; permainan tetap berjalan lancar dalam mode pesawat.
4. **2 Profil VO Universal Offline & Placeholder Nama Kustom Dinamis:** Berkas audio VO (`id-ID` dan `en-US`) bersifat **universal dalam 2 profil utama** (`VOICE_HERO_BOY` untuk `CHAR_MC_BOY_01`/`02` dan `VOICE_HERO_GIRL` untuk `CHAR_MC_GIRL_01`/`02`) — tidak pernah me-hardcode nama karakter dan **dilarang** memakai *live online TTS* agar 100% offline serta hemat ukuran Android. Di UI, profil, dialog teks, dan subtitle, sistem menyuntikkan placeholder `{active_char_name}` serta `{char_mc_boy_01_name}`..`{char_mc_girl_02_name}` dengan rantai fallback: nama kustom valid (1–16 karakter) -> saran opsional jika dipilih (*Daru/Danis/Kinasih/Shafia*) -> fallback universal lokal (`"Sahabat"` pada `id-ID`, `"Friend"` pada `en-US`).

---

## 5. Persistensi Progress & Sinkronisasi Saat Ganti Bahasa

Pada SQLite (`04_Technical_Architecture.md`), kolom `skill_mastery` menggunakan kunci majemuk `(child_id, skill_id, locale)`:
- Kemampuan matematika/logika lintas bahasa (mis. `NI.COUNT.1_5`) disimpan pada `locale = 'UNIVERSAL'` agar tetap utuh saat berpindah mode.
- Kemampuan literasi/kosakata yang berbeda antar bahasa (mis. `LF.ALPHA.A` atau `VOCAB_001`) disimpan terpisah antara `'id-ID'`, `'en-US'`, dan `'BILINGUAL'`.
- **Jaminan:** Mengganti mode dari Indonesia ke English atau Bilingual **tidak pernah menghapus bintang, koleksi, atau progres sebelumnya**.

---

## 6. Checklist Quality Assurance (QA) Khusus Bilingual

Setiap rilis mini-game dan dunia pembelajaran wajib lulus 10 poin audit QA berikut sebelum status `DONE`:
1. Seluruh elemen UI memiliki entri terjemahan lengkap di `id-ID/UI.json` dan `en-US/UI.json`.
2. Nol *missing localization keys* atau kunci mentah tampil di layar (*automated JSON key parity check*).
3. Tidak ada teks yang terpotong (*overflow/truncation*) baik pada bahasa Indonesia maupun English (terutama karena panjang kata berbeda di Android 16:9 s.d. tablet 4:3).
4. Subtitle tampil sinkron tepat waktu dan kata per katanya sesuai dengan audio yang diputar.
5. Audio yang terputar benar-benar cocok dengan `locale` aktif dan memakai suara penutur asli bahasa tersebut.
6. Seluruh pengucapan (termasuk *phonics* & kosakata English) telah diaudit ketepatannya oleh *Learning Designer*.
7. Tidak ada instruksi bahasa yang tertukar atau tercampur acak dalam satu kalimat panduan.
8. Pergantian bahasa (via Parent Dashboard / Parent Gate) **tidak mereset** progres belajar atau koleksi anak.
9. Audio offline untuk semua konten terunduh berjalan normal tanpa koneksi internet.
10. Data progres belajar tetap tersimpan konsisten di SQLite setelah perpindahan mode bahasa maupun restart aplikasi.
