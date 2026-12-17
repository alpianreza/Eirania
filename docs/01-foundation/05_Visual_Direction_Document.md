# EIRANIA — VISUAL DIRECTION DOCUMENT

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-005` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Art Director` |
| **Tanggal** | 17 Desember 2026 (Rev 1.1 — Master Init & Bilingual Core) |
| **Input** | Master Project Initialization (Bagian 6–8), Bilingual System, & [GDD](./02_GDD_Game_Design_Document.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\05_Visual_Direction_Document.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` North Star & Warna (OK), `CP-2` Palet 6 Dunia & Karakter (OK), `CP-3` Budget Teknis Android & Validasi (OK) |
| **Validation Results** | PASS (Rev 1.1) — 9.359 bytes pra-finalisasi, 99 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [PRD](./01_PRD_Product_Requirement_Document.md) | [GDD](./02_GDD_Game_Design_Document.md) | [LDD](./03_LDD_Learning_Design_Document.md) | [Tech Arch](./04_Technical_Architecture.md) | [Brand](./06_Brand_Identity_Document.md) | [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [ID Curr](./08_INDONESIAN_CURRICULUM.md) | [EN Curr](./09_ENGLISH_CURRICULUM.md) | [Bilingual Guide](./10_BILINGUAL_CONTENT_GUIDELINES.md) | [Audio/Voice](./11_AUDIO_AND_VOICE_DIRECTION.md)

---

## 1. Visual North Star & 5 Pilar Gaya

**North Star:** *Tactile Storybook Diorama* — dunia petualangan **3D Stylized Cartoon Fantasy** dengan *strong art direction* yang hangat, lembut seperti mainan kayu/kain halus berkualitas tinggi, namun tetap cerah, berkarakter, dan hidup di layar ponsel maupun tablet.

### 5 Pilar Visual EIRANIA
1. **Friendly Rounded Silhouettes:** Semua sudut bangunan, batu, dan anatomi karakter dibulatkan (*soft bevel*); hindari ujung tajam atau siluet mengintimidasi.
2. **Readable Depth & Soft Lighting:** Pencahayaan hangat (*warm key light* + *ambient sky fill* cerah) dan bayangan lembut agar elemen interaktif menonjol jelas dari latar belakang.
3. **Living Ambient World:** Setiap dunia memiliki gerak konstan berbiaya ringan (rumput bergoyang via *vertex shader*, riak air, kupu-kupu, daun jatuh).
4. **Cohesive Material Language:** Permukaan *matte-to-satin* bergaya *stylized PBR* ringan (sedikit *subsurface/rim-light* palsu di shader agar karakter terasa hidup tanpa shader berat).
5. **Visual-First Clarity & Feedback Interaktif:** Arah tujuan anak selalu terbaca lewat kontras nilai (*value separation*), cahaya pemandu, dan efek visual umpan balik interaksi — hindari visual terlalu ramai yang mengganggu fokus belajar.

---

## 2. Aturan Warna, Pencahayaan & Aksesibilitas

- **Aturan 60–30–10:** 60% warna lingkungan tenang/pastel hangat (membuat mata anak nyaman), 30% warna arsitektur/alam pendukung, 10% warna aksen cerah khusus untuk objek interaktif & tombol aksi.
- **Aksesibilitas Buta Warna (Color-Blind Safe):** Pada mini-game pengenalan warna atau sortir objek, pembedaan **tidak pernah bergantung pada warna saja** — setiap objek warna wajib disertai perbedaan **bentuk, pola tekstur, ikon, atau narasi suara**.
- **Kontras Nilai:** Karakter utama memiliki tingkat saturasi dan *rim light* 15–20% lebih terang daripada lantai/latar agar langsung terlihat di layar luar ruangan.

---

## 3. Palet Awal & Mood Enam Dunia (Hex Indikatif — Difinalisasi di Phase 2)

| Dunia | Suasana & Material Utama | Dominan (60%) | Sekunder (30%) | Aksen (10%) | Ambient Life |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`W01` Letter Forest** | Hutan dongeng cerah, kulit kayu hangat, jamur lembut | `#68B684` (Sage Forest) | `#D9B382` (Warm Bark) | `#FFB703` (Golden Glow) | Kupu-kupu, kunang-kunang, rumput bergoyang, sungai mini |
| **`W02` Number Island** | Pantai tropis jernih, bambu bulat, pasir krem | `#48CAE4` (Lagoon Blue) | `#F4DFB6` (Soft Sand) | `#FF7B54` (Coral Orange) | Ombak lembut, kepiting menari, pohon kelapa tertiup angin |
| **`W03` Color Village** | Desa pengrajin penuh warna di atas bukit cerah | `#FDF8EE` (Cream Plaster) | `#8ECAE6` (Sky Pastel) | `#FF5D8F` (Berry Magenta) | Kincir angin pelangi, percikan air mancur, awan melintas |
| **`W04` Animal Jungle** | Rimba subur teduh, air terjun segar, buah tropis | `#4F9D69` (Jungle Leaf) | `#8D6E63` (Earth Branch) | `#FFD166` (Mango Sun) | Burung berkicau, daun melayang, riak air terjun, awan hujan |
| **`W05` Puzzle Mountain** | Puncak pegunungan ramah berkristal berkilau | `#7B8CDE` (Alpine Indigo) | `#EAEFF7` (Snow Mist) | `#2EC4B6` (Crystal Teal) | Kristal berpendar, kereta tambang berjalan, serpihan salju |
| **`W06` Story Castle** | Kastil buku cerita megah di langit senja hangat | `#9B72CF` (Royal Lavender) | `#FFF3D6` (Parchment) | `#F7B801` (Lantern Gold) | Lentera melayang, halaman buku terbuka pelan, bintang lembut |

---

## 4. Arahan Desain Karakter Utama Anak Manusia & Supporting Characters

Sesuai arah produk Indonesia-First dan **Master Project Initialization (Bagian 6–7)**, tokoh utama EIRANIA **wajib berupa anak manusia Indonesia** (*JANGAN menggunakan hewan, makhluk fantasi, monster, alien, atau manusia dewasa bertubuh kecil sebagai tokoh utama*):
- **4 Karakter Utama Anak Indonesia yang Dapat Dipilih (`CHAR_MC_BOY_01` `IB1`, `CHAR_MC_BOY_02` `IB3`, `CHAR_MC_GIRL_01` `IG1`, `CHAR_MC_GIRL_02` `IG3`):**
  - **Usia visual:** 4–6 tahun kulit sawo matang hangat dengan proporsi ramah balita (**kepala sedikit lebih besar, tubuh mungil, tangan & kaki pendek, wajah ramah, mata ekspresif**, tinggi seragam `1.00 m` / `1:2.8` & *shared base rig*).
  - **Gaya & Pakaian:** *Modern Nusantara adventure outfit* dengan siluet khas yang terpisah jelas: `IB1` (*aviator goggles*, rompi biru langit `#5AAAE3` tenun, jogger zaitun `#7A8948`), `IB3` (peci navy `#1F2D4D` berpin bintang, koko hijau meadow `#52B788`, jogger khaki), `IG1` (**non-hijab kuncir kuda satu** pita kuning `#F5C752`, jaket koral-berry `#E87878`, celana teal `#2F989B`), dan `IG3` (**berhijab instan *bergo* kuning-mustard** `#F5C752` rapi bebas *clipping*, tunik teal `#2F989B`, jogger krem). Kemampuan belajar 100% setara di seluruh 6 dunia.
  - **Status Penamaan & Desain:** Mengacu ke [Character System V2 Indonesia](../02-design-system/EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md) (`DRAFT`); **nama karakter tidak dikunci permanen** (*Daru, Danis, Kinasih, Shafia* hanyalah saran opsional; *Narelo/Talina* diarsipkan sebagai V1). Model 3D final menunggu persetujuan eksplisit pengguna sebelum Phase 3.
- **Supporting Characters (Karakter Pendamping Dunia):** Hewan lucu, makhluk fantasi, dan NPC orisinal hanya hadir sebagai **pendamping** untuk membantu menjelaskan materi, memberi petunjuk, bagian cerita, dan reaksi emosional di masing-masing dunia (desain & nama orisinal disusun di Phase 2).

*(Seluruh karakter utama wajib memiliki minimal 10 state animasi: `Idle`, `Walking`, `Running`, `Jumping`, `Talking`, `Happy`, `Sad`, `Surprised`, `Celebrating`, `Interaction`, dengan prinsip **squash-and-stretch lembut**, lip-sync `id-ID`/`en-US`, serta partikel ringan tanpa kilatan strobo agresif).*

---

## 5. Kamera, UI Diegetic vs HUD & Safe Area

- **Kamera:** 3/4 isometrik lembut (sudut elevasi 32–38 derajat) pada eksplorasi dunia, lalu *smooth zoom-in* (ease-out ~0.6 detik) menuju papan/area interaksi saat memasuki mini-game.
- **HUD Minimalis:** Maksimal 3 tombol di tepi layar saat anak bermain (Kembali/Map, Ulangi Suara Petunjuk, Gembok Orang Tua di sudut kanan atas yang tidak mencolok).
- **Safe Area & Skalabilitas:** Seluruh elemen interaktif mematuhi *Screen.safeArea* (menghindari kamera depan/poni ponsel) serta adaptif dari ponsel 20:9 hingga tablet 4:3.

---

## 6. Technical Art Budget (Android Mid-Range, 30–60 FPS)

| Aset / Parameter | Batas Target per Elemen / Scene | Catatan Optimasi Mobile |
| :--- | :--- | :--- |
| **4 Karakter Anak Indonesia (`CHAR_MC_BOY_01`..`CHAR_MC_GIRL_02`)** | **6.000 – 10.000 triangles** (`LOD0`); **1–2 material** | *Shared rig* 35–45 bone; **LOD system** (`LOD0` 100%, `LOD1` ~50%, `LOD2` ~25%); hijab *bergo* disatukan rapi ke mesh kepala/bahu untuk cegah *clipping*; wajah memakai *blendshapes* / *UV swap*. |
| **Prop & Tanaman Diorama** | **150 – 1.200 triangles**; *texture atlas* bersama | Gabungkan warna dasar lewat *gradient palette atlas* (512x512) untuk menekan jumlah material dan *draw call*. |
| **Total Scene Aktif** | **<= 60.000 – 90.000 triangles**; **<= 65 draw calls** | Aktifkan *SRP Batcher*, *static batching* untuk lingkungan, dan *GPU instancing* untuk rumput/bunga. |
| **Tekstur & Kompresi** | Karakter `1024x1024` (maks); UI/Env `512–1024 px` | Format Android **ASTC 6x6** (diffuse) / **ASTC 8x8** (gradient/atlas); nonaktifkan *Read/Write Enabled* kecuali dibutuhkan. |
| **Lighting & Shader** | **1 Directional Light** + *baked lightmap* / *Vertex Ambient* | Hindari *real-time shadow* multi-lampu dan hindari *post-processing* berat (tanpa SSR/SSAO; cukup Bloom sangat halus opsional). |

---

## 7. Anti-Patterns Visual & Pipeline Validasi

- **Dilarang:** Tampilan datar mirip lembar kerja PDF/ujian sekolah; proporsi realistis *uncanny*; warna neon menyilaukan; efek kilat cepat > 3 Hz; pencampuran gaya *low-poly* kaku dengan tekstur fotorealistis.
- **Pipeline Validasi Visual AGY:**
  1. Eksplorasi konsep 2D via `image-generator` (*Nano Banana*) -> konfirmasi gaya oleh Art Director & User.
  2. Modeling, rig, & *turntable render/bake* via Blender + **Colab Ultra** -> cek proporsi & 10 pose animasi.
  3. Integrasi Unity URP -> uji di **MuMuPlayer / Android fisik** via `adb exec-out screencap` dan cek FPS nyata.

---

## 8. Asumsi Terbuka untuk Gate 1

1. Nilai hex pada Bagian 3 merupakan titik awal indikatif dan difinalisasi menjadi token 3-lapis pada [Color System](../02-design-system/COLOR_SYSTEM.md) & `eirania_color_tokens.json` di Phase 2.6.
2. Penggunaan *blendshapes* wajah vs *texture swap* pada **4 karakter anak Indonesia (`CHAR_MC_BOY_01`..`CHAR_MC_GIRL_02`)** dirancang memakai rig bersama (*shared skeleton*) guna mendukung ekspresi universal dan lip-sync `id-ID`/`en-US` lewat **2 profil VO universal offline**.
