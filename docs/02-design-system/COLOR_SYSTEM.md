# EIRANIA — COLOR SYSTEM (PHASE 2.6)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-009` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `Art Director + UI/UX Designer` |
| **Tanggal** | `17 Desember 2026 (UTC+7)` |
| **Input** | [Visual Direction](../01-foundation/05_Visual_Direction_Document.md), [Brand Identity](../01-foundation/06_Brand_Identity_Document.md), [Character System V2 Indonesia](./EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md), & audit rasio kontras WCAG 2.1 |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\COLOR_SYSTEM.md`, [eirania_color_tokens.json](./eirania_color_tokens.json), & [color_system_palette_sheet.jpg](../../art-source/design-system/color_system_palette_sheet.jpg) |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Arsitektur Token 3-Lapis & JSON (OK), `CP-2` Audit Kontras WCAG 2.1 AA/AAA Terukur (OK), `CP-3` Palet 6 Dunia, Pemisahan `IB1`/`IB3`/`IG1`/`IG3` & Aksesibilitas Buta Warna (OK) |
| **Validation Results** | `PASS` (QC `EIR-P2-QC-001` — 8.666 B pra-stamp, 17/17 WCAG pair eksak, JSON valid, papan visual terverifikasi) |

---

## 1. Arsitektur Token 3-Lapis & Referensi Visual

Sistem warna EIRANIA dibangun dengan struktur token **3 lapis** pada [eirania_color_tokens.json](./eirania_color_tokens.json) serta dirangkum pada papan visual [color_system_palette_sheet.jpg](../../art-source/design-system/color_system_palette_sheet.jpg):
1. **Lapis 1 — `primitive`:** Nilai hex mentah inti merek (`sky`, `sun`, `meadow`, `berry`, `coral`, `teal`, `neutral`, `feedback`). Tidak dipakai langsung di prefab UI tanpa pemetaan semantik.
2. **Lapis 2 — `semantic`:** Pemetaan peran (`background.canvas`, `text.primary`, `action.kidsPrimaryBg`, `action.parentPrimaryBg`, `status.kidsGentleHintBg`, `status.parentCautionBg`) agar seluruh layar mematuhi kontras WCAG 2.1.
3. **Lapis 3 — `component`:** Token siap pakai per komponen Unity (`hud.backButton`, `hud.replayAudioButton`, `hud.subtitlePill`, `hud.choiceTile`, `parentDashboard.primaryButton`, `parentDashboard.nameInput`).

> **Prinsip Ketenangan Mata Anak:** EIRANIA menghindari latar layar penuh putih steril (`#FFFFFF`) dan hitam pekat (`#000000`). Kanvas antarmuka memakai **`#FFF9EF` (Warm Cream Paper)** dan teks utama memakai **`#1F2D4D` (Deep Storybook Navy)** dengan kontras **13.01:1 (`AAA`)**.

---

## 2. Audit Kontras WCAG 2.1 AA/AAA (Hasil Verifikasi Terukur)

Seluruh pasangan foreground/background berikut telah dihitung rasio kontras eksaknya berdasarkan formula luminansi relatif WCAG 2.1 (`>= 4.5:1` teks normal `AA`, `>= 7.0:1` `AAA`, `>= 3.0:1` teks besar/ikon UI):

| Pasangan Token | Foreground | Background | Rasio WCAG | Status & Aturan Pakai |
| :--- | :---: | :---: | :---: | :--- |
| `ink.900` di atas `cream.100` | `#1F2D4D` | `#FFF9EF` | **13.01:1** | **`AAA`** — Teks utama Parent Dashboard & onboarding |
| `ink.600` di atas `cream.100` | `#4A5B7C` | `#FFF9EF` | **6.51:1** | **`AA`** — Label sekunder, hint batas 16 karakter, & metadata |
| `ink.900` di atas `white.100` | `#1F2D4D` | `#FFFFFF` | **13.63:1** | **`AAA`** — Huruf/angka pada ubin pilihan & judul kartu |
| `ink.900` di atas `sun.500` | `#1F2D4D` | `#FFB703` | **7.81:1** | **`AAA`** — Tombol `Back/Map`, lencana bintang usaha |
| `white.100` di atas `sky.500` | `#FFFFFF` | `#3AA6E8` | **2.69:1** | **`FAIL — DILARANG`** — Putih di atas `#3AA6E8` melanggar `AA` |
| `ink.900` di atas `sky.500` | `#1F2D4D` | `#3AA6E8` | **5.06:1** | **`AA`** — **Wajib** pakai teks/ikon `#1F2D4D` di atas tombol Sky anak |
| `white.100` di atas `sky.700` | `#FFFFFF` | `#1B75B0` | **4.98:1** | **`AA`** — **Wajib** untuk tombol aksi berteks putih (mis. `Simpan`) |
| `ink.900` di atas `meadow.500` | `#1F2D4D` | `#52B788` | **5.51:1** | **`AA`** — Lencana `Great Job` & status capaian anak |
| `white.100` di atas `meadow.700` | `#FFFFFF` | `#2D7A56` | **5.21:1** | **`AA`** — Badge status `Tersimpan / Selesai` berteks putih |
| `ink.900` di atas `berry.500` | `#1F2D4D` | `#FF6B8B` | **5.02:1** | **`AA`** — Aksen perayaan & tombol kreatif berteks navy |
| `white.100` di atas `berry.700` | `#FFFFFF` | `#C73E5E` | **4.91:1** | **`AA`** — Label perayaan berteks putih di Parent UI |
| `white.100` di atas `coral.700` | `#FFFFFF` | `#C24D3A` | **4.75:1** | **`AA`** — **Khusus peringatan Parent UI** (mis. hapus profil / input invalid) |
| `ink.900` di atas `teal.500` | `#1F2D4D` | `#2F989B` | **3.95:1** | **`AA-Large`** — Khusus teks besar `>= 18pt` / ikon non-teks kecil |
| `white.100` di atas `teal.700` | `#FFFFFF` | `#1E6E71` | **5.96:1** | **`AA`** — Slider & tombol sekunder berteks putih di Parent UI |
| `cream.100` di atas `ink.900` | `#FFF9EF` | `#1F2D4D` | **13.01:1** | **`AAA`** — Kapsul subtitle bilingual di HUD gameplay |
| `ink.900` di atas `hint.200` | `#1F2D4D` | `#FFE08A` | **10.57:1** | **`AAA`** — Pendar lembut *Hint Level 1–2* (*Try Again*) |
| `ink.900` di atas `border.200` | `#1F2D4D` | `#E2D9C8` | **9.73:1** | **`AAA`** — Garis pembatas kartu & ubin lembut |

---

## 3. Palet Enam Dunia (`60–30–10`) & Pemisahan Nilai 4 Karakter (`IB1` / `IB3` / `IG1` / `IG3`)

| Dunia | Dominan (`60%`) | Sekunder (`30%`) | Aksen (`10%`) | Catatan Keterbacaan 4 Karakter Anak Indonesia (`IB1`, `IB3`, `IG1`, `IG3`) |
| :--- | :---: | :---: | :---: | :--- |
| **`W01` Letter Forest** | `#68B684` | `#D9B382` | `#FFB703` | Rompi biru `#5AAAE3` (`IB1`), jaket koral `#E87878` (`IG1`), & hijab `#F5C752` (`IG3`) menonjol; tambahkan *rim light* hangat agar koko `#52B788` (`IB3`) tetap terpisah dari rumput `#68B684` |
| **`W02` Number Island** | `#48CAE4` | `#F4DFB6` | `#FF7B54` | Peci navy `#1F2D4D` (`IB3`), jogger zaitun (`IB1`), & tunik teal (`IG3`) kontras jelas di atas pasir `#F4DFB6` & laguna `#48CAE4` |
| **`W03` Color Village** | `#FDF8EE` | `#8ECAE6` | `#FF5D8F` | Hindari tembok merah-berry terlalu jenuh agar jaket koral `IG1` tidak tenggelam; kontras `IB3` tetap terjaga |
| **`W04` Animal Jungle** | `#4F9D69` | `#8D6E63` | `#FFD166` | Tambahkan *Fresnel rim light* `+15–20%` agar rambut hitam, peci `#1F2D4D` (`IB3`), & koko `#52B788` (`IB3`) jelas di bawah kanopi |
| **`W05` Puzzle Mountain** | `#7B8CDE` | `#EAEFF7` | `#2EC4B6` | Pakaian hangat (`#EAB85C`, `#E87878`, hijab `#F5C752`) & peci gelap `#1F2D4D` langsung menonjol di atas salju `#EAEFF7` |
| **`W06` Story Castle** | `#9B72CF` | `#FFF3D6` | `#F7B801` | Pencahayaan lentera menjaga siluet keempat anak (*goggles* `IB1`, peci `IB3`, *ponytail* `IG1`, *bergo* `IG3`) terbaca jelas |

> **Penegasan Netralitas Gender & Nama Opsional:** Keempat karakter Indonesia (`CHAR_MC_BOY_01` `IB1` saran *Daru*, `CHAR_MC_BOY_02` `IB3` saran *Danis*, `CHAR_MC_GIRL_01` `IG1` kuncir kuda saran *Kinasih*, & `CHAR_MC_GIRL_02` `IG3` berhijab saran *Shafia*) memiliki akses warna dunia, lencana, dan bintang identik — warna hanya pengenal siluet pribadi, bukan pengelompokan pelajaran.

---

## 4. Aksesibilitas Buta Warna & Psikologi Warna Ramah Anak

1. **Larangan Makna Tunggal Berbasis Warna (*Color-Blind Safe*):** Pada `W03 Color Village`, aktivitas sortir bentuk/warna, maupun tombol pilihan, perbedaan warna **wajib** dipasangkan dengan minimal 2 penguat lain: **perbedaan bentuk siluet**, **ikon/pola tekstur**, serta **narasi suara terpisah `id-ID` dan `en-US`**.
2. **Larangan Warna Hukuman pada Ruang Bermain Anak:** Warna merah menyala (`#FF0000`) dan tanda silang agresif **dilarang keras** saat anak keliru menjawab. Kesalahan selalu direspons dengan pendar lembut **`#FFE08A` (`hint.200`)** + suara hangat *"Hampir tepat!" / "Almost there!"*. Token `coral.700` (`#C24D3A`) hanya boleh tampil pada peringatan dewasa di Parent Dashboard (seperti validasi form nama karakter atau konfirmasi hapus profil).
3. **Konsistensi Bahasa Warna Bilingual:** Mengganti mode `Indonesian`, `English`, atau `Bilingual` **tidak** mengubah tema warna ataupun mereset lencana bintang anak.

---

## 5. Pedoman Implementasi Unity 6 LTS + URP Color Space

- **Color Space Proyek Unity:** Gunakan **Linear** rendering pipeline pada URP Mobile Android, dengan seluruh UI sprite, LUT atlas lingkungan, dan tekstur karakter ditandai **`sRGB (Color Texture)` = ON** pada *Texture Importer*.
- **UI Canvas & TMP_Text:** Elemen uGUI / UI Toolkit memakai warna literal *linear-converted* otomatis dari hex sRGB di `eirania_color_tokens.json` agar `#FFF9EF`, `#1F2D4D`, dan `#1B75B0` tampil konsisten antara Figma dan build Android.
- **Anti-Banding Android:** Terapkan *dither* halus pada material langit/gradien di lingkungan sebelum kompresi **ASTC 6x6 / 8x8**.

---

## 6. Keputusan Desain Belum Final (Terbuka untuk Review User)

1. **Mode Kecerahan Malam (*Bedtime Dimming*):** Apakah saat `Session Time Limiter` mendekati batas waktu harian (5 menit terakhir), antarmuka menerapkan peredupan hangat lembut `10–15%` secara bertahap sebelum layar istirahat?
2. **Paket Tema Warna Kartu Profil Parent Dashboard:** Menetapkan apakah orang tua boleh memilih warna bingkai profil berbeda untuk hingga 4 profil anak guna memudahkan pemilahan antar-kakak-adik.
