# EIRANIA — CHARACTER TURNAROUND & PROPORTION SPECIFICATION

> **[SUPERSEDED BY V2 — ARCHIVED]:** Dokumen V1 ini disimpan sebagai arsip historis (aset visual dipindahkan ke `art-source/_archive/`). Acuan aktif terbaru: [EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md](./EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md).

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-004` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `Character Designer & 3D Artist` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | [Character Bible](./EIRANIA_CHARACTER_BIBLE.md), [Concepts](./EIRANIA_CHARACTER_CONCEPTS.md), & 5 lembar visual terverifikasi |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\EIRANIA_CHARACTER_TURNAROUND.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Grid Proporsi Konsisten 1.00m (OK), `CP-2` 4 Sudut Turnaround + 7 Ekspresi (OK), `CP-3` Uji Skala Duo & Ikon 48px (OK) |
| **Validation Results** | PASS — 7.477 bytes pra-finalisasi, 70 baris, 5 lembar visual terverifikasi, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Character Bible](./EIRANIA_CHARACTER_BIBLE.md) | [Expression Guide](./EIRANIA_CHARACTER_EXPRESSION_GUIDE.md) | [Animation Guide](./EIRANIA_CHARACTER_ANIMATION_GUIDE.md) | [Asset Spec](./EIRANIA_CHARACTER_ASSET_SPEC.md)

**Aset Visual Referensi (2D Concept Turnaround — Bukan Model 3D Final):**
- `CHAR_MC_BOY` (`B2` / Default: Narelo): [narelo_turnaround_sheet.jpg](../../art-source/_archive/phase2_4_v1/narelo_b2/narelo_turnaround_sheet.jpg) | [narelo_expression_sheet.jpg](../../art-source/_archive/phase2_4_v1/narelo_b2/narelo_expression_sheet.jpg)
- `CHAR_MC_GIRL` (`G1` / Default: Talina): [talina_turnaround_sheet.jpg](../../art-source/_archive/phase2_4_v1/talina_g1/talina_turnaround_sheet.jpg) | [talina_expression_sheet.jpg](../../art-source/_archive/phase2_4_v1/talina_g1/talina_expression_sheet.jpg)
- Perbandingan Skala, Siluet & Preview Ikon: [duo_scale_and_icon_preview.jpg](../../art-source/_archive/phase2_4_v1/shared/duo_scale_and_icon_preview.jpg)

---

## 1. Grid Proporsi & Ukuran Standar 3D (`1.00 m` / `2.8 Head Units`)

Untuk menjamin konsistensi rig humanoidal, animasi bersama, dan hitbox yang sama pada kedua karakter anak usia visual 4–6 tahun:

| Ketinggian (`Meter`) | Satuan Kepala (`Head Unit`) | Landmark Anatomi Bersama (`CHAR_MC_BOY` & `CHAR_MC_GIRL`) |
| :---: | :---: | :--- |
| **`1.00 m`** | **`2.8H`** | Puncak massa rambut (`B2` helai atas; `G1` puncak *twin puff buns*) |
| **`0.65 m`** | **`1.85H`** | Dagu / pangkal leher & garis puncak bahu |
| **`0.58 m`** | **`1.65H`** | Garis tengah dada (*quilted stitching* rompi / kerah jaket koral) |
| **`0.40 m`** | **`1.15H`** | Pinggul / batas bawah rompi-jaket / ujung kompas & tas selempang |
| **`0.22 m`** | **`0.62H`** | Lutut / manset *joggers* zaitun (`B2`) / ujung *inner legging* (`G1`) |
| **`0.00 m`** | **`0.0H`** | Garis lantai (*ground plane*, pivot model di `(0, 0, 0)`) |

*(Catatan teknis: Meski pada tahap modeling Blender nanti karakter diekspor dalam `A-Pose` ~45° untuk menghindari distorsi ketiak, seluruh lembar turnaround 2D ini ditampilkan dalam **Neutral Pose** berdiri rileks agar siluet pakaian dan proporsi terjaga tepat seperti saat berdiri di game.)*

---

## 2. Spesifikasi Turnaround `CHAR_MC_BOY` (`B2` — Default: Narelo)

Mengacu pada [narelo_turnaround_sheet.jpg](../../art-source/_archive/phase2_4_v1/narelo_b2/narelo_turnaround_sheet.jpg) dan [narelo_expression_sheet.jpg](../../art-source/_archive/phase2_4_v1/narelo_b2/narelo_expression_sheet.jpg):

- **`Front` (Tampak Depan):** Kepala bulat ramah simetris, rambut hitam bergelombang menutup dahi sebagian, *aviator goggles* cokelat-kuningan di dahi, ritsleting tengah rompi *quilted* biru langit `#5AAAE3`, kaos bergaris horizontal mustard-krem, tali serut celana *joggers* zaitun, kompas bundar di pinggul kanan, sepatu bot cokelat dengan tali simetris.
- **`Side` (Tampak Samping):** Profil hidung kecil membulat lembut (tidak tajam), dagu dan pipi montok khas anak 5 tahun, ketebalan rompi *puffer* terlihat lembut, tali kulit *goggles* melingkar miring ke bagian belakang kepala, sol bot cokelat datar di garis `0.00 m`.
- **`Back` (Tampak Belakang):** Punggung rambut bergelombang dengan tali *goggles* melintang rata di belakang kepala, panel belakang rompi biru ber-jahitan horizontal 3 sekat, kaos garis tampak di lengan, kantong samping joggers dan posisi belakang kompas bintang di pinggul kanan terlihat konsisten.
- **`3/4 View` (Tampak Tiga-Perempat):** Sudut acuan utama gameplay kamera 3/4 dan layar pemilihan profil; memperlihatkan kedalaman lensa *goggles*, ketebalan rompi, dan wajah ekspresif.
- **`Neutral Pose` & 7 Ekspresi:** Pose netral berdiri dengan tangan rileks sedikit terbuka; 7 ekspresi wajah terverifikasi lengkap pada `narelo_expression_sheet.jpg`: **`Neutral`**, **`Happy`**, **`Sad`** *(empatik lembut)*, **`Surprised`**, **`Curious`**, **`Thinking`** *(dengan pose jari di dagu)*, dan **`Excited`**.

---

## 3. Spesifikasi Turnaround `CHAR_MC_GIRL` (`G1` — Default: Talina)

Mengacu pada [talina_turnaround_sheet.jpg](../../art-source/_archive/phase2_4_v1/talina_g1/talina_turnaround_sheet.jpg) dan [talina_expression_sheet.jpg](../../art-source/_archive/phase2_4_v1/talina_g1/talina_expression_sheet.jpg):

- **`Front` (Tampak Depan):** Dua *twin puff buns* mengembang tinggi simetris dengan pita kuning `#F5C752` di kedua sisi, poni lembut membingkai dahi, jaket *cropped* koral-berry `#E87878` berkerah bulat terbuka menampilkan kaos krem, tali kulit selempang menyilang dari bahu kanan ke tas kompas di pinggul kiri, celana pendek cargo teal `#2F989B` di atas *inner legging* abu gelap, sneakers pastel bertali kuning.
- **`Side` (Tampak Samping):** Ketebalan cepol belakang seimbang dengan bagian kepala depan, lengan jaket tergulung rapi di pergelangan, tas selempang menempel natural di pinggul tanpa menembus celana, profil sol sneakers menapak rata di `0.00 m`.
- **`Back` (Tampak Belakang):** Belahan rambut tengah belakang rapi mengarah ke dua ikatan pita kuning & *twin puff buns*, jahitan punggung jaket *cropped*, tali selempang melintang diagonal dari bahu kanan ke pinggul kiri, serta 2 saku belakang celana cargo teal terlihat jelas.
- **`3/4 View` (Tampak Tiga-Perempat):** Sudut presentasi utama di Adventure Map & menu pemilihan avatar; menjaga keterbacaan dial kompas emas di tas, siluet cepol, dan senyum ceria.
- **`Neutral Pose` & 7 Ekspresi:** Pose netral berdiri seimbang; 7 ekspresi wajah terverifikasi lengkap pada `talina_expression_sheet.jpg`: **`Neutral`**, **`Happy`**, **`Sad`** *(empatik lembut)*, **`Surprised`**, **`Curious`**, **`Thinking`** *(tangan menyentuh dagu)*, dan **`Excited`**.

---

## 4. Uji Skala Duo, Siluet & Keterbacaan Ukuran Kecil

Mengacu langsung pada hasil visual [duo_scale_and_icon_preview.jpg](../../art-source/_archive/phase2_4_v1/shared/duo_scale_and_icon_preview.jpg):
- **Kesetaraan Tinggi & Proporsi:** Ketika berdiri berdampingan di garis `0.0H` s.d. `2.8H` (`1.00 m`), puncak rambut `B2` dan puncak *twin puff buns* `G1` sejajar pada `1.00 m`, garis mata dan bahu identik, menegaskan kesetaraan mutlak tanpa dominasi visual satu karakter atas lainnya.
- **Kontras Siluet:** Pada uji siluet pekat `#1F2D4D`, `CHAR_MC_BOY` langsung dikenali dari kontur rambut acak ber-*goggles* + rompi *puffer*, sedangkan `CHAR_MC_GIRL` langsung dikenali dari *twin puff buns* tinggi + *cropped jacket* + siluet celana pendek ber-*legging*.
- **Uji Ukuran Kecil (`128px`, `64px`, `48px`):** Pada preview ubin ikon biru langit `#3AA6E8`, kepala berjarak rapat, kontras kulit hangat, pita kuning, *goggles*, rompi biru, dan jaket koral tetap terbaca jernih hingga ukuran **`48px`** (layar HP Android dan avatar kecil Parent Dashboard).
