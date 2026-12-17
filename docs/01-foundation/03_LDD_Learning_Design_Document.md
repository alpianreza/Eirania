# EIRANIA — LEARNING DESIGN DOCUMENT (LDD)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-003` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Learning Designer` |
| **Tanggal** | 17 Desember 2026 (Rev 1.1 — Master Init & Bilingual Core) |
| **Input** | Master Project Initialization (Bagian 4, 5, 10), Bilingual System, & [PRD](./01_PRD_Product_Requirement_Document.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\03_LDD_Learning_Design_Document.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Kurikulum 6 Dunia & 3 Tier Usia (OK), `CP-2` Adaptive Rule Engine (OK), `CP-3` Pelaporan Orang Tua (OK) |
| **Validation Results** | PASS (Rev 1.1) — 10.521 bytes pra-finalisasi, 138 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [PRD](./01_PRD_Product_Requirement_Document.md) | [GDD](./02_GDD_Game_Design_Document.md) | [Tech Arch](./04_Technical_Architecture.md) | [Visual](./05_Visual_Direction_Document.md) | [Brand](./06_Brand_Identity_Document.md) | [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [ID Curr](./08_INDONESIAN_CURRICULUM.md) | [EN Curr](./09_ENGLISH_CURRICULUM.md) | [Bilingual Guide](./10_BILINGUAL_CONTENT_GUIDELINES.md) | [Audio/Voice](./11_AUDIO_AND_VOICE_DIRECTION.md)

---

## 1. Filosofi Pedagogis

EIRANIA memadukan **Montessori Tactile Discovery** (manipulasi objek konkret, *self-correcting feedback*), **Scaffolding Vygotsky** (bantuan bertahap sesuai *Zone of Proximal Development*), dan **Multisensory Learning** (visual + auditori + gerak motorik sentuh). Usia anak hanya berfungsi sebagai **titik awal (*initial placement*)** — selanjutnya seluruh jalur belajar beradaptasi pada penguasaan aktual anak.

---

## 2. Pemetaan Kelompok Usia & Kompetensi Inti

| Tier Usia | Fokus Pedagogis (Master Init) | Materi Inti & Aturan Bilingual | Batasan Beban Kognitif |
| :--- | :--- | :--- | :--- |
| **Tier A (2–3 thn)** | *Sensory learning, visual recognition, audio recognition, touch interaction* | Warna, bentuk, suara, hewan, objek sehari-hari, angka dasar, koordinasi motorik; kata tunggal/pengulangan sederhana tanpa terjemahan panjang | Maks. 2–3 pilihan di layar; kalimat `<= 4–6 kata`; 1 langkah aksi |
| **Tier B (3–5 thn)** | *Early literacy, number recognition, vocabulary, basic problem solving* | Alphabet, phonics, suku kata, kata sederhana, menghitung, pola, logika dasar + perbandingan kosakata `id-ID` dan `en-US` *(jangan paksa baca EN jika L1 belum siap)* | Maks. 3–4 pilihan di layar; kalimat `<= 6–8 kata`; 1–2 langkah |
| **Tier C (5–7 thn)** | *Reading comprehension, mathematics, logical reasoning, language development* | Membaca kalimat, menulis dasar, tambah/kurang/perkalian awal, logika, frasa/kalimat pendek & percakapan bilingual dasar | Maks. 4–6 elemen interaktif; multi-langkah & refleksi sederhana |

---

## 3. Matriks Kurikulum 6 Dunia Pembelajaran

| Dunia | Domain Skill | Prefix `skill_id` | Level 1 (Tier A / Fondasi) | Level 2 (Tier B / Menengah) | Level 3 (Tier C / Lanjut) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`W01` Letter Forest** | Literasi & Phonics | `LF.*` | Pengenalan bunyi awal & bentuk 5–10 huruf vokal/konsonan dasar | Huruf A–Z besar & kecil, bunyi phonics lengkap, suku kata (ba-bi-bu) | Merangkai kata, membaca awal, & pengenalan kalimat pendek |
| **`W02` Number Island** | Numerasi & Pola | `NI.*` | Angka 1–5, menghitung benda konkret 1–10 | Menghitung 1–20, membandingkan banyak-sedikit, pola angka sederhana | Angka 1–100, penjumlahan, pengurangan, pengenalan perkalian (kelompok berulang) |
| **`W03` Color Village** | Kreativitas & Geometri | `CV.*` | Warna dasar (merah, biru, kuning, hijau) & bentuk lingkaran/kotak/segitiga | Campur warna sekunder, bentuk lanjutan, mewarnai bebas & terpola | Pola warna-bentuk kompleks, pengenalan objek kreatif, menggambar terpandu |
| **`W04` Animal Jungle** | Sains Alam & Kehidupan | `AJ.*` | Suara & nama hewan populer, anggota tubuh utama (mata, tangan) | Hewan + habitat, buah & sayur sehari-hari, tumbuhan dasar | Hubungan lingkungan, cuaca & siklus sederhana, fungsi anggota tubuh |
| **`W05` Puzzle Mountain** | Kognitif & Logika | `PM.*` | Memori 2 pasang objek, mencocokkan bentuk identik | Klasifikasi 1 aturan (warna/jenis), urutan 3 tahap, memori 4 pasang | Pemecahan masalah spasial, pengenalan pola berlapis, klasifikasi 2 atribut |
| **`W06` Story Castle** | Bahasa & Pemahaman | `SC.*` | Cerita interaktif sangat pendek (tap objek saat disebut), kosakata benda | Cerita 4–6 adegan, pemahaman dengar 1 pertanyaan, kata English dasar | Cerita bercabang ramah, membaca kalimat pendek, kalimat sapaan & benda EN dasar |

---

## 4. Strategi Voice-First & Bilingual Core (`id-ID` + `en-US`)

1. **Tiga Mode Terstruktur Sejak Awal:** Mendukung `Mode A (Indonesian)`, `Mode B (English en-US)`, dan `Mode C (Bilingual — perbandingan terstruktur, bukan bahasa campuran acak dalam satu kalimat)` — spesifikasi penuh ada pada [07_BILINGUAL_LANGUAGE_ARCHITECTURE.md](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) s.d. [10_BILINGUAL_CONTENT_GUIDELINES.md](./10_BILINGUAL_CONTENT_GUIDELINES.md).
2. **Progresi Fonetik Independen:** Phonics Bahasa Indonesia (`/a/, /ba-bi-bu/`) dan American English phonics (nama huruf vs *short vowel* & *CVC*) dirancang terpisah secara pedagogis ([08_INDONESIAN_CURRICULUM.md](./08_INDONESIAN_CURRICULUM.md) & [09_ENGLISH_CURRICULUM.md](./09_ENGLISH_CURRICULUM.md)), bukan terjemahan literal.
3. **Suara Native Terpisah & Pelindungan L1:** Setiap bahasa menggunakan *voice profile* penutur asli terpisah; anak tidak dipaksa membaca Bahasa Inggris sebelum siap membaca dalam bahasa pertamanya.

---

## 5. Deterministic Adaptive Learning Engine

Sesuai Bagian 9 Brief, mesin pembelajaran menggunakan **aturan deterministik** (100% lokal, tanpa dependensi AI awan) agar dapat diaudit, konsisten, dan transparan bagi orang tua.

### A. State & Formula `mastery_score` per `(skill_node, locale)`
Setiap `(skill_node, locale)` — di mana `locale` bernilai `'id-ID'`, `'en-US'`, `'BILINGUAL'`, atau `'UNIVERSAL'` (untuk numerasi/logika lintas bahasa) — menyimpan `mastery_score` (`0.00` s.d. `1.00`), `status` (`UNSEEN` | `INTRODUCED` | `PRACTICING` | `MASTERED` | `NEEDS_REVIEW`), `streak_no_hint`, `last_practiced_at`, dan `next_review_at`. **Pergantian mode bahasa tidak pernah mereset progres belajar.**

- **Benar tanpa hint (Tier A/B):** `mastery_score = min(1.00, mastery_score + 0.25)`
- **Benar tanpa hint (Tier C / soal sulit):** `mastery_score = min(1.00, mastery_score + 0.20)`
- **Benar dengan hint:** `mastery_score = min(1.00, mastery_score + 0.10)`
- **Percobaan salah:** `mastery_score = max(0.00, mastery_score - 0.08)` *(catatan: skor penguasaan disesuaikan untuk memilih tingkat kesulitan, **bukan** hukuman visual di layar anak).*
- **Syarat `MASTERED`:** `mastery_score >= 0.85` **DAN** minimal `3` jawaban benar tanpa hint di paling sedikit `2` sesi hari berbeda.
- **Spaced Repetition (Interval Leitner):** Setelah `MASTERED`, tinjauan ringan dijadwalkan pada interval `1 -> 3 -> 7 -> 14 -> 30 hari`. Jika salah saat tinjauan, status bergeser ke `NEEDS_REVIEW` dan muncul kembali dalam sesi santai berikutnya.

### B. Pseudocode Pemilihan Aktivitas Berikutnya (Session Planner)

```text
FUNCTION SelectNextChallenges(child_profile, world_id, count = 4):
  nodes = GetSkillNodes(world_id, unlocked_for_tier(child_profile.age_tier))
  due_review = Filter(nodes, status == NEEDS_REVIEW OR next_review_at <= TODAY)
  practicing = Filter(nodes, status IN [INTRODUCED, PRACTICING], prerequisites_met)
  new_nodes  = Filter(nodes, status == UNSEEN, prerequisites_met)

  playlist = []
  playlist.AddUpTo(1, RandomPick(due_review))         // Maks 1 penguatan agar tidak bosan
  playlist.AddUpTo(2, LowestMastery(practicing))      // Fokus area yang sedang tumbuh
  playlist.AddUpTo(1, FirstAvailable(new_nodes))      // Eksplorasi materi baru

  WHILE playlist.Count < count:
    playlist.Add(RandomPick(MasteredEasyNodes(nodes))) // Sisipkan soal penguat kepercayaan diri
  RETURN ShuffleKeepingFirstEasy(playlist)            // Selalu awali sesi dengan tantangan akrab
```

---

## 6. Kontrak Data Kurikulum (Contoh Node JSON)

```json
{
  "skill_id": "LF.ALPHA.A",
  "world_id": "W01_LETTER_FOREST",
  "min_tier": "TIER_A",
  "prerequisites": [],
  "display_name": { "id-ID": "Huruf A dan Bunyinya", "en-US": "Letter A and Its Sound" },
  "mastery_threshold": 0.85,
  "items": [
    {
      "item_id": "LF.ALPHA.A.UPPER",
      "activity_type": "CATCH_AND_TRACE",
      "target": "A",
      "distractors": ["B", "O"],
      "audio_prompt_key": "vo_w01_find_letter_a",
      "audio_hint_key": "vo_w01_hint_letter_a_apel"
    }
  ]
}
```

---

## 7. Pelaporan Ramah Orang Tua & Batasan Penggunaan AI

### Terjemahan Status untuk Parent Dashboard
Orang tua tidak melihat angka mentah `0.62`, melainkan status intuitif dan saran praktis di rumah:

| Status Sistem | Label di Parent Dashboard | Contoh Penjelasan ke Orang Tua |
| :--- | :--- | :--- |
| `UNSEEN` | **Belum Dijelajahi** | *"Ananda belum membuka area Huruf F–J."* |
| `INTRODUCED` | **Baru Dikenal** | *"Baru mencoba mengenal bunyi huruf A bersama karakter pendamping."* |
| `PRACTICING` | **Sedang Berlatih** | *"Sering menebak tepat dengan sedikit bantuan suara pada pola angka."* |
| `MASTERED` | **Sudah Dikuasai** | *"Konsisten mengenal huruf vokal A, I, U tanpa bantuan di 2 sesi berbeda!"* |
| `NEEDS_REVIEW` | **Perlu Penguatan** | *"Kadang tertukar antara huruf b dan d — disarankan bermain ulang 5 menit atau tunjuk benda di rumah."* |

### Batasan Peran AI pada Pembelajaran
- **AI tidak dijalankan sebagai generator teks bebas ke anak** (menghindari halusinasi, kata tidak pantas usia, atau ketergantungan kuota API saat offline).
- **AI generatif dipakai di tahap produksi** (menyusun variasi skrip dongeng, draf bank soal yang diaudit manusia/Learning Designer, dan sulih suara tervalidasi) — sementara runtime di HP anak 100% deterministik dan kurasi penuh.

---

## 8. Asumsi Terbuka untuk Gate 1

1. Kurikulum Bahasa Indonesia ([08](./08_INDONESIAN_CURRICULUM.md)) dan English ([09](./09_ENGLISH_CURRICULUM.md)) disusun paralel dengan progresi fonetik masing-masing; pada Vertical Slice Phase 3 dipilih huruf `A–E` untuk menguji ketiga mode bahasa sekaligus.
2. Ambang penguasaan (`0.85`, 2 sesi berbeda) akan dikalibrasi ulang saat uji coba bersama anak pada Phase 6/7.
