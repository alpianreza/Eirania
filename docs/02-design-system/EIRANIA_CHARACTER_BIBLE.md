# EIRANIA — CHARACTER BIBLE (PHASE 2.4)

> **[SUPERSEDED BY V2 — ARCHIVED]:** Dokumen V1 ini disimpan sebagai arsip historis (aset visual dipindahkan ke `art-source/_archive/`). Acuan aktif terbaru: [EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md](./EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md).

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-003` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `Character Designer & Art Director` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Master Init (Bagian 6–8), Bilingual System, [Naming Research](./EIRANIA_CHARACTER_NAMING_RESEARCH.md), [Concepts](./EIRANIA_CHARACTER_CONCEPTS.md), & pilihan user (`Narelo`/`Talina` + custom naming, `B2`/`G1`) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\EIRANIA_CHARACTER_BIBLE.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Penamaan Kustom & Validasi HKI (OK), `CP-2` Profil Lengkap B2 & G1 (OK), `CP-3` Anatomi, HEX, Material, Bilingual & 6 Dunia (OK) |
| **Validation Results** | PASS — 14.446 bytes pra-finalisasi, 128 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Turnaround](./EIRANIA_CHARACTER_TURNAROUND.md) | [Expression Guide](./EIRANIA_CHARACTER_EXPRESSION_GUIDE.md) | [Animation Guide](./EIRANIA_CHARACTER_ANIMATION_GUIDE.md) | [Asset Spec](./EIRANIA_CHARACTER_ASSET_SPEC.md) | [Concepts](./EIRANIA_CHARACTER_CONCEPTS.md) | [Audio & Voice](../01-foundation/11_AUDIO_AND_VOICE_DIRECTION.md)

---

## 1. Sistem Penamaan Kustom, Nama Default Opsional & Validasi HKI

Sesuai keputusan pengguna pada Gate 2.3–2.4, EIRANIA menerapkan **Sistem Penamaan Kustom oleh Orang Tua/Anak (*Custom Character Naming*)** dengan **`Narelo`** dan **`Talina`** sebagai **nama saran/default opsional**:

### A. Mekanisme Penamaan di Dalam Game (`child_profiles.nickname`)
- **Bebas Dinamai Pengguna:** Saat membuat profil, orang tua (atau anak didampingi orang tua) dapat mengetik nama panggilan pilihan mereka sendiri (maks. 16 karakter, filter kata tidak pantas offline, tanpa mengunggah PII hukum ke server sesuai COPPA).
- **Default Opsional & Fallback:** Kolom isian menawarkan placeholder/pra-isi opsional **`Narelo`** (untuk karakter anak laki-laki `CHAR_MC_BOY`) dan **`Talina`** (untuk karakter anak perempuan `CHAR_MC_GIRL`). Jika dikosongkan tanpa input, sapaan fallback adalah **`"Sahabat"`** (`id-ID`) atau **`"Friend"`** (`en-US`).
- **Dampak Teknis Audio Offline (`id-ID` + `en-US`):**
  - Teks UI & *subtitle* memakai token dinamis `{player_name}` (contoh: *"Ayo cari huruf A, {player_name}!"*).
  - **Voice-Over (VO) offline TIDAK BOLEH men-hardcode nama karakter atau memanggil TTS online** — seluruh klip audio memakai sapaan universal hangat (contoh `id-ID`: *"Halo, petualang cilik!"* / *"Ayo kita coba bersama!"*; `en-US`: *"Hi there, little explorer!"* / *"Let's try it together!"*).

### B. Ringkasan Validasi Ulang & Risiko HKI (`Narelo` & `Talina`)

| Nama Default Opsional | Pelafalan (`id-ID` / `en-US`) | Temuan Validasi Ulang Terverifikasi | Tingkat Risiko | Mitigasi Produk & Hukum |
| :--- | :--- | :--- | :---: | :--- |
| **`Narelo`** (`CHAR_MC_BOY`) | `id-ID`: `/na.re.lo/` (`NA-re-lo`)<br>`en-US`: `/nəˈrɛloʊ/` | • **`narelo.es` (Narelo Europe S.L., Marbella, Spanyol):** klub keluarga & alam anak **usia 0–8 tahun** berencana ekspansi ke Madrid/Mallorca (irisan kuat tema & usia).<br>• **`na Relo` (`@naRelo1`/`@naRelo2`):** grup musik cover Jepang di YouTube.<br>• **Tagalog:** frasa `"na relo"` (*memakai/punya jam tangan*, netral).<br>• **Google Play / App Store / Steam / USPTO exact:** tidak ditemukan app/game/merek exact dominan. | **`SEDANG–TINGGI`** *(jika standalone di UE Kelas 41)* / **`RENDAH–SEDANG`** *(di ID & AS)* | **`EIRANIA`** adalah satu-satunya merek aplikasi utama. Karena `Narelo` hanya default opsional yang dapat diubah orang tua, paparan konflik langsung berkurang drastis. Tetap wajib cek manual [EUIPO](https://euipo.europa.eu), [PDKI DJKI](https://pdki-indonesia.dgip.go.id), & [WIPO](https://branddb.wipo.int) sebelum memakai nama ini sebagai merek mandiri di Eropa/merchandise. |
| **`Talina`** (`CHAR_MC_GIRL`) | `id-ID`: `/ta.li.na/` (`TA-li-na`)<br>`en-US`: `/təˈliːnə/` | • **`Taluna Bedtime Magic`:** app cerita tidur anak AI di Play/App Store (kemiripan 1 huruf vokal).<br>• **`Talino Tales` (YouTube anak 3–8 thn):** karakter fabel rubah *Talina the Fox*.<br>• **Game & Buku:** hero *Talina* (*Eternal Arena*, NetEase non-anak); novel *Talina in the Tower* (M. Lovric).<br>• **USPTO:** pendaftaran hanya di kelas non-game (*Talina Green* tanaman, *Talina Lumiere* lilin *abandoned*, *Talina* krim pereda nyeri). | **`SEDANG`** | Sama seperti `Narelo`, tidak diklaim sebagai merek produk berdiri sendiri; cek manual PDKI/WIPO/USPTO wajib sebelum ekspansi serial atau *merchandise* Kelas 25/28/41. |

---

## 2. Profil Karakter Utama (Identitas, Latar Belakang & Kesetaraan)

### A. `CHAR_MC_BOY` — Basis Visual `B2` (Default Opsional: **Narelo**)
- **Jenis & Usia Visual:** Anak laki-laki manusia, usia visual **4–6 tahun** (tinggi model acuan `1.00 m`).
- **Kepribadian & Sifat:** **Pemberani, penuh rasa ingin tahu (*penasaran*), cerdas, dan suka menjelajah.** Berani melangkah duluan memeriksa hal baru, tetapi selalu menunggu dan menyemangati pemain ketika menemukan teka-teki.
- **Kebiasaan Khas:** Sering merapikan *aviator goggles* di dahi ketika berpikir, memutar kompas pinggang saat hendak berangkat ke dunia baru, dan melompat antusias ketika menemukan petunjuk.
- **Latar Belakang Cerita:** Seorang penjelajah cilik yang mewarisi kompas bintang tua bercahaya dan sepasang *goggles* petualang dari kotak cerita keluarganya; setiap kali kompas berpendar, gerbang menuju enam pulau belajar EIRANIA terbuka.
- **Peran di EIRANIA:** Avatar pilihan pemain dan pemandu petualangan interaktif yang mencontohkan keberanian mencoba hal baru tanpa takut keliru.

### B. `CHAR_MC_GIRL` — Basis Visual `G1` (Default Opsional: **Talina**)
- **Jenis & Usia Visual:** Anak perempuan manusia, usia visual **4–6 tahun** (tinggi model acuan sama persis: `1.00 m`).
- **Kepribadian & Sifat:** **Kreatif, ceria, penuh rasa ingin tahu, dan suka menemukan hal baru.** Gemar memperhatikan detail kecil (warna, bunyi, pola, dan cerita tersembunyi) serta merayakan setiap usaha sekecil apa pun.
- **Kebiasaan Khas:** Mengetuk ringan tas kompas selempangnya sambil berpose ingin tahu, menggerakkan kepala sehingga *twin puff buns* memantul lucu, dan bertepuk tangan gembira saat anak menjawab.
- **Latar Belakang Cerita:** Seorang pencipta dan penemu cilik yang membawa buku sketsa serta tas kompas ajaib untuk mengumpulkan huruf, warna, nada, dan dongeng dari seluruh penjuru dunia EIRANIA.
- **Peran di EIRANIA:** Avatar pilihan pemain dan pemandu petualangan yang mencontohkan kegembiraan berkarya, mengamati, dan bercerita.

### C. Hubungan, Dinamika & Kesetaraan Gender Mutlak
- **Dinamika Sahabat Petualang:** Keduanya adalah **sahabat sebaya yang saling melengkapi** — satu karakter menemani pemain sebagai avatar aktif, sementara karakter lainnya dapat muncul sebagai teman penyambut di *Adventure Map*, adegan cerita *Story Castle*, atau selebrasi pencapaian.
- **100% Setara Tanpa Stereotip Gender:** Tidak ada satu pun aktivitas literasi, matematika, warna, alam, logika, atau cerita yang dibatasi atau diberi bonus berbeda antara `CHAR_MC_BOY` dan `CHAR_MC_GIRL`. Seluruh 6 dunia (`W01`–`W06`) terbuka identik dengan dialog edukasi setara.

---

## 3. Proporsi Tubuh & Anatomi Stylized 3D

| Parameter Anatomi | Spesifikasi Standar (`CHAR_MC_BOY` & `CHAR_MC_GIRL`) | Catatan Produksi 3D |
| :--- | :--- | :--- |
| **Tinggi Total (`100%`)** | **`1.00 meter`** (Unity world unit `1 unit = 1m`) | Keduanya **setinggi sama persis** agar animasi interaksi dan hitbox sentuh identik. |
| **Rasio Kepala : Tubuh** | **~1 : 2.8** (*head height* `~0.35 m`, *body+legs* `~0.65 m`) | Memberikan kesan ramah usia 4–6 tahun sekaligus membuat ekspresi wajah terbaca di layar ponsel. |
| **Wajah & Mata** | Mata besar membulat di 45% bagian bawah wajah; jarak antar mata ~1 lebar mata; hidung kecil lembut membulat (*button nose*); telinga bulat di ketinggian mata–hidung | Iris besar berkilau (*catchlight* putih hangat) tanpa sudut tajam atau kesan *uncanny*. |
| **Rambut** | **`B2`:** Gumpalan helai tebal bergelombang membingkai wajah (*chunky sculpted locks*)<br>**`G1`:** Poni belah lembut + 2 cepol bola bertekstur ikal dengan pita kuning | Dibentuk sebagai massa *stylized* solid yang bersih dari *alpha card* tipis agar ringan di GPU Android. |
| **Torso, Tangan & Kaki** | Bahu sempit membulat (`~0.24 m`), lengan dan kaki pendek proporsional; telapak tangan lembut berjari 5 membulat (*toddler mittens-friendly proportion*) | Sendi siku/lutut diberi *edge loop* cukup agar tekukan tetap empuk tanpa patah saat animasi. |

---

## 4. Palet Warna Lengkap (HEX) & Spesifikasi Material Pakaian

### A. Palet Warna Resmi `CHAR_MC_BOY` (`B2` — Default: Narelo)

| Elemen | Nama Warna | HEX | Material & Tekstur PBR Stylized |
| :--- | :--- | :---: | :--- |
| **Kulit** | Warm Light-Tan | `#F3C29F` | *Soft Matte Skin* (`Roughness 0.72`), rona pipi persik lembut `#E89F88` |
| **Rambut & Alis** | Deep Charcoal Black | `#232022` | *Satin Sculpted Hair* (`Roughness 0.55`, *anisotropic highlight* lembut) |
| **Goggles Bingkai / Strap** | Saddle Brown / Warm Brass | `#7A5840` / `#B69A7B` | Kulit lembut matte (`0.65`) + ring metalik hangat (`Metallic 0.45`, `Roughness 0.38`) |
| **Lensa Goggles** | Mist Sky Glass | `#C8D4DA` | Kaca *semi-gloss* bening lembut (`Roughness 0.15`, pantulan langit halus) |
| **Rompi Quilted** | Sky Explorer Blue | `#5AAAE3` | Kain nilon *puffer/quilted* satin lembut (`Roughness 0.52`), jahitan *normal map* halus |
| **Kaos Garis** | Mustard Gold & Warm Cream | `#EAB85C` / `#F8F1DE` | Katun rajut lembut *matte* (`Roughness 0.85`) |
| **Celana Joggers** | Warm Olive Leaf | `#7A8948` | Katun twill fleksibel *matte* (`Roughness 0.82`) dengan manset bawah |
| **Kompas Pinggang** | Antique Gold / Parchment | `#C79B52` / `#F5E9CE` | Logam hangat membulat + dial kompas bintang bercahaya tipis saat aktif |
| **Sepatu Bot** | Chestnut Leather | `#78563E` | Kulit *semi-matte* (`Roughness 0.60`), sol karet krem `#D9CEBA` |

### B. Palet Warna Resmi `CHAR_MC_GIRL` (`G1` — Default: Talina)

| Elemen | Nama Warna | HEX | Material & Tekstur PBR Stylized |
| :--- | :--- | :---: | :--- |
| **Kulit** | Warm Light-Tan | `#EBB591` | *Soft Matte Skin* (`Roughness 0.72`), rona pipi hangat `#E69484` |
| **Rambut & Alis** | Warm Espresso Brown | `#2D211D` | *Satin Sculpted Hair* (`Roughness 0.55`), siluet *twin puff buns* memantul |
| **Pita Cepol** | Sunny Ribbon Yellow | `#F5C752` | Kain pita katun satin (`Roughness 0.48`) — menjadi aksen kontras di atas rambut gelap |
| **Jaket Cropped** | Coral-Berry Adventure | `#E87878` | Jaket katun canvas lembut (`Roughness 0.78`) berkerah bulat & manset gulung |
| **Kaos Dalam** | Warm Cream | `#F8F1DE` | Katun lembut *matte* (`Roughness 0.85`) |
| **Celana & Inner Legging** | Vibrant Teal / Slate Grey | `#2F989B` / `#4A4F55` | Celana cargo katun (`0.80`) + legging lentur (`0.75`) untuk gerak aktif bebas |
| **Tas Kompas Selempang** | Warm Tan Leather & Gold | `#8C6246` / `#D9B675` | Tas bundar ber-emblem kompas di pinggang kiri-depan (`Roughness 0.62`) |
| **Sneakers Pastel** | Coral / Yellow / Teal / Cream | `#E87878` / `#F5C752` / `#4E9495` | Kanvas & karet lembut membulat yang menyatukan seluruh palet karakter |

---

## 5. Aksesori Khas, Ekspresi, Gestur & Bahasa Tubuh

- **Aksesori Khas Penghubung Dunia:** Kedua karakter memiliki **Kompas Petualangan** (`CHAR_MC_BOY` di pinggang kanan, `CHAR_MC_GIRL` terpasang pada tas selempang) yang dapat berpendar emas lembut `#FFB703` saat memberi petunjuk arah di 6 dunia, plus identitas kepala yang mudah dikenali dari jarak jauh (*goggles* vs *twin puff buns* berpita kuning).
- **Ekspresi Wajah Inti (7 State Wajib):** `Neutral`, `Happy`, `Sad` *(empatik lembut — tanpa marah/takut)*, `Surprised`, `Curious`, `Thinking`, `Excited` (rincian bentuk mata/alis/mulut di [Expression Guide](./EIRANIA_CHARACTER_EXPRESSION_GUIDE.md)).
- **Bahasa Tubuh & Lokomosi:**
  - *Berjalan (`Walking`):* Langkah pendek mantap penuh ayunan ceria; *buns* & tali kompas mengikuti gerak sekunder lembut.
  - *Berlari (`Running`):* Condong depan ~10–12 derajat, lengan mengayun lebar gembira.
  - *Melompat (`Jumping`):* Tekukan lutut antisipasi singkat, lengan terangkat bebas, pendaratan empuk *squash* ringan.
  - *Duduk (`Sitting` / `Idle` istirahat):* Duduk santai bersila atau di atas batu/tunggul kayu saat cerita *Story Castle* / sesi waktu habis.
  - *Interaksi (`Pointing` / `Learning interaction`):* Tangan terangkat jelas menunjuk objek target dengan pendar ringan agar langsung dipahami balita 2–4 tahun.

---

## 6. Pedoman Konsistensi & Penggunaan di Seluruh Enam Dunia

| Dunia (`W01`–`W06`) | Kontras Karakter Terhadap Lingkungan | Penyesuaian Pakaian / Props (Tanpa Ubah Identitas) |
| :--- | :--- | :--- |
| **`W01` Letter Forest** | Rompi biru `#5AAAE3` & jaket koral `#E87878` langsung menonjol di atas hijau hutan `#68B684` | Pakaian standar petualang; kompas berpendar saat mencari huruf `A–Z`. |
| **`W02` Number Island** | Rona koral/mustard/zaitun tetap jelas di atas pasir `#F4DFB6` & laguna `#48CAE4` | Pakaian standar (rim light hangat +15% agar biru rompi tidak menyatu dengan air laut). |
| **`W03` Color Village** | Warna primer-sekunder karakter selaras dengan desa pelangi tanpa tenggelam di dinding krem `#FDF8EE` | Boleh memegang kuas/palet sementara sebagai prop mini-game (tanpa mengganti jaket/rompi inti). |
| **`W04` Animal Jungle** | Top-head siluet *goggles* & pita kuning jelas di sela dedaunan `#4F9D69` | Pakaian standar; berinteraksi ramah dengan hewan & tanaman *supporting characters*. |
| **`W05` Puzzle Mountain** | Warna hangat kulit, jaket koral, & garis mustard kontras kuat terhadap latar salju/indigo `#7B8CDE` | Pakaian standar (sudah berlapis rompi *quilted* & jaket sehingga logis di pegunungan ramah). |
| **`W06` Story Castle** | Rim light lentera `#F7B801` memantul lembut di lensa *goggles* & pita kuning | Pakaian standar; ekspresi wajah & *lip-sync* bilingual tampil dominan saat adegan cerita. |

**Aturan Konsistensi Keras:** Dilarang mengubah proporsi ~1:2.8, menukar posisi *goggles* atau *twin puff buns*, maupun mengganti warna utama karakter di salah satu dunia. (Variasi kostum baru hanya dipertimbangkan sebagai fitur opsional pasca-rilis v1.1+ tanpa RNG/lootbox.)
