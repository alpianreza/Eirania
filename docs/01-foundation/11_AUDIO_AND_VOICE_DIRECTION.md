# EIRANIA — AUDIO AND VOICE DIRECTION

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-011` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Audio Engineer & Character Designer` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Bilingual System Spec (Bagian 5, 8) & Master Init (Bagian 6–7, 14) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\11_AUDIO_AND_VOICE_DIRECTION.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Aturan Dual-Voice Native (OK), `CP-2` Profil Suara Karakter (OK), `CP-3` Standar Teknis & Lip-Sync (OK) |
| **Validation Results** | PASS — 5.120 bytes pra-finalisasi, 59 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [Bilingual Guide](./10_BILINGUAL_CONTENT_GUIDELINES.md) | [Tech Arch](./04_Technical_Architecture.md) | [Visual Direction](./05_Visual_Direction_Document.md)

---

## 1. Aturan Fundamental Suara & Bahasa

1. **Larangan Satu Suara untuk Dua Bahasa:** Bahasa Indonesia (`id-ID`) **wajib** memakai pengisi suara penutur asli Indonesia (aksen alami, hangat, jelas), dan American English (`en-US`) **wajib** memakai pengisi suara penutur asli *American English*. Dilarang menggunakan satu model/aktor suara yang sama untuk kedua bahasa jika pelafalannya menjadi tidak autentik.
2. **Audio-First & 2 Profil VO Universal Offline Reliability:** Seluruh file audio dialog, instruksi, dan kosakata untuk konten yang telah diunduh dibundel offline di perangkat (**dilarang** memanggil API TTS *live* saat anak bermain). Demi menjaga ukuran AAB/Addressables Android tetap ringkas meski ada **4 pilihan karakter anak Indonesia**, rekaman VO utama memakai **2 profil suara universal** (`VOICE_HERO_BOY` untuk `CHAR_MC_BOY_01`/`02`, `VOICE_HERO_GIRL` untuk `CHAR_MC_GIRL_01`/`02`) dengan pelafalan `id-ID` dan `en-US` terpisah tanpa pernah me-hardcode nama karakter — nama kustom tampil di UI & subtitle lewat token `{active_char_name}`.
3. **Sinkronisasi Subtitle & Visual:** Setiap klip suara instruksi memiliki metadata durasi/penanda waktu untuk menampilkan subtitle serempak dan memicu animasi `Talking` + penunjuk visual.

---

## 2. Profil Suara Karakter Utama & Pendamping

*(Catatan: Roster aktif V2 menampilkan **4 karakter anak Indonesia (`IB1`, `IB3`, `IG1` kuncir kuda, `IG3` berhijab)** dengan nama kustom orang tua — saran opsional *Daru, Danis, Kinasih, Shafia* — tanpa menyebut nama di rekaman VO. Seluruh profil suara menjaga **kepribadian hangat konsisten** antara pengantar `id-ID` dan pembelajaran kosakata/kalimat `en-US`.)*

| Peran Suara | Kepribadian & Warna Vokal | Spesifikasi `id-ID` | Spesifikasi `en-US` |
| :--- | :--- | :--- | :--- |
| **`VOICE_HERO_BOY` (Berlaku untuk `CHAR_MC_BOY_01` `IB1` & `CHAR_MC_BOY_02` `IB3`)** | Penuh rasa ingin tahu, ceria, suportif, energi hangat anak Indonesia ~6–8 thn (*child-friendly playful*), sapaan universal tanpa hardcode nama | Native Indonesian voice; intonasi ramah alami tanpa aksen dibuat-buat; tempo ~115–125 WPM | Native American English voice; artikulasi jernih ramah pembelajar Indonesia; karakter ceria & hangat setara versi ID |
| **`VOICE_HERO_GIRL` (Berlaku untuk `CHAR_MC_GIRL_01` `IG1` & `CHAR_MC_GIRL_02` `IG3`)** | Imajinatif, ramah, percaya diri, penuh semangat eksplorasi, lembut namun ekspresif, sapaan universal tanpa hardcode nama | Native Indonesian voice; vokal jernih, penuh empati saat memberi petunjuk | Native American English voice; pelafalan *General American* jernih untuk kosakata & frasa belajar |
| **Supporting Characters (Per Dunia)** | Unik namun tidak menyeramkan atau mengganggu (ramah untuk usia 2–7 thn) | Aksen ID natural sesuai karakter pendamping dunia | Aksen `en-US` natural yang mempertahankan sifat karakter sama |
| **Narator Pemandu (Untuk Orang Tua / Pengantar Cerita)** | Tenang, dewasa hangat seperti pendongeng (*storyteller*), sabar | Suara dewasa lembut (pria/wanita) dengan jeda napas jelas | Native *General American* warm storyteller |

---

## 3. Aturan Tempo, Emosi & Lip-Sync

- **Kecepatan Bicara:**
  - Usia 2–3 tahun: **105–115 WPM** dengan jeda kata jelas dan pengulangan kata kunci lembut.
  - Usia 3–7 tahun: **115–130 WPM** (tetap lebih pelan dan artikulatif dibanding percakapan dewasa).
- **Rentang Emosi Wajib:** Setiap karakter memiliki variasi baris suara untuk state `Happy`, `Encouraging` (saat anak keliru), `Surprised`, `Celebrating`, dan `Calm/Sleepy` (saat waktu bermain habis).
- **Lip-Sync & Subtitle Timing:** Ekspor metadata viseme/amplitude envelope ringan (JSON per klip atau analisis amplitudo runtime di Unity) agar gerak mulut animasi `Talking` sinkron untuk baik `id-ID` maupun `en-US`.

---

## 4. Pipeline Produksi, Mixing & Spesifikasi Teknis

| Parameter Audio | Standar Teknis EIRANIA |
| :--- | :--- |
| **Master Produksi** | WAV PCM 48 kHz / 16-bit (atau 24-bit), mono untuk VO, bebas noise latar |
| **Normalisasi Loudness** | **-16 LUFS** (VO), **-26 LUFS** (BGM agar suara narasi selalu dominan), *true peak* <= `-1.0 dBTP` via `FFmpeg 9.0.2` |
| **Format Runtime Android** | `.ogg` (Vorbis) atau `.mp3` terkompresi (`96–128 kbps` untuk VO; sesuai penamaan `Localization/` seperti `apple_id.mp3`, `apple_en.mp3`) |
| **SFX (Efek Suara)** | Hangat, organik (kayu, lonceng lembut, percikan air, tepuk tangan); **dilarang** bunyi buzzer keras, ledakan mengagetkan, atau frekuensi tinggi menyakitkan telinga anak |
| **Auto-Ducking** | Saat VO diputar, volume BGM otomatis turun halus (`-10 dB` dalam 150 ms) lalu kembali naik setelah VO selesai |
| **Otomasi Produksi (Colab Ultra & API)** | Dapat memanfaatkan Gemini API (kredit Google AI Ultra) atau model TTS *open-source* di Colab Ultra untuk prototipe VO Phase 3, sebelum *final voice acting* / validasi pelafalan penutur asli untuk rilis v1.0 |
