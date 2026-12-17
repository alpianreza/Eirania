# EIRANIA — CHARACTER SYSTEM V2 (INDONESIA-FIRST EDITION)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-012` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `Character Designer + Art Director + Animator + 3D Artist` |
| **Tanggal** | `17 Desember 2026 (UTC+7)` |
| **Input** | Arahan user (*Indonesia-First, multi-pilihan karakter termasuk hijab, belajar Bahasa Inggris*), [Konsep Indonesia](./EIRANIA_INDONESIA_CHARACTER_CONCEPTS.md), [Color System](./COLOR_SYSTEM.md), [UI Design System](./UI_DESIGN_SYSTEM.md), & [Audio Direction](../01-foundation/11_AUDIO_AND_VOICE_DIRECTION.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md` & 9 aset `art-source/characters/**/*.jpg` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` 4 Turnaround + 4 Sheet Ekspresi + Uji Skala/Ikon (OK), `CP-2` Hijab Bergo, Ponytail & Peci Anti-Clipping Spec (OK), `CP-3` 11 State Animasi, 2 VO Universal Offline & 10 Aturan Custom Naming (OK) |
| **Validation Results** | `PASS` (QC `EIR-P2-QC-002` — 12.506 B pra-stamp, 9 aset `characters/` terverifikasi, 0 link rusak, 0 model 3D final) |

---

## 1. Ringkasan Roster V2 Indonesia-First & Aset Terverifikasi

Sesuai evolusi arah produk menjadi game petualangan edukasi untuk keluarga Indonesia (**pengantar utama `id-ID` + pembelajaran terstruktur `en-US`**), EIRANIA menghadirkan **4 karakter utama anak Indonesia** usia visual 4–6 tahun dengan tinggi seragam (`1.00 m` / `1:2.8` rasio kepala), **shared base rig**, dan kemampuan belajar **100% setara** di seluruh 6 dunia (`W01`–`W06`):

| ID Kanonik | Kode Konsep | Saran Nama Opsional *(V2)* | Ringkas Gaya & Aksen | Turnaround & Expression Terverifikasi |
| :--- | :---: | :---: | :--- | :--- |
| **`CHAR_MC_BOY_01`** | `IB1` | **Daru** | Rambut gelombang, goggles di dahi, rompi biru langit tenun, jogger zaitun | [turnaround](../../art-source/characters/char_mc_boy_01/turnaround_sheet.jpg) \| [expressions](../../art-source/characters/char_mc_boy_01/expression_sheet.jpg) |
| **`CHAR_MC_BOY_02`** | `IB3` | **Danis** | Peci/kopiah navy berpin bintang, koko-adventure hijau meadow, jogger khaki | [turnaround](../../art-source/characters/char_mc_boy_02/turnaround_sheet.jpg) \| [expressions](../../art-source/characters/char_mc_boy_02/expression_sheet.jpg) |
| **`CHAR_MC_GIRL_01`** | `IG1` | **Kinasih** | Non-hijab **kuncir kuda satu** berpita kuning titik Nusantara, jaket koral-berry, celana teal | [turnaround](../../art-source/characters/char_mc_girl_01/turnaround_sheet.jpg) \| [expressions](../../art-source/characters/char_mc_girl_01/expression_sheet.jpg) |
| **`CHAR_MC_GIRL_02`** | `IG3` | **Shafia** | **Berhijab instan (*bergo*) kuning-mustard** berpin bintang, tunik teal batik, jogger krem | [turnaround](../../art-source/characters/char_mc_girl_02/turnaround_sheet.jpg) \| [expressions](../../art-source/characters/char_mc_girl_02/expression_sheet.jpg) |

- **Uji Skala 1.00 m, Siluet Solid, & Ikon Android `48px`/`64px`/`128px`:** [roster_4char_scale_and_icon_preview.jpg](../../art-source/characters/shared/roster_4char_scale_and_icon_preview.jpg)
- **Konteks Layar Pilih Karakter (4 Kartu Setara):** [ui_character_select_4char_preview.jpg](../../art-source/concepts-indonesia/ui_character_select_4char_preview.jpg)
- **Catatan Arsip V1:** Dokumen dan visual V1 (*Narelo/Talina* `B2/G1` sebelum fokus Indonesia) disimpan utuh di `art-source/_archive/` dan diberi status historis agar tidak membingungkan pipeline Phase 3. **Belum ada file `.blend`/`.fbx`/`.glb`/`.gltf` final sebelum persetujuan akhir Anda.**

---

## 2. Profil Detail, Material & Palet Warna 4 Karakter Utama

Seluruh karakter menggunakan kulit sawo matang hangat Indonesia, mata cokelat hangat ekspresif, sudut tubuh membulat ramah balita, serta permukaan *stylized matte-satin PBR* (kain katun lembut, plester kayu halus, kulit tas cokelat hangat, aksen tenun/batik geometris sederhana agar tetap terbaca bersih di layar ponsel).

### A. `CHAR_MC_BOY_01` (`IB1` — Saran Opsional: *Daru*)
- **Kepribadian & Peran:** Pemberani, ingin tahu, antusias meneliti petunjuk huruf, angka, dan peta.
- **Palet Hex Resmi (`eirania_color_tokens.json`):** Rompi Sky Blue `#5AAAE3` (lis tenun `#EAB85C`/`#F8F1DE`), kaos garis mustard `#EAB85C` & krem `#F8F1DE`, jogger zaitun `#7A8948`, sepatu bot cokelat `#78563E`, goggles bingkai cokelat-kuningan.
- **Detail Turnaround:** Tali goggles melingkar utuh di tampak samping & belakang; kompas bintang menempel konsisten di pinggul; tinggi bahu `0.65 m` & pinggul `0.40 m`.

### B. `CHAR_MC_BOY_02` (`IB3` — Saran Opsional: *Danis*)
- **Kepribadian & Peran:** Sopan, penuh empati, teliti, hangat menyemangati anak saat mencoba kembali.
- **Palet Hex Resmi:** Peci navy `#1F2D4D` (pin kompas emas `#FFB703` di pelipis depan-kiri), kemeja koko lengan pendek meadow `#52B788` (bordir kerah emas `#FFB703`), jogger khaki `#F8F1DE`, tas selempang cokelat, sneakers putih-navy.
- **Detail Turnaround:** Selempang tas melintang mulus di dada & punggung; tinggi peci mengikuti batas `1.00 m` agar tinggi kamera tetap identik dengan karakter lain.

### C. `CHAR_MC_GIRL_01` (`IG1` — Saran Opsional: *Kinasih*, Non-Hijab Kuncir Kuda)
- **Kepribadian & Peran:** Lincah, ceria, imajinatif, gemar berkreasi dan menemukan pola warna-bentuk.
- **Palet Hex Resmi:** Pita kuncir kuning `#F5C752` (titik putih/emas Nusantara), jaket cropped koral-berry `#E87878`, kaos dalam `#F8F1DE`, celana cargo teal `#2F989B` + legging pendek abu `#4A4F55`, tas selempang kompas cokelat, sneakers pastel.
- **Detail Rambut Kuncir Kuda Satu:** Poni tipis ramah + satu *ponytail* di puncak belakang kepala agar tampak dinamis di tampak samping/belakang dan berbeda langsung dari siluet *IG3* berhijab maupun *IB1/IB3*. *(Terverifikasi seragam: keempat turnaround `IB1`, `IB3`, `IG1`, `IG3` serta seluruh sheet ekspresi memakai rendering 3D matte-satin PBR tanpa garis tinta 2D, dan `roster_4char_scale_and_icon_preview.jpg` disusun langsung dari turnaround & ekspresi terverifikasi tersebut).*

### D. `CHAR_MC_GIRL_02` (`IG3` — Saran Opsional: *Shafia*, Berhijab *Sporty*)
- **Kepribadian & Peran:** Ramah, percaya diri, penyayang, suka bercerita dan mengajak bermain kosakata `id-ID`/`en-US`.
- **Palet Hex Resmi:** Hijab *bergo* kuning-mustard `#F5C752` (inner krem lembut & pin bintang `#FFB703` di pelipis kiri), tunik petualang lengan panjang teal `#2F989B` (aksen motif batik geometris di saku & hem bawah), jogger panjang krem `#F8F1DE`, tas selempang kompas cokelat, sneakers krem-teal.
- **Desain Hijab Ramah Anak & Mobile:** Hijab menutup rambut dan leher sepenuhnya tanpa celah saat menoleh, membentuk kelim bahu kompak (*tucked shoulder drape*) sehingga bebas kain panjang tipis yang rentan *clipping*.

---

## 3. Spesifikasi Rigging, Geometri & Pipeline Colab Ultra (`Unity 6 LTS`)

| Parameter Aset Karakter | Target Teknis Android Mid-Range (30–60 FPS) | Aturan Khusus V2 (4 Karakter) |
| :--- | :--- | :--- |
| **Proporsi & Skala** | Tinggi total `1.00 m` (`Unity 1 unit = 1 m`), rasio kepala `1 : 2.8` | Peci (`IB3`), goggles (`IB1`), *ponytail* (`IG1`), dan *bergo* (`IG3`) tetap berada di koridor batas atas `1.00 m` |
| **Polycount Triangle** | `6.000 – 10.000 tris` (`LOD0`), `LOD1 ~50%`, `LOD2 ~25%` | Gabungkan pakaian berkerah/hijab bersih dengan *retopology* ringkas |
| **Kerangka Tulang (Rig)** | **1 *Shared Base Humanoid/Custom Rig* (`35–45 bone`)** | Tambah max `1–2 bone` sekunder opsional pada ujung *ponytail* (`IG1`); *bergo* (`IG3`) mengikuti rotasi leher-bahu halus tanpa simulasi kain berat |
| **Material & Tekstur** | Maks `1–2 material` per karakter; atlas `1024x1024` (**ASTC 6x6**) | Terapkan *Fresnel rim light* `+15–20%` pada URP Mobile shader agar seluruh karakter terpisah jelas di 6 dunia |
| **Peran Colab Ultra** | *Texture/AO baking*, validasi polycount, & render *turntable* 360 otomatis | Colab membantu proses batch aset `colab/`, BUKAN pengganti Unity 6 Editor atau build Android final |

---

## 4. Ekspresi Wajah (`7 State`), Lip-Sync & 2 Profil VO Universal Offline

### A. 7 Ekspresi Wajib + 2 State Belajar Tambahan
Mengacu langsung pada keempat lembar `expression_sheet.jpg`:
1. **`Neutral`** (senyum hangat alami, kedip mata periodik tiap `3–5 dtk`).
2. **`Happy`** (senyum lebar ceria, mata berbinar — jawaban benar & mencoba).
3. **`Sad`** (ekspresi empatik sangat lembut, alis turun tipis tanpa tangisan atau wajah marah saat anak keliru).
4. **`Surprised`** (mata membesar lucu & mulut `'O'` saat rahasia dunia terbuka).
5. **`Curious`** (kepala miring ringan `~8–12 deg`, alis terangkat ramah saat mengajak menebak).
6. **`Thinking`** (tangan menyentuh dagu, lirikan mata ke atas memberi jeda berpikir).
7. **`Excited`** (tawa lebar ceria penuh semangat saat merayakan bintang usaha).
*(Ditambah ekspresi `Listening` menyimak ketukan anak & `Encouraging` mengangguk suportif).*

### B. Strategi 2 Profil VO Universal Offline & Lip-Sync `id-ID` / `en-US`
- **Efisiensi 2 Profil Suara:** Guna menjaga ukuran AAB `<= 150 MB` dan paket dunia `<= 60–90 MB`, keempat karakter berbagi **2 profil suara universal** (`VOICE_HERO_BOY` untuk `CHAR_MC_BOY_01` & `02`; `VOICE_HERO_GIRL` untuk `CHAR_MC_GIRL_01` & `02`).
- **Pemisahan Bahasa Native & Tanpa Hardcode Nama:** Tiap profil memiliki pengisi suara **native Indonesia (`id-ID`)** dan **native American English (`en-US`) terpisah** untuk mendukung metode *Indonesia-First + Belajar Bahasa Inggris*, **tanpa pernah menyebut nama karakter di rekaman audio** dan **tanpa live online TTS**.
- **Sinkronisasi Mulut (`18 Blendshapes` Mobile):** Memakai blendshape ringan (`jawOpen`, `mouthSmile`, `mouthO`, `mouthFunnel`, `mouthFrownSoft`, `browUp/Sad`, `eyeBlink_L/R`) yang digerakkan metadata viseme/amplitudo audio `id-ID` maupun `en-US`.

---

## 5. Panduan 11 State Animasi Wajib

Seluruh state dijalankan melalui *Unity Animator Controller* terpusat yang dipakai bersama oleh keempat karakter (`IB1`, `IB3`, `IG1`, `IG3`):
1. `Idle` (napas halus, kedip acak, lambaian ramah jika diam `> 8 dtk`).
2. `Walking` (langkah ringan `1.4 m/s`, ayunan lengan membulat ceria).
3. `Running` (lari playful `2.6 m/s` dengan *squash-and-stretch* halus `5–8%`, menjaga hijab/tali tas tetap stabil).
4. `Jumping` (lompatan pendek `0.35 m` saat melompati batu atau diketuk anak).
5. `Talking` (gestur tangan ringan + *lip-sync* aktif selaras suara `id-ID`/`en-US`).
6. `Happy` (tepuk tangan ceria & goyang bahu hangat).
7. `Sad` (geleng kepala lembut + bahu sedikit turun `0.8 dtk`, langsung berlanjut mengajak coba lagi).
8. `Surprised` (lonjakan kecil ringan `10 cm` penuh rasa takjub).
9. `Celebrating` (putaran tarian kecil `~1.8 dtk` + animasi bintang akhir aktivitas).
10. `Interaction` (menunjuk objek target pada `Hint Level 1–2` & menunduk menaruh benda).
11. `Sleepy / Rest` (menguap manis & melambai selamat istirahat saat `Session Time Limiter` berakhir).

---

## 6. Kontrak Custom Character Naming (4 ID Kanonik Independen)

Sistem mengikuti **10 Aturan Wajib** di [UI Design System](./UI_DESIGN_SYSTEM.md) Bagian 5 dengan penyesuaian V2:
- **Empat ID Kanonik Tetap:** `CHAR_MC_BOY_01`, `CHAR_MC_BOY_02`, `CHAR_MC_GIRL_01`, `CHAR_MC_GIRL_02` tidak pernah berubah mengikuti nama kustom.
- **Konfigurasi Independen & Validasi:** Orang tua mengisi keempat nama secara terpisah di onboarding maupun **Parent Dashboard** di balik **Parent Gate** (`1–16` karakter Latin + spasi/`-`/`'`, filter kata tak pantas `id-ID`/`en-US`, imbauan privasi COPPA memakai nama panggilan, tersimpan offline di SQLite `child_character_names`, dan aman dari layout rusak via `TMP_Text Auto Size + Ellipsis`).
- **Rantai Fallback 3 Tingkat:** Nama kustom valid -> saran opsional (`Daru`, `Danis`, `Kinasih`, `Shafia`) bila diaktifkan -> fallback universal (`"Sahabat"` pada mode default `id-ID`, `"Friend"` pada `en-US`) di teks UI & subtitle (`{active_char_name}`).

---

## 7. Gerbang Persetujuan Sebelum Masuk Produksi 3D (Phase 3)

Dokumen dan 9 aset visual `art-source/characters/` siap ditinjau sebagai dasar produksi model 3D. **Model 3D final (`.blend`, `.fbx`, `.glb`) baru dimulai setelah Anda memberi persetujuan akhir** atas:
1. Finalisasi keempat lembar *Turnaround* & *Expression* V2 Indonesia (`IB1`, `IB3`, `IG1` kuncir kuda, `IG3` berhijab).
2. Urutan prioritas rigging Phase 3 Vertical Slice (apakah langsung membangun *shared rig* untuk keempat karakter sekaligus di `W01_LETTER_FOREST`, atau 1 pasangan dulu diikuti 2 variasi berikutnya).
