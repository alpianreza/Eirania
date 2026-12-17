# EIRANIA — UI DESIGN SYSTEM (PHASE 2.7)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-010` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `UI/UX Designer + Product Architect` |
| **Tanggal** | `17 Desember 2026 (UTC+7)` |
| **Input** | [PRD](../01-foundation/01_PRD_Product_Requirement_Document.md), [Visual Direction](../01-foundation/05_Visual_Direction_Document.md), [Tech Arch](../01-foundation/04_Technical_Architecture.md), [Bilingual Arch](../01-foundation/07_BILINGUAL_LANGUAGE_ARCHITECTURE.md), [Color System](./COLOR_SYSTEM.md), & mockup UI |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\UI_DESIGN_SYSTEM.md` & 2 mockup UI `art-source/design-system/ui_*.jpg` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Dual-Persona HUD Anak & Parent Mockups (OK), `CP-2` Ergonomi Hitbox Usia 2–7 Thn & Tipografi Bilingual (OK), `CP-3` Kontrak 10 Aturan Custom Character Naming & Spesifikasi Unity (OK) |
| **Validation Results** | `PASS` (QC `EIR-P2-QC-001` — 10.385 B pra-stamp, 10/10 aturan Custom Naming, 2 mockup UI terverifikasi) |

---

## 1. Filosofi UI Dua Persona & Mockup Visual Terverifikasi

EIRANIA memisahkan antarmuka secara tegas menjadi dua lapis pengalaman agar anak tidak terdistraksi oleh pengaturan orang tua dan tidak merasa berada dalam aplikasi ujian:
1. **Kids Play UI (`Usia 2–7 Tahun`):** *Voice-first*, ruang pandang lega, tombol besar membulat, demonstrasi visual langsung, **nol iklan, nol countdown timer tekanan, nol streak flame, nol tombol pembelian**, dan tanda salah berbentuk pendar ramah (`#FFE08A`). Mockup terverifikasi: layar pilih 4 karakter [ui_character_select_4char_preview.jpg](../../art-source/concepts-indonesia/ui_character_select_4char_preview.jpg) (`"Pilih Sahabat Petualanganmu!"`) & HUD gameplay [ui_kids_hud_and_world_card.jpg](../../art-source/design-system/ui_kids_hud_and_world_card.jpg).
2. **Parent Onboarding & Dashboard (`Khusus Dewasa`):** Terkunci di balik **Parent Gate** (perkalian acak atau tahan tombol 3 detik), berbahasa Indonesia utama yang ramah orang tua, menyediakan pengaturan **Custom Character Naming (4 karakter independen)**, mode **ID + Belajar EN** (default), batas waktu harian, dan ringkasan perkembangan anak. Mockup terverifikasi: [ui_parent_dashboard_and_naming.jpg](../../art-source/design-system/ui_parent_dashboard_and_naming.jpg).

---

## 2. Grid Responsif Android, Safe Area & Ergonomi Sentuh Anak

- **Orientasi & Skala Kanvas (`Unity CanvasScaler`):** *Landscape-first* untuk kenyamanan dua tangan di ponsel `20:9` hingga tablet `4:3`; mode `Scale With Screen Size` (`1920x1080`, *Match Width/Height* `0.5`).
- **Safe Area Android:** Seluruh elemen interaktif mematuhi `Screen.safeArea` dengan padding tambahan minimal `>= 24 dp` (poni kamera depan) dan `>= 36–48 dp` di sudut melengkung layar ponsel modern.
- **Target Sentuh Minimum & Debounce Anti-Frustrasi:**

| Kelompok Usia (`age_tier`) | Minimum Hitbox (`dp`) | Jarak Antar-Elemen (`dp`) | Debounce & Toleransi Sentuh |
| :--- | :---: | :---: | :--- |
| **`TIER_A` (2–3 Tahun)** | `>= 72 – 96 dp` | `>= 16 – 24 dp` | Jeda `250 ms` anti *double-tap* liar; area *drag* luas dengan *snap magnet* lembut |
| **`TIER_B` (3–5 Tahun)** | `>= 64 – 72 dp` | `>= 16 dp` | Jeda `250 ms`; ikon + audio selalu menyertai label |
| **`TIER_C` (5–7 Tahun)** | `>= 56 – 64 dp` | `>= 12 – 16 dp` | Tetap memakai tombol ramah sentuh; mendukung pilihan kalimat pendek |
| **Parent Dashboard & Gate** | `>= 56 dp` | `>= 12 dp` | Tombol `Simpan` lebar & kontras `AA` (`#1B75B0` + `#FFFFFF`); Parent Gate jauh dari area bermain |

---

## 3. Tipografi Ramah Pembaca Awal & Ketahanan Lokalisasi Bilingual

1. **Font Anak (*Single-Storey & Anti-Ambiguitas*):** Teks belajar (`A–Z`, `a–z`, `0–9`) **wajib** memakai *rounded sans-serif* dengan huruf **`a` dan `g` tingkat tunggal (*single-storey*)** serta pembedaan visual jelas antara `I` kapital, `l` kecil, dan angka `1`. *(Kandidat berlisensi terbuka `SIL Open Font License`: **Andika / Fredoka / Nunito** — penetapan 1 pasangan resmi diselesaikan pada audit UI Phase 3).*
2. **Font Orang Tua:** Sans-serif bersih (`Heading 24–28 sp`, `Card Title 18–20 sp`, `Body 14–16 sp`, `Meta 12–13 sp`) berpusat pada `#1F2D4D` dan `#4A5B7C` di atas `#FFF9EF` / `#FFFFFF`.
3. **Aturan Bilingual (`id-ID` Utama + Belajar `en-US`):**
   - Konfigurasi bawaan adalah **`ID + Belajar EN`** (`ui_locale = 'id-ID'`, `language_mode = 'BILINGUAL'` — pengantar antarmuka Bahasa Indonesia + pembelajaran kosakata/fonik/frasa `en-US` terstruktur), dengan opsi `Indonesia` (`ID_ONLY`) dan `English (US)` (`EN_ONLY`) tetap dapat dipilih kapan saja.
   - Semua kontainer teks menyediakan **+30% ruang ekspansi lebar** untuk variasi panjang kata Indonesia vs Inggris.
   - **Kapsul Subtitle Gameplay:** Latar `#1F2D4D`, teks `#FFF9EF` (`13.01:1 AAA`), maksimal 1–2 baris singkat (contoh: `"Cari huruf A! • Apel / Apple"`), selalu tersinkron dengan pemutaran audio `AudioService` tanpa pernah memotong teks di tengah kata.
   - Nol teks *hardcode* di skrip C#; seluruh string diambil dari `Localization/{id-ID,en-US}/UI.json` & `Instructions.json`.

---

## 4. Katalog Komponen Inti & Interactive States

| Komponen UI | Token Warna (`eirania_color_tokens.json`) | Spesifikasi State (`Normal / Pressed / Hint / Reward`) |
| :--- | :--- | :--- |
| **`hud.backButton`** | Fill `#FFB703`, Ikon `#1F2D4D` (`7.81:1 AAA`), border `#E2D9C8` | Normal `72 dp` bulat -> Pressed scale `0.94` (`100 ms`) -> Kembali ke Adventure Map / Pintu Keluar Lembut |
| **`hud.replayAudioButton`** | Fill `#3AA6E8`, Ikon `#1F2D4D` (`5.06:1 AA`) — *dilarang putih* | Normal `72 dp` -> Berdenyut skala halus `1.04x` saat narasi diputar ulang |
| **`hud.parentGateButton`** | Fill `#FFF9EF`, Ikon `#4A5B7C`, border `#E2D9C8` | Min `56 dp` di kanan atas; memicu tantangan perkalian acak / tahan 3 detik |
| **`hud.choiceTile`** | Card `#FFFFFF`, Teks `#1F2D4D`, border `#E2D9C8` | Normal -> Hint Level 1–2 `#FFE08A` + ring `#FFB703` (`10.57:1 AAA`) -> Benar `#52B788` + partikel bintang; salah memantul pelan tanpa tanda merah |
| **`hud.subtitlePill`** | Fill `#1F2D4D`, Teks `#FFF9EF` (`13.01:1 AAA`) | Menampilkan badge `{active_char_name}` (fallback `"Sahabat"`) + teks terarah `ID + Belajar EN` (`"Cari huruf A! • Apel / Apple"`) |
| **`parentDashboard.primaryButton`** | Fill `#1B75B0`, Teks `#FFFFFF` (`4.98:1 AA`) | Min tinggi `56 dp`; status `Disabled` menurunkan saturasi secara eksplisit bila validasi form belum terpenuhi |

---

## 5. Kontrak UX & Rekayasa Custom Character Naming (10 Aturan Wajib)

Mengacu langsung pada keputusan konfigurasi nama karakter oleh orang tua dan mockup [ui_parent_dashboard_and_naming.jpg](../../art-source/design-system/ui_parent_dashboard_and_naming.jpg):

| # | Ketentuan Produk & User | Spesifikasi UX & Implementasi Teknis |
| :---: | :--- | :--- |
| **1** | **`Daru, Danis, Kinasih, Shafia` sebagai saran opsional *(V2 Indonesia)*** | Tidak dikunci permanen; tombol *"Gunakan Saran"* mengisi cepat `"Daru"` (`CHAR_MC_BOY_01`), `"Danis"` (`CHAR_MC_BOY_02`), `"Kinasih"` (`CHAR_MC_GIRL_01` kuncir kuda), atau `"Shafia"` (`CHAR_MC_GIRL_02` berhijab). *(Saran V1 Narelo/Talina diarsipkan).* |
| **2** | **Input nama saat onboarding anak** | Pada langkah setup profil yang **dikendalikan orang tua**, tampil kartu opsional penamaan keempat karakter bersama saran cepat dan privasi tip (*nickname*, bukan nama asli resmi anak). |
| **3** | **Ubah kapan saja di Parent Dashboard** | Tersedia kartu khusus **"Nama Karakter (Opsional)"** di Parent Dashboard (hanya dapat dibuka setelah melewati **Parent Gate**). |
| **4** | **Konfigurasi independen 4 karakter (`BOY_01..GIRL_02`)** | Empat field terpisah dan tombol reset saran independen; mengubah atau mengosongkan nama satu karakter tidak memengaruhi tiga karakter lainnya. |
| **5** | **Internal ID kanonik tetap terkunci** | Kode sistem, prefab Unity, save progres, & database selamanya memakai ID **`CHAR_MC_BOY_01`**, **`CHAR_MC_BOY_02`**, **`CHAR_MC_GIRL_01`**, dan **`CHAR_MC_GIRL_02`**, tidak pernah berubah mengikuti string *display name*. |
| **6** | **Offline-first SQLite & sync saat online** | Disimpan pada tabel SQLite lokal `child_character_names(child_id, character_id, display_name, used_suggestion, updated_at)` untuk keempat ID dan disinkronkan ke Supabase di balik Parent Gate (`auth.uid() = parent_id`, LWW UTC). |
| **7** | **Konsistensi UI, subtitle, profil, & dialog teks** | Seluruh layar menggunakan `CharacterDisplayNameResolver` untuk mengganti `{active_char_name}` serta `{char_mc_boy_01_name}`..`{char_mc_girl_02_name}`. **Rekaman 2 profil VO universal (`BOY`/`GIRL`) tetap offline tanpa hardcode nama & tanpa live TTS**. |
| **8** | **Validasi input ketat & privasi COPPA** | `Trim()` spasi tepi + rapikan spasi ganda; panjang **`1–16 karakter`** (boleh `""` untuk memakai fallback); izinkan huruf Latin + spasi + `-` + `'`; **tolak** emoji, tag markup `<...>`, karakter kontrol, URL, angka-saja, serta kata terlarang (`id-ID`/`en-US`) offline. Tampilkan pesan lembut `#C24D3A` khusus layar orang tua bila ditolak. |
| **9** | **Tahan nama kosong & panjang maks 16 karakter** | Setiap `TMP_Text` penampil nama memakai **Auto Size (`14–24 sp`)** + **`Overflow: Ellipsis`** + batas lebar aman kartu sehingga `"A"` hingga `"AAAAAAAAAAAAAAAA"` maupun kosong tidak pernah menggeser ikon audio atau memecah UI. |
| **10** | **Rantai fallback deterministik 3 tingkat** | Jika nama tidak diisi/ditolak: **Tier 1:** `display_name` kustom valid -> **Tier 2:** Saran opsional (`"Daru"`, `"Danis"`, `"Kinasih"`, `"Shafia"`) jika opsi saran aktif (`used_suggestion = 1`) -> **Tier 3:** Fallback lokal universal (**`"Sahabat"`** default `id-ID` / **`"Friend"`** di `en-US`). |

---

## 6. Implementasi Unity 6 LTS & Pemisahan Layer UI

- **Layer Gameplay Anak (`Kids HUD`, `World Card`, `Feedback Overlay`):** Disarankan memakai **Unity uGUI + TextMeshPro** karena kompatibilitas tinggi dengan efek pendar lembut, partikel 2D perayaan, dan skema animasi tween responsif pada perangkat Android mid-range.
- **Layer Orang Tua (`Onboarding Setup`, `Parent Dashboard`, `Child Profile List`):** Dapat menggunakan **Unity UI Toolkit (`UXML` + `USS`)** atau **uGUI modular** yang membaca variabel warna dari `eirania_color_tokens.json` guna mempercepat tata letak kartu adaptif ponsel vs tablet.

---

## 7. Keputusan Desain Belum Final (Terbuka untuk Review User)

1. **Penetapan Pasangan Font Resmi:** Memilih final di antara kombinasi **Fredoka + Nunito** atau **Andika + Nunito** setelah uji keterbacaan huruf `a`, `g`, `I`, `l`, `1` langsung di resolusi Android 1080p pada awal Phase 3.
2. **UI Framework Parent Dashboard:** Mengonfirmasi penggunaan **Unity UI Toolkit** khusus Parent Dashboard atau menyamakan seluruh layar ke **uGUI** agar pemeliharaan UI engineer di Phase 3–4 paling efisien.
3. **Akses Ganti Bahasa Cepat di Layar Anak:** Menentukan apakah ikon globe pengganti bahasa di luar Parent Dashboard cukup diproteksi **Parent Gate singkat** selain dari pengaturan utama Parent Dashboard.
