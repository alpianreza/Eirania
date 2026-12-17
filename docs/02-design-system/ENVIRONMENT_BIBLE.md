# EIRANIA — ENVIRONMENT BIBLE (PHASE 2.5)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-008` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `Art Director + 3D Artist + Colab Engineer` |
| **Tanggal** | `17 Desember 2026 (UTC+7)` |
| **Input** | [GDD](../01-foundation/02_GDD_Game_Design_Document.md), [LDD](../01-foundation/03_LDD_Learning_Design_Document.md), [Tech Arch](../01-foundation/04_Technical_Architecture.md), [Visual Direction](../01-foundation/05_Visual_Direction_Document.md), [Character System V2 Indonesia](./EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md), & konsep `art-source/environments/` |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\ENVIRONMENT_BIBLE.md` & 3 lembar visual `art-source/environments/*.jpg` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Tiga Lembar Konsep Visual 6 Dunia + Adventure Map (OK), `CP-2` Metrik Skala 1.00 m & Spec 6 Bioma (OK), `CP-3` Modular Kit, Budget Android & Pipeline Colab Ultra (OK) |
| **Validation Results** | `PASS` (QC `EIR-P2-QC-001` — 11.292 B pra-stamp, 3 lembar konsep terverifikasi, 0 model 3D final, 0 kebocoran sensitif) |

---

## 1. Visual North Star & Lembar Konsep Terverifikasi

**North Star Lingkungan:** *Tactile Storybook Diorama* — dunia fantasi **3D Stylized Cartoon** bersiluet membulat ramah balita (usia 2–7 tahun) dengan permukaan kayu, tanah liat halus, plester hangat, dan dedaunan *matte-satin* yang terasa seperti mainan edukatif premium yang hidup.

Tiga lembar referensi visual hasil pemeriksaan berada pada:
1. **Peta Kepulauan 6 Dunia (`Adventure Map`):** [world_overview_adventure_map.jpg](../../art-source/environments/world_overview_adventure_map.jpg)
2. **Konsep Dunia 1–3 (`W01`–`W03`):** [worlds_w01_w02_w03_concepts.jpg](../../art-source/environments/worlds_w01_w02_w03_concepts.jpg)
3. **Konsep Dunia 4–6 (`W04`–`W06`):** [worlds_w04_w05_w06_concepts.jpg](../../art-source/environments/worlds_w04_w05_w06_concepts.jpg)

> **Catatan Batasan:** Dokumen ini mengunci arah visual, metrik skala, dan budget teknis Phase 2.5. **Belum ada model 3D final (`.blend`, `.fbx`, `.glb`, `.gltf`)** yang dibuat sebelum pengguna menyetujui dokumen Phase 2.5–2.7 dan membuka tahap Vertical Slice Phase 3.

---

## 2. Metrik Skala Universal & Ergonomi Anak (Unity 1 Unit = 1 Meter)

Seluruh prop di enam dunia dikalibrasi terhadap tinggi seragam **4 karakter utama anak Indonesia (`CHAR_MC_BOY_01` `IB1`, `CHAR_MC_BOY_02` `IB3`, `CHAR_MC_GIRL_01` `IG1` kuncir kuda, `CHAR_MC_GIRL_02` `IG3` berhijab = `1.00 m` / `1:2.8` rasio kepala)** sebagaimana dirinci pada [Character System V2 Indonesia](./EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md):

| Elemen Lingkungan | Ukuran Acuan (Meter) | Rasio thd Karakter (`1.00 m`) | Alasan Ergonomi & Gameplay |
| :--- | :---: | :---: | :--- |
| **Tinggi 4 Karakter Utama (`CHAR_MC_BOY_01`..`GIRL_02`)** | `1.00 m` | `1.0x` | Referensi nol seluruh bioma (*shared base rig*) |
| **Lebar Jalur Eksplorasi Utama** | `2.20 – 3.00 m` | `2.2x – 3.0x` | Ruang tap-to-move nyaman untuk jari anak 2–7 thn |
| **Batu Pijakan / Ubin Huruf & Angka Interaktif** | Diameter `0.90 – 1.20 m` | `~1.0x` | Mudah diketuk di layar ponsel 20:9 maupun tablet 4:3 |
| **Meja Tunggul / Podium Belajar** | Tinggi `0.55 – 0.65 m` | `0.55x – 0.65x` | Sejajar dada-pinggang karakter (`0.40–0.65 m`) saat menunjuk |
| **Gerbang / Lengkungan Pohon / Pintu Kastil** | Tinggi bebas `1.90 – 2.30 m` | `>= 1.9x` | Memberi ruang nyaman kamera 3/4 isometrik |
| **Kanopi Pohon Hutan & Rimba** | Tinggi total `3.20 – 4.80 m` | `3.2x – 4.8x` | Membingkai area tanpa menutupi kepala karakter |
| **Sudut & Transisi Kamera** | Elevasi `32–38 deg` | Jarak `7.5–9.5 m` | Zoom halus `0.6 s` ease-out saat masuk arena mini-game |

---

## 3. Spesifikasi Adventure Map (`HUB_ADVENTURE_MAP`)

Mengacu pada [world_overview_adventure_map.jpg](../../art-source/environments/world_overview_adventure_map.jpg):
- **Struktur Kepulauan Terhubung:** Enam pulau bioma membulat mengelilingi **W03 Color Village** di pusat dan dihubungkan oleh jembatan kayu melengkung tanpa jurang curam atau rintangan mengancam.
- **Zona Belum Terbuka (Soft Mystery, Bukan Penjara):** Dunia yang belum dibuka ditutup kabut awan putih hangat mengapung (*soft cloud veil*) dengan siluet puncak landmark, bukan rantai besi, gembok hitam, atau petir gelap.
- **Navigasi Bilingual & Nama Kustom:** Papan nama bioma memanggil `Localization/{id-ID,en-US}/UI.json` dengan default pengantar `id-ID` + pembelajaran `en-US`; avatar miniatur penjelajah pada peta memakai karakter aktif (`IB1`, `IB3`, `IG1`, atau `IG3`) disertai label `{active_char_name}` jika diperlukan tanpa menyebut nama di 2 profil VO universal. *(Catatan: Visual 6 dunia tetap fantasi *storybook* universal agar selaras dan netral bagi seluruh 4 karakter anak Indonesia).*

---

## 4. Profil Detail Enam Dunia Pembelajaran (`W01`–`W06`)

Seluruh dunia menerapkan aturan warna **60–30–10** (60% permukaan nyaman mata, 30% struktur/prop sekunder, 10% aksen interaktif) sesuai [05_Visual_Direction_Document.md](../01-foundation/05_Visual_Direction_Document.md) dan token [eirania_color_tokens.json](./eirania_color_tokens.json).

### A. Ringkasan Material, Palet, Zona Belajar & Ambient Life

| World ID & Nama | Palet `60 / 30 / 10` | Material & Gaya Bentuk | 3 Zona Aktivitas Utama & Bilingual (`id-ID`/`en-US`) | Ambient Life & Efek |
| :--- | :--- | :--- | :--- | :--- |
| **`W01_LETTER_FOREST`** | `60%` `#68B684` (Sage)<br>`30%` `#D9B382` (Bark)<br>`10%` `#FFB703` (Glow) | Batang kayu *soft-bevel*, daun berkluster bulat, batu berlumut halus, lentera kertas hangat | 1. **Akar Huruf (`A–E` Vertical Slice Phase 3)**<br>2. **Lentera Fonik & Suku Kata**<br>3. **Jembatan Susun Kata Awal** | Kupu-kupu kuning, kunang-kunang hangat, riak UV sungai mini, goyang daun *vertex shader* |
| **`W02_NUMBER_ISLAND`** | `60%` `#48CAE4` (Lagoon)<br>`30%` `#F4DFB6` (Sand)<br>`10%` `#FF7B54` (Coral) | Pasir matte hangat, bambu bulat ikat rotan, air laguna jernih *stylized*, kerang pastel | 1. **Batu Kerang Hitung `1–20` / `1–100`**<br>2. **Jembatan Timbang & Tambah-Kurang**<br>3. **Dermaga Pola Angka & Perkalian Awal** | Ombak tepi pantai lembut, pohon kelapa bergoyang pelan, bintang laut statis/idle |
| **`W03_COLOR_VILLAGE`** | `60%` `#FDF8EE` (Plaster)<br>`30%` `#8ECAE6` (Sky)<br>`10%` `#FF5D8F` (Berry) | Plester dinding hangat, genteng sisik bulat, ubin geometri pastel, kayu cat ramah anak | 1. **Air Mancur Padu Warna & Bentuk** *(wajib beda ikon/pola untuk buta warna)*<br>2. **Kincir Pola Geometri**<br>3. **Pojok Gambar & Warnai Bebas** | Kincir angin pelangi berputar konstan pelan, air mancur gemericik, bendera festival berkibar |
| **`W04_ANIMAL_JUNGLE`** | `60%` `#4F9D69` (Jungle)<br>`30%` `#8D6E63` (Earth)<br>`10%` `#FFD166` (Mango) | Kanopi bertingkat teduh ramah (bukan gelap), jembatan kayu tanpa tali berantakan, buah tropis halus | 1. **Laguna Habitat & Suara Hewan**<br>2. **Kebun Buah, Sayur & Tumbuhan**<br>3. **Menara Cuaca & Bagian Tubuh** | Air terjun riak lembut, daun melayang perlahan, buah berkilau saat disentuh *(nol predator tajam)* |
| **`W05_PUZZLE_MOUNTAIN`** | `60%` `#7B8CDE` (Indigo)<br>`30%` `#EAEFF7` (Snow)<br>`10%` `#2EC4B6` (Crystal) | Batu alpen membulat halus, salju bertekstur felt lembut, rel lori kayu mainan, kristal tumpul bercahaya | 1. **Rel Urutan & Klasifikasi Lori**<br>2. **Pad Memori & Logika Ruang**<br>3. **Kristal Pola & Cari Perbedaan** | Kilau kristal lembut (< 2 Hz, tanpa strobo), serpihan salju jatuh lambat, kereta tambang berputar santai |
| **`W06_STORY_CASTLE`** | `60%` `#9B72CF` (Lavender)<br>`30%` `#FFF3D6` (Parchment)<br>`10%` `#F7B801` (Lantern) | Batu kastil lavender berujung bundar, kain panji lembut, jembatan buku cerita terbuka raksasa | 1. **Alun-Alun Cerita Interaktif & Pilih Alur**<br>2. **Panggung Dengar & Kosakata Bilingual**<br>3. **Perpustakaan Baca Kalimat & *Basic English*** | Lentera terbang lambat ke langit senja pastel, halaman buku bergerak lembut, partikel bintang hangat |

*(Catatan Karakter Pendamping: Setiap dunia diisi 1 **Supporting Character** orisinal — `SUP_W01` s.d. `SUP_W06` — yang membantu memberi demonstrasi tanpa menggantikan 4 karakter utama anak Indonesia `CHAR_MC_BOY_01`..`CHAR_MC_GIRL_02`. Nama serta lembar desain `SUP_W01..W06` akan diriset dan disetujui terpisah sebelum Phase 3/5.)*

---

## 5. Pencahayaan, Kontras Karakter & Keselamatan Sensori

1. **Rig Pencahayaan Mobile:** Maksimal **1 Directional Light** bersuhu hangat (`~4800K–5200K`) + *Baked Lightmap* + *Spherical Harmonics Ambient* agar bayangan selalu lembut dan *draw call* tetap ringan.
2. **Pemisahan Karakter Utama dari Latar:** Keempat karakter anak Indonesia (`IB1` ber-rompi `#5AAAE3`, `IB3` ber-peci `#1F2D4D` / koko `#52B788`, `IG1` kuncir kuda ber-jaket `#E87878`, `IG3` berhijab `#F5C752` / tunik `#2F989B`) memakai **stylized Fresnel rim light** lembut agar nilainya `15–20%` lebih terbaca di atas lantai rumput `#68B684`, pasir `#F4DFB6`, salju `#EAEFF7`, dan lantai kastil `#FFF3D6`.
3. **Kepatuhan Sensori Anak:** Dilarang kontras hitam pekat (`#000000`), bayangan gua mencekam, kilatan lampu `> 3 Hz`, serta pergerakan kamera cepat yang memicu pusing (*motion sickness*).

---

## 6. Modular Kit, Technical Budget (Android) & Pipeline Colab Ultra

| Parameter Teknis | Batas Maksimum Target | Strategi Implementasi Unity 6 LTS + URP |
| :--- | :--- | :--- |
| **Prop & Foliage Modular** | `150 – 1.200 tris` per objek | Gunakan kembali *kit* batu, semak, pagar, dan pohon dengan variasi rotasi/skala |
| **Hero Landmark Dunia** | `2.500 – 4.000 tris` (`LOD0`) | Terapkan `LOD0` (`100%`), `LOD1` (`~50%`), `LOD2` (`~25%`) untuk bangunan pusat & gerbang |
| **Total Scene Aktif** | `<= 60.000 – 90.000 tris` | *Static batching* + *SRP Batcher* + *GPU Instancing* untuk rumput bergoyang |
| **Draw Calls per Frame** | `<= 65 draw calls` | Gabungkan warna dasar melalui *Gradient Color Atlas* (`512x512`) & 1–2 material *trim sheet* |
| **Kompresi Tekstur Android** | **ASTC 6x6** (detail) / **ASTC 8x8** (atlas) | Nonaktifkan *Read/Write Enabled*; *mipmap* aktif untuk objek lingkungan |
| **Ukuran Paket Dunia** | `<= 60 – 90 MB` per dunia Addressables | Audio `.ogg` / `.mp3` bilingual offline + aset lingkungan dimuat on-demand lalu di-cache lokal |
| **Target Kinerja** | `>= 30 FPS` stabil (`60 FPS` di Hub) | Total memori runtime `<= 900 MB PSS` pada perangkat RAM 4 GB (Snapdragon 680 / Helio G85) |

### Peran Google Colab Ultra pada Pipeline Lingkungan
- **Batch Processing di Colab Ultra (`colab/`):** Otomatisasi *ambient occlusion / curvature map baking* untuk atlas batu & kayu, kompresi & validasi ukuran tekstur sebelum masuk Unity, *batch mesh decimation* (`LOD1`/`LOD2`) dengan verifikasi jumlah triangle, serta render *turntable preview* 360 derajat untuk QA visual.
- **Batasan Penting:** Google Colab Ultra bertindak sebagai **mesin komputasi aset cloud**, BUKAN pengganti **Unity 6 LTS Editor** lokal dan bukan lingkungan build APK/AAB final.

---

## 7. Keputusan Desain Belum Final (Terbuka untuk Review User)

1. **Riset & Desain `SUP_W01..SUP_W06`:** Pemilihan bentuk dan nama karakter pendamping orisinal tiap dunia (mengikuti prinsip *Originality First* tanpa nama lama yang sudah didepresiasi).
2. **Strategi Shader Warna Utama:** Pemakaian *Gradient Texture Atlas 512x512* vs *Vertex Color + Trim Sheet* akan diuji pada blok vertikal pertama `W01_LETTER_FOREST` (Phase 3) untuk mengonfirmasi penghematan *draw call* terendah.
3. **Strategi Loading Antar-Pulau:** Transisi `HUB_ADVENTURE_MAP` ke `W01` menggunakan transisi awan *crossfade* `<= 2,5 detik` agar batas *frame time* tetap stabil di perangkat 4 GB RAM.
