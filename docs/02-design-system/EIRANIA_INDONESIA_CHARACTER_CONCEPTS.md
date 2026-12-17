# EIRANIA — KONSEP KARAKTER INDONESIA & STRATEGI BAHASA (DRAFT EKSPLORASI)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-011` |
| **Status** | `APPROVED AS BASIS FOR V2 (IB1, IB3, IG1, IG3)` |
| **Assigned Agent** | `Character Designer + Art Director + Learning Designer` |
| **Tanggal** | `17 Desember 2026 (UTC+7)` |
| **Input** | Arahan user (*fokus Indonesia, multi-pilihan karakter termasuk hijab, fokus Bahasa Indonesia sambil belajar Bahasa Inggris*), [UI Design System](./UI_DESIGN_SYSTEM.md), [Color System](./COLOR_SYSTEM.md), [Visual Direction](../01-foundation/05_Visual_Direction_Document.md), [Bilingual Arch](../01-foundation/07_BILINGUAL_LANGUAGE_ARCHITECTURE.md), & web screening awal |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\EIRANIA_INDONESIA_CHARACTER_CONCEPTS.md` & 3 gambar `art-source/concepts-indonesia/*.jpg` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Tiga Lembar Konsep Visual Indonesia + Preview Pilih Karakter (OK), `CP-2` Roster Inklusif 4 vs 3 Karakter & Catatan Hijab 3D (OK), `CP-3` Screening Saran Nama & Strategi Indonesia-First + Belajar Inggris (OK) |
| **Validation Results** | `PASS` (QC `EIR-P2-011` — 14.338 B pra-stamp, 3 konsep visual baru terverifikasi, 0 model 3D final, 0 kebocoran sensitif) |

---

## 1. Ringkasan Arah Baru & Status Non-Destruktif

Dokumen ini merespons penyesuaian arah produk menjadi **fokus pasar keluarga Indonesia**, menghadirkan **pilihan karakter anak Indonesia yang lebih inklusif (termasuk opsi karakter perempuan berhijab)**, serta menata pengalaman bahasa **Indonesia-First + Belajar Bahasa Inggris**.

- **Status Eksplorasi Non-Destruktif:** Dokumen `GEMINI.md`, `docs/01-foundation/*`, `EIRANIA_CHARACTER_*.md`, `ENVIRONMENT_BIBLE.md`, `COLOR_SYSTEM.md`, dan `UI_DESIGN_SYSTEM.md` **belum diubah** pada tahap ini hingga Anda memilih kode karakter final.
- **Belum Ada Model 3D Final:** Seluruh visual masih berupa konsep 2D di `art-source/concepts-indonesia/` (zero `.blend`, `.fbx`, `.glb`, `.gltf`).

### Referensi Visual Terverifikasi
1. **5 Konsep Anak Laki-Laki Indonesia (`IB1`–`IB5`):** [mc_indonesia_boys_ib1_ib5.jpg](../../art-source/concepts-indonesia/mc_indonesia_boys_ib1_ib5.jpg)
2. **5 Konsep Anak Perempuan Indonesia (`IG1`–`IG5`):** [mc_indonesia_girls_ig1_ig5.jpg](../../art-source/concepts-indonesia/mc_indonesia_girls_ig1_ig5.jpg)
3. **Preview Layar Pilih 4 Karakter & Arah Bahasa:** [ui_character_select_4char_preview.jpg](../../art-source/concepts-indonesia/ui_character_select_4char_preview.jpg)

---

## 2. Lima Konsep Anak Laki-Laki Indonesia (`IB1`–`IB5`)

Seluruh desain memiliki tinggi setara (`1.00 m` / proporsi kepala *stylized* ramah balita `1:2.8`), warna kulit Nusantara hangat, siluet membulat, dan kemampuan belajar 100% setara.

| Kode | Peran Roster Usulan | Ciri Visual & Aksen Nusantara | Palet Warna Utama | Kepribadian Singkat |
| :---: | :--- | :--- | :--- | :--- |
| **`IB1`** | **`CHAR_MC_BOY_01`** *(Adaptasi B2)* | Sawo matang hangat, rambut hitam bergelombang, *aviator goggles* di dahi, rompi *quilted* biru langit berlis tenun/batik geometris halus, jogger zaitun, kompas pinggang, bot cokelat | `#5AAAE3`, `#EAB85C`, `#7A8948`, `#78563E` | Pemberani, penuh rasa ingin tahu, penjelajah utama yang familier |
| **`IB2`** | Alternatif `BOY_01` | Rambut hitam belah samping santai, syal bandana kecil batik biru-emas, rompi biru-toska & kemeja krem, celana cargo selutut zaitun, kompas dada | `#3AA6E8`, `#F8F1DE`, `#7A8948` | Santai, ramah, gesit menyapa teman baru di pantai maupun hutan |
| **`IB3`** | **`CHAR_MC_BOY_02`** *(Peci Kasual)* | Memakai **peci/kopiah navy lembut membulat** berpin bintang-kompas emas kecil, kemeja *koko-adventure* lengan pendek hijau meadow beraksen bordir Nusantara, jogger khaki, tas selempang cokelat | `#1F2D4D`, `#52B788`, `#FFB703`, `#F8F1DE` | Sopan, ceria, penuh empati, cocok merepresentasikan keluarga Muslim Indonesia |
| **`IB4`** | Alternatif `BOY_02` | Kulit cokelat hangat Indonesia Timur, rambut ikal keriting lembut bervolume, rompi terakota-koral beraksen motif tenun ikat, celana pendek teal, ransel kecil | `#E87B5A`, `#2F989B`, `#F8F1DE` | Antusias, ekspresif, merepresentasikan keragaman anak Nusantara |
| **`IB5`** | Alternatif `BOY_02` | Memakai *iket* kepala petualang modern biru-indigo bermotif batik lembut, kaos raglan mustard-krem, *overall* denim pendek, kompas pinggang | `#1F2D4D`, `#EAB85C`, `#5AAAE3` | Kreatif, suka merakit pola & memecahkan teka-teki |

---

## 3. Lima Konsep Anak Perempuan Indonesia (`IG1`–`IG5` — Non-Hijab & Berhijab)

Seluruh variasi menjaga kejelasan ekspresi mata, siluet bahu bersih untuk animasi anak usia 4–6 tahun, serta membagi representasi non-hijab dan berhijab secara setara tanpa perbedaan tingkat pelajaran.

| Kode | Kategori & Peran Usulan | Ciri Visual, Hijab / Rambut & Aksen Nusantara | Palet Warna Utama | Catatan Kesesuaian 3D & Kepribadian |
| :---: | :--- | :--- | :--- | :--- |
| **`IG1`** | **Non-Hijab** (`CHAR_MC_GIRL_01` — *Adaptasi G1*) | Sawo matang hangat, rambut hitam/cokelat tua **dikuncir kuda (*ponytail*) rapi** berponi tipis dengan pita kuning bermotif titik Nusantara, jaket koral-berry di atas kaos krem, celana cargo teal + legging abu pendek, tas kompas emas | `#F5C752`, `#E87878`, `#2F989B`, `#4A4F55` | Kuncir kuda satu & pita kuning memberi siluet lincah khas anak Indonesia serta mudah dibedakan dari kepang dua `IG2` |
| **`IG2`** | **Non-Hijab** *(Alternatif `GIRL_01`)* | Kuning langsat hangat, dua kepang pendek berjepit bunga melati/kuning, rompi biru pastel bermotif tenun halus, jogger berry lembut, tas pinggang | `#8ECAE6`, `#FF6B8B`, `#FFB703` | Lembut, komunikatif, memadukan gaya keseharian anak sekolah Indonesia |
| **`IG3`** | **Berhijab** (`CHAR_MC_GIRL_02` — *Sporty Kuning/Toska*) | Sawo matang hangat, **hijab instan anak (*bergo*) membulat kuning-mustard** rapi menutup rambut & leher berpin bintang emas, tunik petualang lengan panjang sopan teal berlis batik, jogger krem, tas kompas | `#F5C752`, `#2F989B`, `#F8F1DE` | **Paling ideal untuk 3D Mobile:** siluet *bergo* rapat ke bahu sehingga bebas *clipping* saat melompat/berlari |
| **`IG4`** | **Berhijab** *(Alternatif `GIRL_02`)* | Sawo matang hangat, **hijab instan koral-berry** berlis krem membulat & pin kompas, rompi biru langit di atas atasan lengan panjang krem-kuning, jogger olive, ransel | `#E87878`, `#5AAAE3`, `#7A8948`, `#FFF9EF` | Energik & ekspresif; kontras topi-vest tetap tinggi di seluruh latar 6 dunia |
| **`IG5`** | **Berhijab** *(Alternatif `GIRL_02`)* | Kuning langsat hangat, **hijab instan lavender lembut** berpita kecil samping kuning, tunik lengan panjang meadow green berlis tenun di hem bawah, celana krem | `#9B72CF`, `#52B788`, `#FFB703`, `#FFF9EF` | Tenang, imajinatif, sangat serasi dengan suasana dongeng `W01` & `W06` |

### Prinsip Desain Hijab Anak untuk Animasi 3D Android
- **Model *Bergo* Instan Membulat:** Dipilih bentuk hijab anak selutut dagu/bahu yang bersih (tanpa selendang panjang menjuntai tipis) agar tidak membutuhkan simulasi kain mahal di Android kelas menengah serta tetap terlihat nyaman, sopan, dan *playful* bagi anak usia 2–7 tahun.
- **Keterbacaan Emosi 7 Ekspresi:** Bingkai wajah *bergo* membulat memberi ruang penuh bagi alis, mata ekspresif, pipi, dan mulut saat *lip-sync* `id-ID` dan `en-US`.

---

## 4. Rekomendasi Roster Pilihan & Dampak Arsitektur

1. **Rekomendasi Utama — Opsi A (4 Karakter: `IB1` + `IB3` + `IG1` + `IG3`):**
   - `IB1` (`CHAR_MC_BOY_01`): Penjelajah goggles adaptasi `B2` bernuansa Indonesia.
   - `IB3` (`CHAR_MC_BOY_02`): Penjelajah berkopiah/peci santai dan koko-adventure hijau meadow.
   - `IG1` (`CHAR_MC_GIRL_01`): Penjelajah non-hijab adaptasi `G1` bernuansa Nusantara.
   - `IG3` (`CHAR_MC_GIRL_02`): Penjelajah berhijab kuning-mustard & tunik teal (*hijab-inclusive*).
2. **Alternatif Ringkas — Opsi B (3 Karakter: `IB1` + `IG1` + `IG3`):**
   - Dipilih jika Anda ingin mempercepat beban produksi aset 3D karakter awal pada Phase 3 (1 laki-laki + 1 perempuan non-hijab + 1 perempuan berhijab).
3. **Efisiensi Teknis & Kesetaraan:**
   - Keempat karakter berbagi **1 kerangka tulang dasar (*shared rig* `1.00 m` / `1:2.8`)** dan seluruh klip animasi inti (`Idle..Celebrating`).
   - Audio VO offline tetap cukup memakai **2 profil suara universal** (suara laki-laki & suara perempuan untuk `id-ID` serta `en-US`), dengan *custom character naming* tampil secara dinamis di UI & subtitle.
   - Jika disetujui pada sinkronisasi berikutnya, tabel SQLite `child_character_names` diperluas mendukung hingga 4 `character_id` kanonik (`CHAR_MC_BOY_01`, `CHAR_MC_BOY_02`, `CHAR_MC_GIRL_01`, `CHAR_MC_GIRL_02`) secara independen.

---

## 5. Screening Awal Saran Nama Opsional Indonesia (Tanpa Mengunci Nama)

Sesuai sistem **Custom Character Naming**, orang tua bebas mengetik nama sendiri (`1–16` karakter), memilih saran opsional, atau memakai *fallback* universal (`"Sahabat"` / `"Friend"`). Berikut hasil pengecekan awal lintas web/YouTube/produk anak Indonesia terhadap kandidat nama Nusantara *(bukan klaim bebas merek dagang resmi; audit DJKI & WIPO tetap wajib sebelum rilis komersial)*:

### A. Kandidat Ditolak karena Tabrakan Nyata di Ekosistem Anak Indonesia
- **`Banyu` & `Ranu`:** Sudah dipakai secara langsung sebagai tokoh serial animasi edukasi anak Indonesia **"Banyu dan Ranu"** di YouTube (huruf, angka, warna, sains alam).
- **`Mizan`:** Sudah menjadi merek penerbit buku & media edukasi anak sangat besar di Indonesia (**PT Mizan Publika / Halo Balita**).
- **`Pijar`:** Digunakan oleh platform pendidikan nasional **Pijar Belajar** (Telkom) serta animasi edukasi lokal di YouTube.

### B. Kandidat dengan Catatan Risiko Sedang (Perlu Hati-Hati / Alternatif)
- **`Kinara`:** Ditemukan penggunaan edukasi anak/lagu anak di YouTube (*Kamar Kinara*).
- **`Salma`:** Muncul pada media kuis/animasi edukasi anak lokal (*Syaamil Salma*).
- **`Nafisa`:** Kerap muncul pada nama kreator & produk mainan edukasi lokal.
- **`Arum` & `Nira`:** `Arum` terkait dengan *Arum Project* (permainan kartu edukasi lokal); `Nira` dipakai pada karya tugas akhir game 2D *Nira: Tiga Kunci* serta beberapa media ajar PGSD/PAUD.

### C. Kandidat Saran Opsional Awal (Prioritas Review Orang Tua)
- **Kandidat Laki-Laki:** **`Daru`**, **`Danis`**, **`Karsa`** *(catatan: novel dewasa "Aroma Karsa" berbeda kategori anak, perlu verifikasi kelas DJKI 9/41/42 bila dipilih)* — serta opsi lama **`Narelo`** tetap dapat dipertahankan bila disukai.
- **Kandidat Perempuan (Non-Hijab & Berhijab):** **`Kinasih`**, **`Shafia`**, **`Nadhira`**, atau **`Arum`** / **`Nira`** (dengan catatan evaluasi kelas merek di atas) — serta opsi lama **`Talina`** tetap tersedia sebagai pilihan.
- *Catatan:* Semua nama di atas hanya **saran opsional**. Anda juga dapat mengusulkan nama pilihan sendiri untuk menjadi saran default.

---

## 6. Strategi Bahasa: Indonesia-First + Belajar Bahasa Inggris

Mengikuti arahan *"fokus ke Indonesia, tapi anak bisa belajar Bahasa Inggris dari aplikasinya"*, konfigurasi default diselaraskan menjadi:

1. **Bahasa Pengantar Utama (`ui_locale = 'id-ID'`, `language_mode = 'BILINGUAL'` — *Indonesia + Belajar Inggris*):**
   - Seluruh layar pembuka, menu pilih karakter (`"Pilih Sahabat Petualanganmu!"`), tombol anak (`"Ayo Mulai!"`), onboarding orang tua, Parent Dashboard, serta instruksi utama disampaikan dalam **Bahasa Indonesia yang hangat dan alami**.
   - **Pengenalan Bahasa Inggris Terstruktur (`en-US`):** Materi *English* disajikan secara terpandu per objek/kartu kosakata/frasa (bukan kalimat gado-gado dalam satu instruksi) dengan tombol/segmen banding audio ID vs EN (mis. Indonesia: *"Apel"* -> English: *"Apple"*).
2. **Tetap Memakai 2 Suara Native Terpisah Offline:**
   - Suara `id-ID` diisi penutur asli Indonesia; setiap pelafalan kosakata/frasa Bahasa Inggris diisi penutur asli `en-US` yang jernih dan 100% berjalan **offline** tanpa *live online TTS*.
3. **Progresi Belajar Bahasa Inggris Menurut Usia:**

| Kelompok Usia | Fokus Bahasa Indonesia (`id-ID`) | Porsi Belajar Bahasa Inggris (`en-US`) | Contoh Aktivitas Terstruktur |
| :--- | :--- | :--- | :--- |
| **2–3 Tahun (`TIER_A`)** | Instruksi pendek, warna, bentuk, suara hewan, angka awal | Pengenalan kata tunggal konkret berdampingan visual & suara (`Red`, `Apple`, `Cat`, `One`) | Ketuk gambar buah -> dengar *"Apel!"* -> ketuk ikon speaker EN -> dengar *"Apple!"* |
| **3–5 Tahun (`TIER_B`)** | Huruf A–Z, fonik ID, suku kata, berhitung, pola sederhana | Kosakata tematik harian (angka, warna, hewan, cuaca, bagian tubuh) + sapaan dasar (*Hello, Good Job*) | Mencocokkan suara kata Inggris dengan benda di `W03` & `W04` tanpa menekan baca huruf Inggris terlalu dini |
| **5–7 Tahun (`TIER_C`)** | Membaca kalimat pendek, tambah-kurang-kali awal, logika | Frasa pendek, instruksi dengar-pilih kalimat sederhana, & dialog cerita *Basic English* di `W06 Story Castle` | Memilih alur cerita pendek bilingual & memahami kalimat sederhana Bahasa Inggris |

*(Mode murni `Bahasa Indonesia` dan `English (US)` tetap tersedia sebagai pilihan terpisah di Parent Dashboard tanpa pernah mereset progres belajar anak di SQLite).*

---

## 7. Keputusan Menunggu Persetujuan Anda Sebelum Tahap Sinkronisasi

Mohon konfirmasi Anda atas 4 poin berikut sebelum AGY memperbarui dokumen fondasi, menyusun *Character Bible* & *Turnaround* versi final, serta memutakhirkan *UI Design System*:
1. **Roster Karakter Utama:** Pilih **Opsi A (4 karakter: `IB1` + `IB3` + `IG1` + `IG3`)** atau **Opsi B (3 karakter: `IB1` + `IG1` + `IG3`)**, atau ada kombinasi kode lain dari `IB1`–`IB5` & `IG1`–`IG5` (misalnya mengganti `IB3` dengan `IB4`/`IB5` atau memilih `IG4`/`IG5`)?
2. **Saran Nama Opsional Default:** Pilih kombinasi saran nama Indonesia (misalnya dari `Daru / Danis / Karsa` & `Kinasih / Shafia / Nadhira`), pertahankan `Narelo / Talina`, atau berikan nama saran khusus pilihan Anda *(semuanya tetap fleksibel lewat Custom Character Naming)*?
3. **Arah Bahasa:** Setuju menjadikan **`Indonesia-First + Belajar Inggris` (`id-ID` pengantar utama + modul kosakata/frasa `en-US` berurutan)** sebagai mode default resmi di `01`–`11`?
4. **Cakupan Dunia (`ENVIRONMENT_BIBLE.md`):** Biarkan 6 dunia bergaya fantasi storybook universal seperti sekarang, **atau** tambahkan sentuhan flora/arsitektur Nusantara ringan di pembaruan dokumen berikutnya?
