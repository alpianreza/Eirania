# EIRANIA — ENGLISH CURRICULUM (`en-US`)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-009` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Learning Designer` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Bilingual System Spec (Bagian 1, 3, 6, 7) & [LDD](./03_LDD_Learning_Design_Document.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\09_ENGLISH_CURRICULUM.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Progresi Phonics EN (OK), `CP-2` Peta 6 Dunia `en-US` (OK), `CP-3` Guardrail L1 & Node `A–E` (OK) |
| **Validation Results** | PASS — 5.112 bytes pra-finalisasi, 60 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [LDD](./03_LDD_Learning_Design_Document.md) | [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [Indonesian Curriculum](./08_INDONESIAN_CURRICULUM.md) | [Bilingual Guidelines](./10_BILINGUAL_CONTENT_GUIDELINES.md)

---

## 1. Filosofi & Guardrail Pedagogis (`en-US`)

Kurikulum English menggunakan **American English (`en-US`)** dengan progresi phonics mandiri (tidak disamakan dengan fonetik Indonesia):
1. **L1 Reading-Readiness Guardrail:** Sesuai Bagian 6 *Bilingual System Spec*, **dilarang memaksakan kemampuan membaca bahasa Inggris kepada anak yang masih belajar membaca dalam bahasa pertamanya**. Untuk usia 2–5 tahun (atau saat Mode Bilingual awal), pengenalan English berfokus pada **pendengaran (*listening*), bunyi kata, dan asosiasi objek visual**.
2. **Perbedaan Sistem Fonetik:** Dalam Bahasa Inggris, nama huruf (`A` = */eɪ/*) berbeda dari bunyi pendek (*short vowel* `a` = */æ/* seperti *Apple*), dan huruf `C` bisa berbunyi */k/* (*Cat*) atau */s/*. Progresi dirancang bertahap agar tidak membingungkan anak.

---

## 2. Progresi Bahasa Inggris Berdasarkan Kelompok Usia

| Kelompok Usia | Fokus Pembelajaran `en-US` | Batasan & Pendekatan |
| :--- | :--- | :--- |
| **Usia 2–3 Tahun** | *Oral & sensory vocabulary*: kata benda tunggal konkret, warna, hewan, angka `1–5` | 100% mendengar suara & sentuh gambar (*Apple, Cat, Red, One*); nol tuntutan membaca huruf Inggris |
| **Usia 3–5 Tahun** | Pengenalan huruf A–Z (nama & bunyi *phonics* dasar: *short vowels* & konsonan awal), kosakata sehari-hari, perbandingan ID–EN | Audio + gambar + huruf; kenalkan bunyi huruf awal secara bermain (*A says /æ/ for Apple*) |
| **Usia 5–7 Tahun** | Kata *CVC* (*cat, dog, sun, hat*), *sight words* sederhana (*the, is, a, my*), frasa/kalimat pendek, & percakapan dasar | Membaca kata/kalimat EN pendek hanya setelah anak nyaman mengenali dasar membaca atau memilih Mode B (`EN_ONLY`) |

---

## 3. Pemetaan Kurikulum `en-US` di Enam Dunia

| Dunia | Fokus Kompetensi `en-US` | Contoh Aktivitas & Kosakata Inti |
| :--- | :--- | :--- |
| **`W01` Letter Forest** | *Letter names*, *short vowel & consonant phonics*, kata *CVC*, pencocokan bunyi-huruf-objek | *Find the letter A*, cocokkan bunyi */b/* ke *Ball*, susun kata 3 huruf (*C-A-T*) |
| **`W02` Number Island** | *Numbers 1–100*, *counting*, *more/less/equal*, *addition/subtraction*, *skip counting* | *"Count three coconuts!"*, bandingkan *"Which basket has more?"* |
| **`W03` Color Village** | *Primary/secondary colors*, *basic 2D/3D shapes*, *pattern & creative prompts* | *"Tap the red circle"*, *mix blue and yellow*, *complete the star-square pattern* |
| **`W04` Animal Jungle** | *Animals & sounds*, *habitats*, *fruits, vegetables, plants, weather, body parts* | *"Which animal says meow?"*, kelompokkan *fruits vs vegetables*, *"It is sunny!"* |
| **`W05` Puzzle Mountain** | *Memory, sequencing (first/next/last), odd-one-out, spatial direction (up/down/left/right)* | Ikuti instruksi suara pendek (*"Put the big crystal on top"*), permainan memori kata-gambar |
| **`W06` Story Castle** | *Interactive short stories*, *listening comprehension*, *everyday greetings & polite phrases* | *"Good morning!"*, *"Thank you!"*, pilih lanjutan cerita & jawab pertanyaan audio singkat |

---

## 4. Spesifikasi Kurikulum Vertical Slice (`W01` Huruf `A–E` — `en-US`)

| `skill_id` (`locale=en-US`) | Target Huruf | Bunyi Phonics `en-US` | Kata Jangkar (`en-US`) | Padanan Bilingual (`id-ID` <-> `en-US`) |
| :--- | :---: | :--- | :--- | :--- |
| `LF.ALPHA.A` | `A / a` | `/æ/` (*short a*) | **Apple** | *Apel* <-> *Apple* |
| `LF.ALPHA.B` | `B / b` | `/b/` | **Ball** | *Bola* <-> *Ball* |
| `LF.ALPHA.C` | `C / c` | `/k/` (*hard c*) | **Cat** | *Kucing* <-> *Cat* *(dicocokkan via gambar, bukan abjad literal)* |
| `LF.ALPHA.D` | `D / d` | `/d/` | **Duck** | *Bebek* <-> *Duck* *(padanan visual konsep hewan)* |
| `LF.ALPHA.E` | `E / e` | `/ɛ/` (*short e*) | **Egg** | *Telur* <-> *Egg* |

*(Catatan: Perhatikan pada huruf `C` — `Cangkir` vs `Cat`, `D` — `Daun` vs `Duck`, `E` — `Ember` vs `Egg`, setiap bahasa memakai kata jangkar yang alami secara fonetik di bahasa tersebut, sementara pada Mode Bilingual perbandingan kosakata mengacu pada kategori objek yang sama seperti `Apel <-> Apple`, `Kucing <-> Cat`, `Merah <-> Red`.)*
