# EIRANIA — GAME DESIGN DOCUMENT (GDD)

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-002` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Game Designer` |
| **Tanggal** | 17 Desember 2026 (Rev 1.1 — Master Init & Bilingual Core) |
| **Input** | Master Project Initialization (Bagian 3–9), Bilingual System, & [PRD](./01_PRD_Product_Requirement_Document.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\02_GDD_Game_Design_Document.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Core Loops & Ergonomi (OK), `CP-2` Desain 6 Dunia & Companion (OK), `CP-3` Gamifikasi Sehat & Vertical Slice (OK) |
| **Validation Results** | PASS (Rev 1.1) — 11.025 bytes pra-finalisasi, 124 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [PRD](./01_PRD_Product_Requirement_Document.md) | [LDD](./03_LDD_Learning_Design_Document.md) | [Tech Arch](./04_Technical_Architecture.md) | [Visual](./05_Visual_Direction_Document.md) | [Brand](./06_Brand_Identity_Document.md) | [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [ID Curr](./08_INDONESIAN_CURRICULUM.md) | [EN Curr](./09_ENGLISH_CURRICULUM.md) | [Bilingual Guide](./10_BILINGUAL_CONTENT_GUIDELINES.md) | [Audio/Voice](./11_AUDIO_AND_VOICE_DIRECTION.md)

---

## 1. Pilar Desain Gameplay

1. **Tactile Fantasy Sandbox:** Dunia bukan sekadar menu datar; setiap wilayah merespons sentuhan anak (semak bergetar, kunang-kunang terbang, karakter menoleh dan tertawa).
2. **Errorless Friendly Learning:** Kesalahan dianggap bagian alami eksplorasi; game memandu dengan lembut hingga anak selalu berakhir dengan rasa berhasil (*success closure*).
3. **Zero-Text Dependency (2–4 Tahun):** Semua mekanik inti dapat dipelajari lewat *signifier* visual (cahaya, animasi tangan, pantulan objek) dan arahan suara pendek.
4. **Reward for Effort:** Bintang dan koleksi diberikan atas partisipasi dan ketuntasan, bukan kecepatan atau skor kompetitif.

---

## 2. Core Gameplay Loops

```text
[MICRO LOOP (15–45 detik — 1 Tantangan)]
Dengar/Lihat Demo Suara -> Sentuh/Seret/Jejak Objek 3D -> Umpan Balik Seketika (Animasi + SFX)
   ├── Tepat -> Konfeti Lembut + Suara Apresiasi -> Lanjut Tantangan Berikutnya
   └── Keliru -> Reaksi Menggemaskan + Hint Bertahap -> Anak Berhasil Menuntaskan

[MESO LOOP (3–6 menit — 1 Sesi Aktivitas)]
Pilih Spot Aktivitas di Dunia -> Selesaikan 3–5 Tantangan Adaptif -> Dapat Bintang Usaha
   -> Buka 1 Stiker / Artefak Koleksi -> Companion Merayakan + Tawarkan Istirahat/Lanjut

[MACRO LOOP (Hari ke Hari)]
Jelajahi Adventure Map -> Selesaikan 1–2 Misi Harian Lembut -> Kumpulkan Koleksi Pribadi
   -> Bangun Kepercayaan Diri -> Buka Area Dunia Baru Secara Bertahap
```

---

## 3. Kontrol, Kamera & Ergonomi Sentuh Anak (2–7 Tahun)

### A. Aturan Input & Toleransi Motorik
- **Kamera Eksplorasi:** Sudut **3/4 isometrik lembut** (pitch 32–38 derajat, FOV 38–42 derajat) dengan *panning* terbatas (tidak bisa tersesat di balik dinding) dan *tap-to-move* atau *tap-to-interact* sebagai kontrol utama agar anak 2 tahun tidak kesulitan menggunakan joystick virtual.
- **Gestur Diizinkan per Tier:**
  - `TIER_A` (2–3 thn): *Single Tap* dan *Drag-to-Zone* dengan radius **magnetic snap** lebar (`>= 96 dp` area target).
  - `TIER_B` (3–5 thn): *Tap*, *Drag & Drop*, dan *Tracing* jalur huruf/angka dengan toleransi lebar (`corridor tolerance 48–64 dp`).
  - `TIER_C` (5–7 thn): *Multi-step Sort*, *Sequence Builder*, & *Tracing* presisi sedang (`36–48 dp`).
- **Anti-Spam Touch Guard:** Debounce 250 ms pada tombol navigasi agar ketukan tidak sengaja berulang pada balita tidak me-skip dialog/transisi.

---

## 4. Adventure Map & Hub Dunia

**Pulau Utama EIRANIA (Adventure Map 3D)** menampilkan keenam bioma dunia dalam satu diorama panorama yang ramah mata:
- **Navigasi:** Anak cukup menggeser kamera horizontal ringan atau mengetuk ikon bioma besar beranimasi (plus penunjuk suara saat disorot).
- **Misi Harian Lembut (*Daily Learning Missions*):** Maksimal 2 misi ringan per hari (mis. *"Cari 3 huruf bercahaya di Letter Forest"*). Tidak hangus secara menghukum bila terlewat hari berikutnya.
- **Taman Koleksi (*Personal Collection*):** Ruang diorama kecil tempat stiker/artefak yang diraih anak muncul sebagai dekorasi hidup yang bisa disentuh.

---

## 5. Desain Enam Dunia Pembelajaran

| Kode & Nama Dunia | Supporting Character (TBC Phase 2) | Identitas Dunia & Ambient Life | Mekanik & Materi Inti | 5 Aktivitas Pembelajaran (Master Init) | Koleksi & Reward |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`W01` Letter Forest** | Makhluk hutan / NPC orisinal *(TBC Phase 2)* | Hutan ajaib berpohon huruf bercahaya, kupu-kupu, jamur memantul, aliran sungai | Alfabet A–Z, besar/kecil, phonics, suku kata, kata, baca awal, kalimat, **vocabulary** | 1. Mencari huruf<br>2. Menyusun huruf<br>3. Mencocokkan suara & huruf<br>4. Membentuk kata<br>5. Mengenali objek dari huruf awal | Biji Huruf Bercahaya & Stiker Hutan |
| **`W02` Number Island** | Makhluk pulau / NPC orisinal *(TBC Phase 2)* | Pulau pantai tropis, jembatan bambu, kepiting menari, ombak tenang, pohon kelapa | Angka 1–100, berhitung, perbandingan, tambah, kurang, perkalian dasar, pola angka | 1. Menghitung objek<br>2. Mengumpulkan angka<br>3. Menyelesaikan tantangan matematika<br>4. Mengelompokkan objek<br>5. Memecahkan teka-teki angka | Kerang Bintang & Patung Pasir Angka |
| **`W03` Color Village** | Pengrajin desa / NPC orisinal *(TBC Phase 2)* | Desa pelangi artistik, kincir warna berputar, air mancur warna, kanvas awan | Warna, bentuk, menggambar, mewarnai, pola, pengenalan objek, aktivitas kreatif | 1. Mencocokkan warna<br>2. Menggambar objek<br>3. Mewarnai lingkungan<br>4. Menyusun bentuk<br>5. Membuat pola | Kuas Ajaib & Lencana Pelukis Desa |
| **`W04` Animal Jungle** | Penjaga rimba / NPC orisinal *(TBC Phase 2)* | Hutan rimba ramah, air terjun, burung berkicau, buah bergoyang, awan hujan/cerah | Hewan, tumbuhan, buah, sayur, alam, lingkungan, cuaca, bagian tubuh | 1. Mengenal hewan<br>2. Mendengar suara hewan<br>3. Mencocokkan habitat<br>4. Mengenal tumbuhan<br>5. Eksplorasi lingkungan | Lencana Penjelajah Alam & Tanaman Hias |
| **`W05` Puzzle Mountain** | Penjelajah kristal / NPC orisinal *(TBC Phase 2)* | Pegunungan kristal berkilau, kereta tambang kayu, gerbang batu runik, salju lembut | Memori, logika, klasifikasi, urutan, kesadaran spasial, pemecahan masalah, pola | 1. Puzzle<br>2. Memory cards<br>3. Menyusun urutan<br>4. Mencari perbedaan<br>5. Mengelompokkan objek | Kristal Logika & Topi Pendaki |
| **`W06` Story Castle** | Penjaga pustaka / NPC orisinal *(TBC Phase 2)* | Kastil buku cerita raksasa, menara awan, lentera melayang, halaman pop-up 3D | Cerita interaktif, kosakata, pemahaman dengar, membaca, English dasar, *story-based* | 1. Cerita interaktif<br>2. Memilih alur cerita<br>3. Mengenali karakter<br>4. Menjawab pertanyaan sederhana<br>5. Mendengarkan narasi | Buku Dongeng Emas & Mahkota Cerita |

---

## 6. Sistem Karakter Utama Anak Manusia & Supporting Characters

Pemain memilih satu dari **4 karakter utama anak Indonesia (`CHAR_MC_BOY_01` `IB1`, `CHAR_MC_BOY_02` `IB3` berkopiah, `CHAR_MC_GIRL_01` `IG1` kuncir kuda satu, `CHAR_MC_GIRL_02` `IG3` berhijab *bergo*; usia visual 4–6 tahun, *shared base rig* `1.00 m`; saran nama opsional *Daru, Danis, Kinasih, Shafia* dapat diubah orang tua)** yang **menjelajahi seluruh 6 dunia** dengan kemampuan belajar **100% setara** tanpa stereotip gender. Hewan lucu, makhluk fantasi, dan NPC di setiap dunia hanya berperan sebagai **Supporting Characters** yang membantu penjelasan, petunjuk, dan cerita. Di layar UI, subtitle, dan dialog teks, nama karakter disuntikkan dinamis lewat `{active_char_name}` (*fallback* `"Sahabat"` / `"Friend"`), sementara audio VO offline menggunakan **2 profil suara universal** (laki-laki & perempuan) tanpa hardcode nama. Seluruh karakter utama mendukung minimal **10 state animasi** (+ mode **Indonesia-First + Belajar Inggris** tanpa mencampur bahasa secara acak dalam 1 instruksi):
1. `Idle` (bernapas lembut, berkedip, menoleh sesekali, melambaikan tangan saat lama tidak disentuh).
2. `Walking` (berjalan santai mengikuti jalur hub).
3. `Running` (berlari antusias saat menuju mini-game atau mengejar objek).
4. `Jumping` (melompat ringan saat melewati rintangan atau merespons ketukan pada karakter).
5. `Talking` (gerak bibir, ekspresi wajah, & tangan sinkron dengan ritme narasi serta *lip-sync* `id-ID` maupun `en-US`).
6. `Happy` (tersenyum lebar, bertepuk tangan/bergoyang saat anak mencoba).
7. `Sad` (ekspresi empatik lembut — *bukan marah/kecewa* — saat objek salah tempat, langsung beralih memberi semangat).
8. `Surprised` (mata membesar lucu ketika menemukan rahasia ambient atau kejutan).
9. `Celebrating` (tarian kecil penuh kegembiraan di akhir mini-game bersama konfeti).
10. `Interaction` (melambai, menunjuk objek target untuk hint, atau mengelus/merespons ketukan anak).

---

## 7. Mekanisme Hint 3 Tingkat & Anti-Dark-Patterns

### Alur Scaffolding Ramah (Tanpa Hukuman)
- **Percobaan 1 Keliru:** Objek memantul pelan ke posisi awal dengan suara boing lembut (bukan buzzer keras) + suara hangat: *"Hampir tepat, coba lihat lagi!"*
- **Percobaan 2 Keliru (`Hint Level 1 — Visual + Suara`):** Companion menunjuk target (`Interaction`), objek target berpendar emas lembut, dan instruksi suara diulang lebih pelan.
- **Percobaan 3 Keliru (`Hint Level 2 — Guided Demo`):** Animasi tangan/cahaya memperagakan jalur jawaban; distraktor lain memudar tipis sehingga anak hampir pasti berhasil dan tetap mendapat penghargaan usaha.

### Daftar Larangan Keras (Anti-Dark-Patterns)
- **DILARANG:** Mengurangi bintang/poin saat salah; memberi nyawa terbatas (*hearts/energy*); memasang *countdown timer* yang memaksa anak terburu-buru; hukuman putus *streak* harian; notifikasi mendesak (*"Sahabatmu sedih kamu tidak main hari ini!"*); iklan; atau **pembelian impulsif** di ruang bermain anak.

---

## 8. Spesifikasi Vertical Slice (Phase 3)

| Elemen Vertical Slice | Spesifikasi Terkunci untuk Phase 3 |
| :--- | :--- |
| **Lokasi** | `W01_LETTER_FOREST` — 1 area pembuka kecil (sungai mini, 3 pohon bergoyang, rumput shader gerak, portal mini-game) |
| **Karakter** | **4 Karakter Anak Indonesia (`CHAR_MC_BOY_01` `IB1`, `CHAR_MC_BOY_02` `IB3`, `CHAR_MC_GIRL_01` `IG1` kuncir kuda, `CHAR_MC_GIRL_02` `IG3` berhijab)** — *shared base rig*, 10 state animasi minimum, 2 profil VO universal offline `id-ID` & `en-US`, & *display name* `{active_char_name}` *(acuan `EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md` DRAFT; model 3D final menunggu izin user)* |
| **Mini-Game** | **Mengenal & Mencocokkan Huruf `A–E`** (mode `id-ID`, `en-US`, & `Bilingual` + audio + subtitle + demo visual) |
| **Sistem** | Adaptive Engine dasar untuk node `LF.ALPHA.A..E` per locale tersimpan ke SQLite lokal + 1 modal **Parent Gate** uji coba |
| **Target Verifikasi** | APK ARM64 berjalan stabil >= 30 FPS di MuMuPlayer / Android fisik via ADB tanpa error |

---

## 9. Asumsi Terbuka untuk Gate 1

1. Konsep karakter telah berkembang ke standar V2 Indonesia-First **4 karakter anak Indonesia (`IB1`, `IB3`, `IG1` kuncir kuda, `IG3` berhijab)** dengan **Custom Character Naming** (*Daru, Danis, Kinasih, Shafia* opsional); model 3D final menunggu persetujuan akhir Phase 2 sebelum masuk Phase 3.
2. Pada Phase 3, pengalaman default **`Indonesia-First + Belajar Inggris` (`ui_locale = 'id-ID'`, mode `BILINGUAL`)** langsung diuji bersama 1 dunia `W01` dan mini-game huruf `A–E`.
