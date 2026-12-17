# EIRANIA — BILINGUAL CONTENT GUIDELINES

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-010` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Learning Designer & Art Director` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Bilingual Multilingual System Spec (Bagian 2, 3, 6, 7) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\10_BILINGUAL_CONTENT_GUIDELINES.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Aturan Transisi & Anti-Code-Mixing (OK), `CP-2` Panduan per Kelompok Usia (OK), `CP-3` Checklist Kurasi (OK) |
| **Validation Results** | PASS — 4.587 bytes pra-finalisasi, 57 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [Indonesian Curriculum](./08_INDONESIAN_CURRICULUM.md) | [English Curriculum](./09_ENGLISH_CURRICULUM.md) | [Audio/Voice](./11_AUDIO_AND_VOICE_DIRECTION.md)

---

## 1. Prinsip Emas Penulisan Konten Bilingual

1. **Dilarang Mencampur Bahasa Secara Acak (*No Random Code-Mixing*):** Dalam satu kalimat instruksi atau dialog narasi, jangan mencampur kata Indonesia dan English secara sembarangan (contoh buruk: *"Ayo cari red apel di forest ini!"*).
2. **Transisi Terstruktur pada Mode C (`BILINGUAL`):** Perbandingan dua bahasa disajikan sebagai **dua giliran terpisah yang ditandai visual & jeda audio 400–600 ms** — misalnya UI menampilkan bendera/badge bahasa atau highlight kartu:
   - Giliran 1 (`id-ID` voice): *"Ini **Apel**."*
   - Jeda + transisi visual lembut -> Giliran 2 (`en-US` voice): *"In English, **Apple**."*
3. **Adaptasi Alami, Bukan Terjemahan Kaku (*No Literal Translation*):** Kalimat *en-US* dan *id-ID* harus terdengar alami diucapkan oleh penutur asli ke anak usia dini (mis. *"Bagus sekali!"* <-> *"Great job!"*, bukan terjemahan literal *"Very good once!"*).
4. **Kesesuaian Budaya:** Gunakan contoh benda, makanan, dan situasi ramah anak yang positif serta bebas bias.

---

## 2. Aturan Desain Konten Berdasarkan Usia

| Kelompok Usia | Panjang & Struktur Konten | Aturan Bilingual Mode (`Mode C`) | Yang Dihindari |
| :--- | :--- | :--- | :--- |
| **Usia 2–3 Tahun** | 1 kata benda/warna/angka + instruksi <= 4 kata | Fokus 1 konsep per layar: sebut kata dalam L1, jeda, lalu kata tunggal dalam L2 disertai animasi objek yang sama | Terjemahan kalimat panjang; 2 pertanyaan dalam 1 tugas |
| **Usia 3–5 Tahun** | Kata sederhana, bunyi huruf, frasa 2–5 kata | Perbandingan kosakata (`Apel <-> Apple`, `Kucing <-> Cat`, `Merah <-> Red`); mencocokkan suara L1/L2 ke gambar | Menuntut anak membaca kata English sebelum mengenal baca awal |
| **Usia 5–7 Tahun** | Frasa, kalimat pendek, cerita interaktif, dialog dasar | Latihan *listening comprehension*, kalimat paralel pendek, dan percakapan sapaan bilingual dasar | Teks padat di layar kecil atau tata bahasa abstrak |

---

## 3. Tabel Contoh *Do & Don't* Penulisan Konten

| Konteks | Contoh SALAH (`Don't`) | Contoh BENAR (`Do`) |
| :--- | :--- | :--- |
| **Instruksi Cari Objek** | *"Yuk tap the blue bola sekarang!"* (campur acak) | **`id-ID`:** *"Sentuh bola biru!"* \| **`en-US`:** *"Tap the blue ball!"* |
| **Perbandingan Kosakata (`Mode C`)** | *"Apel itu Apple, Kucing itu Cat, ayo cepat pilih!"* (terburu-buru dalam 1 voice) | **Voice ID:** *"Apel."* -> *[jeda 500 ms + ikon EN menyala]* -> **Voice EN:** *"Apple."* -> *[Prompt]* *"Sentuh gambar Apel — Apple!"* |
| **Umpan Balik Saat Keliru** | *"Wrong! Kamu salah menjawab!"* | **`id-ID`:** *"Hampir tepat! Kita coba lagi bersama."* \| **`en-US`:** *"Almost! Let's try again together."* |
| **Contoh Pasangan Standar** | Terjemahan literal kaku | `Apel` / `Apple`; `Kucing` / `Cat`; `Merah` / `Red`; `Bola` / `Ball`; `Matahari` / `Sun` |

---

## 4. Alur Kurasi & Persetujuan Learning Designer

Sebelum konten JSON masuk ke repository utama `Localization/`:
1. **Drafting:** Penulis konten/AI menyusun draf per `content_id` berdasarkan template LDD.
2. **Audit Fonetik & Budaya:** Learning Designer memeriksa bahwa materi `id-ID` ([08](./08_INDONESIAN_CURRICULUM.md)) dan `en-US` ([09](./09_ENGLISH_CURRICULUM.md)) memiliki alur progresi masing-masing dan alami saat diucapkan.
3. **Audit Panjang Teks UI:** Cek bahwa lebar teks `en-US` dan `id-ID` sama-sama muat di tombol UI minimal `56–96 dp` tanpa terpotong.
4. **Sign-Off Audio:** Naskah ditandai `READY_FOR_VO` untuk diproduksi dengan dua pengisi suara native terpisah ([11_AUDIO_AND_VOICE_DIRECTION.md](./11_AUDIO_AND_VOICE_DIRECTION.md)).
