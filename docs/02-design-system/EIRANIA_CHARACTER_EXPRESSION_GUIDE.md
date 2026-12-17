# EIRANIA — CHARACTER EXPRESSION & BILINGUAL LIP-SYNC GUIDE

> **[SUPERSEDED BY V2 — ARCHIVED]:** Dokumen V1 ini disimpan sebagai arsip historis (aset visual dipindahkan ke `art-source/_archive/`). Acuan aktif terbaru: [EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md](./EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md).

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-005` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `Animator & Audio Engineer` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | [Character Bible](./EIRANIA_CHARACTER_BIBLE.md), [Audio & Voice Direction](../01-foundation/11_AUDIO_AND_VOICE_DIRECTION.md), & 2 lembar ekspresi terverifikasi |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\EIRANIA_CHARACTER_EXPRESSION_GUIDE.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` 7 Ekspresi Inti + 2 State Belajar (OK), `CP-2` Spesifikasi 18 Blendshapes Mobile (OK), `CP-3` Lip-Sync Bilingual `id-ID` & `en-US` (OK) |
| **Validation Results** | PASS — 7.483 bytes pra-finalisasi, 76 baris, 7/7 ekspresi & bilingual visemes, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Character Bible](./EIRANIA_CHARACTER_BIBLE.md) | [Turnaround](./EIRANIA_CHARACTER_TURNAROUND.md) | [Animation Guide](./EIRANIA_CHARACTER_ANIMATION_GUIDE.md) | [Audio & Voice](../01-foundation/11_AUDIO_AND_VOICE_DIRECTION.md)

**Referensi Visual:**
- `CHAR_MC_BOY` (`B2` / Default: Narelo): [narelo_expression_sheet.jpg](../../art-source/_archive/phase2_4_v1/narelo_b2/narelo_expression_sheet.jpg)
- `CHAR_MC_GIRL` (`G1` / Default: Talina): [talina_expression_sheet.jpg](../../art-source/_archive/phase2_4_v1/talina_g1/talina_expression_sheet.jpg)

---

## 1. Spesifikasi 7 Ekspresi Inti (+ State Belajar Anak)

Seluruh ekspresi wajah harus tetap lembut, ramah untuk usia **2–7 tahun**, terbaca jelas pada kamera 3/4 maupun jarak jauh, serta menjaga kepribadian identik baik pada mode `id-ID`, `en-US`, maupun `Bilingual`:

| Ekspresi | Alis & Mata | Mulut & Pipi | Konteks Gameplay & Belajar |
| :--- | :--- | :--- | :--- |
| **`Neutral`** | Alis rileks simetris, mata terbuka hangat dengan kedipan alami setiap 3–4,5 dtk | Senyum tertutup tipis dan tenang, pipi rileks | Pose berdiri siap (*Idle*), transisi masuk dunia, layar pemilihan profil |
| **`Happy`** | Alis sedikit terangkat ramah, mata berbinar penuh *catchlight* | Senyum terbuka lebar menampilkan gigi atas halus; pipi naik | Jawaban benar pertama, menyapa `{player_name}`, eksplorasi objek interaktif |
| **`Sad`** *(Gentle/Empatik)* | Alis bagian dalam miring lembut ke atas, mata sedikit redup namun hangat (*bukan marah/takut*) | Mulut melengkung turun tipis tanpa kerutan tajam | Anak keliru memilih jawaban — **harus segera beralih (< 1,2 dtk) ke `Curious`/`Happy` saat memberi petunjuk** |
| **`Surprised`** | Alis terangkat tinggi, mata membulat besar ceria (tanpa menampakkan sklera atas berlebihan) | Mulut membentuk huruf `"O"` membulat lucu | Kejutan ambient dunia, menemukan stiker tersembunyi, atau efek ajaib |
| **`Curious`** | Satu alis naik tipis, kepala miring ~8–12 derajat, tatapan fokus ke objek target | Mulut setengah tersenyum atau sedikit terbuka penuh minat | Mengamati objek baru, memicu rasa ingin tahu sebelum tantangan dimulai |
| **`Thinking`** | Alis sedikit mengernyit lembut, mata melirik ke atas kanan/kiri; boleh disertai tangan menyentuh dagu | Bibir mengerucut tipis atau garis datar lembut | Menunggu anak memilih saat *Hint Level 1*, teka-teki *Puzzle Mountain* |
| **`Excited`** | Mata terbuka cerah berbinar, alis tinggi antusias | Mulut tertawa terbuka lebar penuh semangat | Sebelum memulai mini-game, membuka dunia baru, atau misi selesai |
| **`Celebrating`** *(Turunan)* | Mata melengkung bulan sabit bahagia (*happy eye arcs*) | Tawa gembira lebar + pipi merona cerah | Merayakan ketuntasan aktivitas & pembukaan koleksi baru |
| **`Listening`** *(Turunan)* | Mata fokus hangat ke arah anak/ikon suara, kedipan tenang, kepala miring ringan ~5° | Senyum lembut tenang | Saat instruksi narator sedang diputar atau menunggu anak mendengar ulang audio |

---

## 2. Daftar Blendshape / Shape-Key Ringan (Target Mobile <= 18 Keys)

Demi performa optimal pada GPU mobile Android (Unity *SkinnedMeshRenderer*):

| Kelompok | Nama Blendshape (Konvensi Unity) | Fungsi Utama |
| :--- | :--- | :--- |
| **Mata & Kelopak (4)** | `bs_eye_blink_L`, `bs_eye_blink_R`, `bs_eye_happy_arc`, `bs_eye_wide` | Kedipan asimetris/simetris, mata tertawa melengkung, kaget |
| **Alis (3)** | `bs_brow_inner_up`, `bs_brow_outer_up`, `bs_brow_sad_tilt` | Ekspresi `Curious`, `Thinking`, `Surprised`, & `Gentle Sad` |
| **Pipi & Emosi (2)** | `bs_cheek_raise`, `bs_smile_corner` | Mengangkat pipi lembut saat tersenyum dan berbicara ramah |
| **Mulut & Viseme Bilingual (9)** | `vis_sil` (netral), `vis_AA` (`a`), `vis_EE` (`i/e`), `vis_OO` (`u/o`), `vis_MBP` (`m/b/p`), `vis_FV` (`f/v`), `vis_LTH` (`l/th`), `vis_CH` (`c/j/sy/ch`), `vis_WQ` (`w/r/q`) | Mencakup seluruh fonem utama Bahasa Indonesia & American English secara ringan |

*(Total = **18 blendshapes**; cukup ringan untuk dijalankan serentak pada 60 FPS di ponsel RAM 4 GB.)*

---

## 3. Panduan Lip-Sync Bilingual (`id-ID` vs `en-US`)

Karakter utama berbicara dalam dua bahasa menggunakan **2 suara penutur asli terpisah** (*never 1 voice for both languages*), sehingga *lip-sync* harus menyesuaikan perbedaan fonetik kedua bahasa tanpa mengubah kepribadian karakter:

| Kelas Fonem / Bunyi | Contoh Bahasa Indonesia (`id-ID`) | Contoh American English (`en-US`) | Viseme Utama & Timing |
| :--- | :--- | :--- | :--- |
| **Vokal Terbuka Penuh** | `/a/` (*Apel, Bola, Mata*) | `/ɑː/, /æ/` (*Apple, Cat, Star*) | `vis_AA` (rahang turun 65–80% agar huruf/bunyi terbaca jelas balita) |
| **Vokal Depan & Senyum** | `/i/, /e/, /ɛ/` (*Ibu, Ember, Bebek*) | `/iː/, /ɪ/, /ɛ/` (*See, Big, Egg*) | `vis_EE` (sudut bibir tertarik lebar 50–70%) |
| **Vokal Bulat** | `/u/, /o/` (*Buku, Bola, Burung*) | `/uː/, /oʊ/` (*Blue, Go, Boat*) | `vis_OO` (bibir membulat maju; *en-US* `/oʊ/` bertransisi ke `vis_WQ`) |
| **Bilabial Tertutup** | `/m/, /b/, /p/` (*Merah, Bola, Pintu*) | `/m/, /b/, /p/` (*Map, Ball, Play*) | `vis_MBP` (bibir menutup rapat min. **2 frame** di 30 FPS agar terbaca alami) |
| **Labiodental & Dental** | `/f/, /v/` (*Foto*, jarang di kata dasar) | `/f/, /v/, /θ/, /ð/` (*Five, Very, The, Think*) | `vis_FV` & `vis_LTH` (sentuhan bibir bawah/ujung lidah halus untuk `en-US`) |
| **Palatal & Desis** | `/tʃ/ (c), /dʒ/ (j), /ɲ/ (ny), /ŋ/ (ng)` | `/tʃ/ (ch), /ʃ/ (sh), /s/, /z/` | `vis_CH` (untuk `c/ch/sh/j`) & `vis_EE` ringan (untuk `s/z/ng`) |
| **Aproksiman Bulat** | `/w/` (*Warna, Awan*) | `/w/, /ɹ/` (*Water, Red, Run*) | `vis_WQ` (bibir membulat kecil; `r` English lebih bulat daripada `r` getar Indonesia) |

---

## 4. Pipeline Audio, Subtitle & `{player_name}` Offline

1. **Data Viseme Pra-Komputasi (Offline):** Saat tahap produksi audio (`FFmpeg` + skrip Python di Colab/lokal), setiap klip `.mp3`/`.ogg` menghasilkan file pendamping ringan `.viseme.json` (*timestamps* viseme 15–20 Hz) atau dievaluasi melalui *amplitude envelope* di Unity — nol panggilan jaringan saat anak bermain.
2. **Aturan Teks & Suara Nama Kustom:** Jika teks/subtitle di layar menampilkan nama pilihan orang tua/anak (mis. *"Ayo, {player_name}!"*), klip audio `Talking` memutar sapaan universal yang telah direkam (*"Ayo, sahabat!"* / *"Let's go, friend!"*), sementara subtitle tetap menampilkan nama kustom anak.
3. **Konsistensi Kepribadian Lintas Bahasa:** Pergantian bahasa `id-ID` <-> `en-US` tidak pernah mengubah ekspresi dasar, kecepatan kedip, maupun keceriaan `CHAR_MC_BOY` dan `CHAR_MC_GIRL`.
