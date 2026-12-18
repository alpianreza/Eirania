# EIRANIA — PHASE 3 M3 CHARACTER VISUAL REVIEW PACKET
## Persetujuan Visual 4 Karakter V2 Indonesia-First Sebelum Produksi 3D Final

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-VREV` |
| **Status** | `APPROVED_TRACK_B_COMPLETE` |
| **Assigned Agent** | Art Director + Character Designer + 3D Artist |
| **Tanggal** | 2026-12-17 |
| **Input** | [EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md), [PHASE_2_FINAL_AUDIT.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_2_FINAL_AUDIT.md), 9 aset aktif `art-source/characters/**/*.jpg`, & [color_system_palette_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/design-system/color_system_palette_sheet.jpg) |
| **Output** | Dokumen review & formulir persetujuan ini (`docs/03-architecture/PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md`) |
| **Logs** | Seluruh aset visual di bawah telah diverifikasi keberadaannya di repo (commit `2f065b0`) |
| **Checkpoints** | CP-1 Seluruh 9 lembar karakter + 3 lembar konteks terhubung; CP-2 Checklist QC per karakter siap; CP-3 Menunggu tanda persetujuan user |
| **Validation Results** | `0` model 3D final dibuat; seluruh file `.jpg` terverifikasi ada & belum dimodifikasi sejak Phase 2 |

---

## 1. Tujuan Review

Dokumen ini menjadi **gerbang persetujuan resmi** sebelum AGY memulai **M3 Track B** (modeling, rigging, dan animasi 3D final `.blend`/`.fbx`). Tidak ada perubahan desain yang dilakukan terhadap keempat karakter V2.

**Catatan Penting:**
- Nama *Daru, Danis, Kinasih, Shafia* tetap **saran opsional saja** (orang tua dapat mengganti secara independen di Parent Dashboard; ID internal `CHAR_MC_BOY_01..CHAR_MC_GIRL_02` tidak berubah).
- Keempat karakter memiliki **tinggi seragam (`1.00 m` / `1:2.8`)**, *shared base rig*, dan kemampuan belajar **100% setara**.
- Keempat karakter berbagi **2 profil VO universal offline** (`VOICE_HERO_BOY` & `VOICE_HERO_GIRL`), tanpa hardcode nama dan tanpa live online TTS.

---

## 2. Lembar Perbandingan Keseluruhan (Buka & Periksa Terlebih Dahulu)

1. **Skala `1.00 m`, Siluet Solid, & Ikon Android `128px / 64px / 48px`:**
   [roster_4char_scale_and_icon_preview.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/shared/roster_4char_scale_and_icon_preview.jpg) (`325.8 KB`)
2. **Simulasi Layar Pilih Karakter (4 Kartu Setara):**
   [ui_character_select_4char_preview.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/concepts-indonesia/ui_character_select_4char_preview.jpg)
3. **Palet Warna & Kontras WCAG 2.1 Resmi:**
   [color_system_palette_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/design-system/color_system_palette_sheet.jpg)

---

## 3. Review Detail per Karakter (4 Karakter Utama V2)

### A. `CHAR_MC_BOY_01` — Kode `IB1` *(Saran Opsional: Daru)*
- **Turnaround 3D Matte-Satin:** [turnaround_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/char_mc_boy_01/turnaround_sheet.jpg) (`519.7 KB`)
- **Expression Sheet (7 ekspresi):** [expression_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/char_mc_boy_01/expression_sheet.jpg) (`604.8 KB`)
- **Identitas Kunci:** Rambut hitam bergelombang, kulit sawo matang, aviator goggles tebal bingkai kuningan/lensa teal di dahi, rompi biru langit `#5AAAE3` berlis tenun, kaos garis mustard-krem, jogger zaitun `#7A8948`, kompas bintang di pinggul, sepatu bot cokelat.
- **Poin Cek & Catatan 3D:**
  - [ ] Siluet & visibilitas goggles sudah terbaca jelas pada ukuran ikon `48px`?
  - [ ] Proporsi wajah, warna kulit, & rompi tenun sesuai?
  - *Catatan 3D M3:* Tali goggles melingkar utuh (`100%` weight `Head`); kompas menempel di `Socket_Hip_Compass`.

### B. `CHAR_MC_BOY_02` — Kode `IB3` *(Saran Opsional: Danis)*
- **Turnaround 3D Matte-Satin:** [turnaround_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/char_mc_boy_02/turnaround_sheet.jpg) (`534.9 KB`)
- **Expression Sheet (7 ekspresi):** [expression_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/char_mc_boy_02/expression_sheet.jpg) (`525.8 KB`)
- **Identitas Kunci:** Peci/kopiah navy `#1F2D4D` membulat berpin bintang emas `#FFB703` di pelipis kiri, kemeja koko petualangan lengan pendek hijau meadow `#52B788` berbordir kerah emas, jogger khaki-krem `#F8F1DE`, tas selempang cokelat, sneakers putih-navy.
- **Poin Cek & Catatan 3D:**
  - [ ] Bentuk peci kasual ramah anak dan cocok dengan nuansa petualangan?
  - [ ] Tinggi puncak peci berada dalam batas seragam `1.00 m`?
  - *Catatan 3D M3:* Peci dipasang di `Socket_Headwear` (`100%` `Head`); tali tas selempang menyatu rapi ke mesh `Chest` agar tidak melayang saat berlari.

### C. `CHAR_MC_GIRL_01` — Kode `IG1` *(Saran Opsional: Kinasih — Non-Hijab)*
- **Turnaround 3D Matte-Satin:** [turnaround_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/char_mc_girl_01/turnaround_sheet.jpg) (`560.8 KB`)
- **Expression Sheet (7 ekspresi):** [expression_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/char_mc_girl_01/expression_sheet.jpg) (`549.7 KB`)
- **Identitas Kunci:** Non-hijab, **1 kuncir kuda (*single ponytail*)** berpita kuning `#F5C752` bertitik Nusantara (bukan *twin buns*), jaket *cropped* koral-berry `#E87878`, kaos dalam krem, celana cargo teal `#2F989B` + legging dalam abu `#4A4F55`, tas selempang kompas cokelat.
- **Poin Cek & Catatan 3D:**
  - [ ] Konfirmasi gaya rambut **1 kuncir kuda** dan pita kuning sudah final?
  - [ ] Render 3D *lineless matte-satin* sudah konsisten dengan `IB1`, `IB3`, & `IG3`?
  - *Catatan 3D M3:* Maksimal `2` bone sekunder (`Hair_Ponytail_01..02`) dengan batas ayunan `±25 deg` agar tidak menembus punggung.

### D. `CHAR_MC_GIRL_02` — Kode `IG3` *(Saran Opsional: Shafia — Berhijab Bergo)*
- **Turnaround 3D Matte-Satin:** [turnaround_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/char_mc_girl_02/turnaround_sheet.jpg) (`542.8 KB`)
- **Expression Sheet (7 ekspresi):** [expression_sheet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/characters/char_mc_girl_02/expression_sheet.jpg) (`528.2 KB`)
- **Identitas Kunci:** **Hijab instan (*bergo*) sporty** kuning-mustard `#F5C752` menutup rambut & leher rapi (inner krem lembut & pin bintang emas `#FFB703`), tunik petualangan lengan panjang teal `#2F989B` beraksen batik geometris, jogger panjang krem, tas selempang kompas cokelat.
- **Poin Cek & Catatan 3D:**
  - [ ] Cakupan hijab *bergo* (rambut, telinga, leher) & kesopanan tunik lengan panjang sudah sesuai?
  - [ ] Kontras kuning-mustard + teal + pin bintang sudah pas dan ramah anak?
  - *Catatan 3D M3:* Kelim bahu (*tucked shoulder drape*) memakai *smooth weight blend* (`Chest/Neck/Shoulder`) + maks `2` bone lembut tanpa simulasi kain berat; akan diuji otomatis pada rotasi kepala ekstrem (`yaw ±55 deg`, `pitch ±30 deg`).

---

## 4. Formulir Keputusan & Persetujuan User

Silakan balas dengan jawaban singkat (mis. `D1: APPROVE`, `D2: YES`, dst.):

| Kode | Keputusan yang Diminta | Pilihan | Status Saat Ini |
|---|---|---|---|
| **D1-IB1** | Visual `CHAR_MC_BOY_01` (`IB1`) siap masuk produksi 3D final | `APPROVE` / `REVISI (sebutkan)` | `APPROVED (2026-12-18)` |
| **D1-IB3** | Visual `CHAR_MC_BOY_02` (`IB3`) siap masuk produksi 3D final | `APPROVE` / `REVISI (sebutkan)` | `APPROVED (2026-12-18)` |
| **D1-IG1** | Visual `CHAR_MC_GIRL_01` (`IG1`) siap masuk produksi 3D final | `APPROVE` / `REVISI (sebutkan)` | `APPROVED (2026-12-18)` |
| **D1-IG3** | Visual `CHAR_MC_GIRL_02` (`IG3`) siap masuk produksi 3D final | `APPROVE` / `REVISI (sebutkan)` | `APPROVED (2026-12-18)` |
| **D2** | Izin instalasi **Blender LTS** (stabil, gratis) di Windows lokal | `APPROVE` / `TUNDA` | `PENDING` |
| **D3** | Prioritas produksi karakter di M3 Track B | **A (Rekomendasi):** 4 karakter sekaligus di atas 1 *shared rig*<br>**B:** 2 karakter dulu (`IB1 + IG3`), lalu `IB3 + IG1` | `PENDING` |
| **D4** | Arah konsep `SUP_W01` (untuk dibuatkan lembar konsep & riset nama) | **A (Rekomendasi):** Anak Burung Hantu Kayu-Lentera<br>**B:** Kunang-Kunang Bersayap Daun<br>**C:** Tupai Penjaga Daun Huruf<br>**D:** Buatkan preview visual ketiga opsi dulu | `PENDING` |
| **D5** | Izin mulai **M3 Track A** (pekerjaan teknis & pipeline **tanpa** model 3D final) | `APPROVE` / `TUNDA` | `PENDING` |
