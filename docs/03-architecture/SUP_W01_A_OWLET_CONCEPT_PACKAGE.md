# EIRANIA — `SUP_W01_A` CONCEPT PACKAGE (v1)
## Anak Burung Hantu Kayu-Lentera — Pendamping `W01_LETTER_FOREST`

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-SUP01A` |
| **Status** | `APPROVED — 3D MODEL APPROVED (LENTERU / SUP_W01_A)` |
| **Assigned Agent** | Character Designer + Art Director + Learning Designer |
| **Tanggal** | 2026-12-17 |
| **Input** | Keputusan user memilih **Opsi A**, [SUP_W01_CONCEPT_COMPARISON.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/SUP_W01_CONCEPT_COMPARISON.md), [sup_w01_a_owlet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_a_owlet.jpg) |
| **Output** | Hero berwarna, turnaround 3 tampak (Front/Side/Back), 6 ekspresi wajah, papan skala, & dokumen spesifikasi ini |
| **Logs** | Dihasilkan via `image-generator` (*lineless 3D matte-satin PBR*) dengan referensi ketat `sup_w01_a_owlet.jpg`; seluruh gambar lolos inspeksi visual `read_file` |
| **Checkpoints** | CP-1 Hero berwarna & turnaround sejajar 3 tampak; CP-2 6 ekspresi ramah anak 2–7 thn; CP-3 Papan skala akurat vs `1,00 m` MC & `3,75 m` pohon; CP-4 Menunggu approval desain |
| **Validation Results** | `PASS` visual (`0` teks di aset mentah, `0` outline 2D, konsistensi identitas 100%; **0 model 3D final, nama belum dikunci**) |

---

## 1. Identitas & Batasan Produk
- **Kode Internal:** `SUP_W01_A` (pendamping non-manusia orisinal untuk `W01_LETTER_FOREST`).
- **Status Nama:** Nama kerja **`Lenteru`** **DISETUJUI** (`len-TE-ru` / `len-TEH-roo`; cek formal DJKI/WIPO Kelas 9/41 sebelum rilis komersial; ID internal tetap `SUP_W01_A`). Laporan produksi 3D lengkap: [SUP_W01_A_PRODUCTION_REPORT.md](file:///c:/Users/REZA/Documents/Eirania/SUP_W01_A_PRODUCTION_REPORT.md). Nama lama V1 (*Kiko, Bubu, Lala, Momo*) **dilarang**.
- **Peran:** **Bukan** pengganti 4 karakter utama anak Indonesia (`IB1`, `IB3`, `IG1`, `IG3`, tetap `HOLD`). Berperan sebagai pemandu dongeng & literasi yang menenangkan: dada lentera hati menyala lembut saat membacakan bunyi huruf `A–E`, sayap melambai memberi semangat, dan **nol hukuman** saat anak salah.
- **Tinggi & Proporsi:** **`0,50 m`** (tepat 50% dari karakter utama anak `1,00 m`), kepala bundar gempal `~50%` tinggi total, kaki bulat mungil, ekor kipas 4 helai lembut, & topi beret daun bertangkai.

---

## 2. Lembar Visual Konsep (Klik untuk Membuka)
- **Artifact Review Lengkap (dengan Carousel):** [m3_sup_w01_a_concept_review.md](file:///C:/Users/REZA/.gemini/antigravity/brain/85170fb4-a583-4402-8aba-0f2bd7cb4721/m3_sup_w01_a_concept_review.md)
- **Preview Berwarna Hero (3/4, `1024x1024`):** [sup_w01_a_hero_color_v1.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_a_hero_color_v1.jpg)
- **Turnaround Berlabel (Depan / Samping / Belakang + garis `0,00–0,50 m`):** [sup_w01_a_turnaround_labeled_v1.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_a_turnaround_labeled_v1.jpg) *(mentah tanpa teks untuk modeler: [sup_w01_a_turnaround_v1.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_a_turnaround_v1.jpg))*
- **Lembar Ekspresi Berlabel (6 State):** [sup_w01_a_expressions_labeled_v1.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_a_expressions_labeled_v1.jpg) *(mentah tanpa teks: [sup_w01_a_expressions_v1.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_a_expressions_v1.jpg))*
- **Papan Skala & Palet (`0,50 m` vs `1,00 m` MC vs `3,75 m` Pohon):** [sup_w01_a_scale_board_v1.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_a_scale_board_v1.jpg)

---

## 3. Palet Warna & Material Target (PBR Mobile)

| Bagian | HEX | Peran Visual | Material Unity | Roughness / Emisi |
|---|---|---|---|---|
| **Bulu Kayu Utama** | `#8D5B4C` | Tubuh, kepala, sayap, ekor (ukiran kayu hangat lembut) | `M_SUP_W01_A_Body` (atlas `512x512`) | `Roughness 0,68`, matte-satin |
| **Wajah & Perut** | `#D9B382` | Cakram wajah hati & perut krem lembut | `M_SUP_W01_A_Body` (atlas sama) | `Roughness 0,78`, *plush* lembut |
| **Topi Daun** | `#68B684` | Beret daun segar + tangkai ranting kecil | `M_SUP_W01_A_Body` (atlas sama) | `Roughness 0,62`, sedikit satin |
| **Lentera Hati & Paruh/Kaki** | `#FFB703` | Jantung lentera berpola *quilted* di dada | `M_SUP_W01_A_Lantern` (slot `2`, terpisah) | `Emission 0,6–2,2` (pulsasi sesuai emosi) |

---

## 4. Daftar 6 Ekspresi & Respons Emosi (Usia 2–7 Tahun)

| # | State Ekspresi | Kapan Dipicu | Intensitas Lentera Dada |
| :-: |---|---|---|
| 1 | **Neutral / Friendly** | Idle, menyapa anak di `W01_LETTER_FOREST` | `1,0` (hangat stabil) |
| 2 | **Happy / Joyful** | Jawaban huruf `A–E` benar | `1,6` (pulsasi lembut) |
| 3 | **Surprised / Wonder** | Kartu huruf baru muncul / anak mengetuk objek ajaib | `1,5` (kilat singkat lembut) |
| 4 | **Curious / Thinking** | Menunggu anak memilih / **Hint Level 1–2** (*head-tilt*) | `1,1` (berdenyut pelan) |
| 5 | **Soft Sad / Encouraging** | Jawaban belum tepat — lembut & suportif, **bukan** marah/menangis keras | `0,7` (redup hangat) |
| 6 | **Celebrating / Excited** | Menyelesaikan ronde & meraih **Effort Star** (kedua sayap naik) | `2,0` (bersinar ceria) |

---

## 5. Spesifikasi Teknis 3D (Baru Dikerjakan Setelah Approval)
- **Budget Mesh (`LOD0`):** **`~2.400 tris`** (`<= 3.000 tris` batas atas supporting character), `LOD1 ~1.200 tris`, `LOD2 ~600 tris`.
- **Rig:** **`14` bone** (*root, pelvis, spine, chest, neck, head, ear_L/R, leaf_stem, wing_L/R, tail, foot_L/R*) — terpisah dari shared rig 37 bone manusia.
- **Material & Tekstur:** **`<= 2` material** (`M_SUP_W01_A_Body` + `M_SUP_W01_A_Lantern`), `1` atlas `512x512` (Albedo + AO).
- **Blendshapes / UV Ekspresi:** 6 state ekspresi + kedip mata + `3` *viseme* sederhana paruh (tertutup, sedang, terbuka lebar) agar ringan dan ramah di `id-ID` maupun `en-US`.

---

## 6. Gerbang Berikutnya
1. **Persetujuan Desain Visual `SUP_W01_A` (v1)** dari Anda (setujui atau minta revisi bagian tertentu).
2. **Riset Nama Orisinal** (`id-ID` & `en-US`, cek kemiripan fonetik & franchise) setelah desain disetujui.
3. **Produksi Model 3D `SUP_W01_A`** via Rust Blender MCP `v0.5.7` (`guarded`) — **belum dimulai**.
