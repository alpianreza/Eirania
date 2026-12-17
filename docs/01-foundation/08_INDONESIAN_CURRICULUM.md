# EIRANIA — INDONESIAN CURRICULUM (`id-ID`)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-008` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Learning Designer` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Bilingual System Spec, Master Init (Bagian 4–5), & [LDD](./03_LDD_Learning_Design_Document.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\08_INDONESIAN_CURRICULUM.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Fonetik & Struktur `id-ID` (OK), `CP-2` Peta 6 Dunia per Usia (OK), `CP-3` Node Vertical Slice `A–E` (OK) |
| **Validation Results** | PASS — 5.312 bytes pra-finalisasi, 58 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [LDD](./03_LDD_Learning_Design_Document.md) | [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [English Curriculum](./09_ENGLISH_CURRICULUM.md) | [Bilingual Guidelines](./10_BILINGUAL_CONTENT_GUIDELINES.md)

---

## 1. Filosofi & Kekhasan Pedagogis Bahasa Indonesia

Kurikulum `id-ID` dirancang **asli untuk anak penutur/pelajar Bahasa Indonesia**, bukan terjemahan dari kurikulum berbahasa Inggris:
- **Transparansi Ortografi:** Bahasa Indonesia memiliki hubungan huruf-bunyi yang sangat konsisten (satu huruf umumnya mewakili satu bunyi fonem jelas), sehingga pengenalan membaca bertumpu pada **bunyi huruf + pola suku kata terbuka (`ba, bi, bu, be, bo`)**, bukan *sight word* hafalan seperti Bahasa Inggris.
- **Konteks Budaya & Lingkungan Indonesia:** Kosakata awal memprioritaskan objek nyata akrab anak di Indonesia (mis. *apel, bola, cicak, daun, ember, pisang, mangga, hujan, matahari*) dengan Bahasa Indonesia baku yang hangat dan alami (bukan bahasa kaku buku teks).

---

## 2. Progresi Bahasa Indonesia Berdasarkan Kelompok Usia

| Kelompok Usia | Fokus Literasi & Bahasa `id-ID` | Contoh Kompetensi Inti |
| :--- | :--- | :--- |
| **Usia 2–3 Tahun** | Pengenalan bunyi, kata benda tunggal konkret, dan merespons instruksi 2–4 kata | Menunjuk *merah, biru, bulat, kucing, apel, satu, dua*; meniru bunyi hewan & benda |
| **Usia 3–5 Tahun** | Pengenalan huruf A–Z (besar/kecil), bunyi fonetik Indonesia, suku kata terbuka (`KV`), kata 2 suku kata | Mencocokkan bunyi `/a/` dengan `A/a`, menyusun `ba-ju`, `bo-la`, berhitung `1–20` |
| **Usia 5–7 Tahun** | Konsonan rangkap (`ng`, `ny`, `kh`, `sy`), kata berimbuhan sederhana, membaca & menyusun kalimat pendek 3–5 kata, pemahaman cerita | Membaca *"Bola biru di taman"*, penjumlahan/pengurangan 1–100, menjawab siapa/apa/di mana dari cerita lisan |

---

## 3. Pemetaan Kurikulum `id-ID` di Enam Dunia

| Dunia | Fokus Kompetensi `id-ID` (Usia 2–7 Tahun) | Contoh Aktivitas & Materi Kunci |
| :--- | :--- | :--- |
| **`W01` Letter Forest** | Alfabet A–Z, besar/kecil, bunyi fonetik ID (`/a/, /bə/`), suku kata (`ba-bi-bu`), kata dasar, kalimat pendek | Cari huruf `A–E` di hutan, padankan suara `/b/` ke `B`, susun `ma-ta`, temukan benda berawalan `C` (*cicak/cangkir*) |
| **`W02` Number Island** | Bilangan *satu–seratus*, membilang konkret, perbandingan (*lebih banyak/lebih sedikit/sama*), tambah, kurang, perkalian berulang | Hitung buah pulau, pilih keranjang lebih banyak, gabungkan `3 + 2`, teka-teki loncatan `2, 4, 6` |
| **`W03` Color Village** | Warna primer/sekunder (*merah, kuning, biru, hijau, jingga, ungu*), bentuk geometri, pola warna-bentuk | Campur merah + kuning menjadi jingga, pasang atap segitiga, lanjutkan pola *bulat-kotak-bulat* |
| **`W04` Animal Jungle** | Nama & suara hewan Indonesia/dunia, bagian tumbuhan, buah & sayur lokal, cuaca (*cerah, hujan, berawan*), anggota tubuh | Tebak suara gajah/kucing, kelompokkan sayur vs buah, tunjuk bagian tubuh sesuai narasi |
| **`W05` Puzzle Mountain** | Instruksi klasifikasi, urutan kejadian (*pagi-siang-malam*, *kecil-sedang-besar*), memori visual, logika sebab-akibat | Urutkan pertumbuhan biji -> tunas -> pohon, temukan benda yang berbeda kategori |
| **`W06` Story Castle** | Kosakata cerita rakyat/fantasi ramah anak, pemahaman menyimak, membaca dialog pendek, pilihan alur cerita | Dengarkan cerita pendek (4–6 adegan), pilih reaksi tokoh yang ramah, jawab pertanyaan pemahaman |

---

## 4. Spesifikasi Kurikulum Vertical Slice (`W01` Huruf `A–E` — `id-ID`)

| `skill_id` | Target Huruf | Bunyi Fonetik ID | Kata & Objek Jangkar | Aktivitas Uji Phase 3 | Kriteria Lulus (`MASTERED`) |
| :--- | :---: | :---: | :--- | :--- | :--- |
| `LF.ALPHA.A` | `A / a` | `/a/` | **Apel** | Cari & cocokkan `A/a` dengan suara `/a/` | `mastery >= 0.85`, >= 3 benar tanpa hint di 2 sesi |
| `LF.ALPHA.B` | `B / b` | `/bə/` | **Bola** | Bedakan `B/b` vs distraktor `D/p`, padankan ke *Bola* | `mastery >= 0.85`, >= 3 benar tanpa hint di 2 sesi |
| `LF.ALPHA.C` | `C / c` | `/tʃə/` | **Cangkir** | Sentuh huruf `C/c` saat audio `/c/` terdengar | `mastery >= 0.85`, >= 3 benar tanpa hint di 2 sesi |
| `LF.ALPHA.D` | `D / d` | `/də/` | **Daun** | Bedakan `D/d` vs `B/b` dengan demo visual bentuk lengkung | `mastery >= 0.85`, >= 3 benar tanpa hint di 2 sesi |
| `LF.ALPHA.E` | `E / e` | `/ɛ/` / `/ə/` | **Ember** / **Elang** | Padankan suara vokal `E/e` dan lengkapi koleksi huruf `A–E` | `mastery >= 0.85`, >= 3 benar tanpa hint di 2 sesi |
