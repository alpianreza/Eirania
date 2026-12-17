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

Sesuai **Master Project Initialization (Bagian 6–7)**, tokoh utama EIRANIA **wajib berupa 2 karakter anak manusia** (*JANGAN menggunakan hewan, makhluk fantasi, monster, alien, atau manusia dewasa bertubuh kecil sebagai tokoh utama*):
- **2 Karakter Utama yang Dapat Dipilih (`MC_BOY_TBD` Anak Laki-Laki & `MC_GIRL_TBD` Anak Perempuan):**
  - **Usia visual:** 4–6 tahun dengan proporsi ramah balita (**kepala sedikit lebih besar, tubuh mungil, tangan & kaki pendek, wajah ramah, mata ekspresif, gerakan natural**).
  - **Gaya & Pakaian:** *Modern adventure outfit*, aksesori *playful*, tampak nyaman, siluet khas yang mudah dikenali bahkan dari bayangannya, serta identitas warna berbeda (tanpa mengasosiasikan warna/pelajaran dengan stereotip gender — kemampuan belajar 100% setara di seluruh 6 dunia).
  - **Status Penamaan & Desain:** Nama dan konsep visual final menunggu laporan `EIRANIA_CHARACTER_NAMING_RESEARCH.md`, `EIRANIA_CHARACTER_CONCEPTS.md`, dan persetujuan pengguna di Phase 2.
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
| **Karakter Utama Anak (`MC_BOY_TBD`, `MC_GIRL_TBD`)** | **6.000 – 10.000 triangles** (`LOD0`); **1–2 material** | Rig 35–45 bone; **LOD system** (`LOD0` 100%, `LOD1` ~50%, `LOD2` ~25%); wajah memakai *blendshapes* ringan atau *UV swap*. |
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

1. Nilai hex pada Bagian 3 merupakan titik awal indikatif dan akan dikunci resmi menjadi token pada *Color System* & *Character Bible* di Phase 2.
2. Penggunaan *blendshapes* wajah vs *texture swap* pada **2 karakter utama anak manusia (`MC_BOY_TBD` & `MC_GIRL_TBD`)** akan diputuskan saat prototyping rig di Phase 2/3 untuk menyeimbangkan ekspresivitas wajah, lip-sync bilingual, dan performa Android.
