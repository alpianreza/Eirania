# EIRANIA — CHARACTER ANIMATION GUIDE (PHASE 2.4)

> **[SUPERSEDED BY V2 — ARCHIVED]:** Dokumen V1 ini disimpan sebagai arsip historis (aset visual dipindahkan ke `art-source/_archive/`). Acuan aktif terbaru: [EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md](./EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md).

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-006` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `Animator` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Master Init (Bagian 6–8, 16), [Character Bible](./EIRANIA_CHARACTER_BIBLE.md), & [Expression Guide](./EIRANIA_CHARACTER_EXPRESSION_GUIDE.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\EIRANIA_CHARACTER_ANIMATION_GUIDE.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Prinsip Gerak Anak 2–7 Tahun (OK), `CP-2` 11 State Animasi Wajib (OK), `CP-3` Unity Animator, Look-At & Colab Pipeline (OK) |
| **Validation Results** | PASS — 6.684 bytes pra-finalisasi, 62 baris, 11/11 state animasi, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Character Bible](./EIRANIA_CHARACTER_BIBLE.md) | [Turnaround](./EIRANIA_CHARACTER_TURNAROUND.md) | [Expression Guide](./EIRANIA_CHARACTER_EXPRESSION_GUIDE.md) | [Asset Spec](./EIRANIA_CHARACTER_ASSET_SPEC.md)

---

## 1. Prinsip Animasi Utama (30 FPS Baking / 60 FPS Runtime)

1. **Tactile & Toy-Like Weight:** Gerak membulat hangat seperti film animasi fitur anak — *ease-in / ease-out* jelas, *squash-and-stretch* halus (`<= 8–10%` di pendaratan lompatan agar tidak terkesan karet berlebihan).
2. **Silhouette-First Readability:** Pose tangan saat `Pointing`, `Waving`, dan `Celebrating` diposisikan sedikit ke luar siluet torso agar tetap terbaca jelas di layar ponsel kecil dari sudut kamera 3/4.
3. **Kesetaraan Mutlak:** `CHAR_MC_BOY` (`B2` / default Narelo) dan `CHAR_MC_GIRL` (`G1` / default Talina) memiliki kecepatan bergerak, ketinggian lompat, durasi reaksi, dan jangkauan interaksi **100% identik** — perbedaan hanya pada *flavor* kepribadian kecil (mis. memegang *goggles* vs mengetuk tas kompas saat *Idle* variasi).
4. **Ramah Sensorik Anak:** Nol gerak kamera bergetar (*screen shake*), nol kedipan agresif (> 3 Hz), dan transisi pose minimal `0.15–0.25 detik` (*crossfade*).

---

## 2. Daftar Lengkap 11 Animasi Wajib

Konvensi nama klip: `anim_mc_boy_<state>` dan `anim_mc_girl_<state>` (diekspor pada **30 FPS**).

| # | State Animasi | Durasi / Frame | Loop? | Deskripsi Pose Kunci & Kepribadian | Gerak Sekunder (*Secondary Motion*) | Blend In |
| :-: | :--- | :---: | :---: | :--- | :--- | :---: |
| 1 | **`Idle`** | `90f` (3,0 dtk) + variasi `120f` | Ya | Berdiri rileks, ayun berat badan ringan, napas bahu halus. Variasi: `B2` merapikan *goggles*; `G1` memantul ringan sambil mengetuk tas kompas. | Helai rambut depan / *twin puff buns* & pita kuning bergoyang halus | `0.25s` |
| 2 | **`Walking`** | `24f` (0,8 dtk) | Ya | Langkah kaki ceria selebar bahu, ayunan lengan natural (~25°), kepala tegak menghadap arah jalan. | Tali tas kompas & ujung pita ikut berayun berlawanan fase | `0.15s` |
| 3 | **`Running`** | `16f` (0,53 dtk) | Ya | Condong ke depan ~12°, lutut naik penuh energi, lengan menekuk antusias saat menuju portal mini-game. | Rambut / *twin puff buns* memantul jelas mengikuti ritme langkah | `0.12s` |
| 4 | **`Jumping`** | `30f` (Start/Air/Land) | Tidak | Antisipasi tekuk lutut (4f) -> lonjak ceria kedua lengan terangkat -> mendarat empuk dengan *squash* lembut 6%. | Pita cepol & tali kompas tertinggal lembut di puncak lonjakan (*follow-through*) | `0.10s` |
| 5 | **`Celebrating`** | `60f` (2,0 dtk) | Ya / 1x | Lompatan kecil di tempat + kedua tangan terangkat / bertepuk tangan gembira sambil tersenyum lebar (`Celebrating`). | Pita, *buns*, dan kompas memantul bersamaan konfeti lembut | `0.15s` |
| 6 | **`Thinking`** | `75f` (2,5 dtk) | Ya | Berat badan bergeser ke satu kaki, kepala miring ~10°, satu jari menyentuh dagu (`B2` sesekali menyentuh bingkai *goggles*; `G1` mengetuk pipi ringan). | Gerak kepala pelan menjaga siluet tetap tenang | `0.20s` |
| 7 | **`Pointing`** | `45f` (1,5 dtk) | Tahan/1x | Lengan mengarah terbuka penuh ke objek target dengan telapak ramah (*seluruh jari terbuka / menunjuk lembut, tidak kaku*), kepala menoleh ke target lalu ke kamera. | Tali tas bergeser tipis mengikuti rotasi bahu | `0.15s` |
| 8 | **`Waving`** | `45f` (1,5 dtk) | Ya / 1x | Tangan diangkat setinggi bahu-telinga, melambai ramah ke arah pemain dengan sudut siku membulat. | Lengan jaket/rompi & cepol berayun ringan | `0.18s` |
| 9 | **`Learning interaction`** | `36f` (1,2 dtk) | Tidak | Membungkuk ringan / menjulurkan tangan untuk mengambil, menyentuh, menyeret, atau menaruh benda 3D (huruf/buah/kristal) dengan umpan balik jelas. | Kompas pinggang/tas memantul kecil saat membungkuk | `0.12s` |
| 10 | **`Listening`** | `60f` (2,0 dtk) | Ya | Badan condong sedikit ke depan (~5°), kepala miring penuh perhatian, kedua tangan rileks di depan/samping, mengangguk kecil tiap 1,2 dtk. | Rambut/pita bergoyang sangat lembut | `0.20s` |
| 11 | **`Talking`** | `45f` (1,5 dtk, *additive*) | Ya | Gestur tangan komunikatif terbuka di dada-pinggang + anggukan kepala ringan; lapisan wajah memutar *viseme* `id-ID` atau `en-US` serempak. | Tubuh tetap seimbang agar tidak mengganggu pembacaan bibir/*subtitle* | `0.15s` |

---

## 3. Arsitektur Unity Animator & Animation Rigging

- **3 Layer Animator Controller (`AC_Eirania_MainChild`):**
  1. **Layer 0 — Base Locomotion & Action (`Override`, Weight `1.0`):** Mengelola `Idle`, `Walking`, `Running`, `Jumping`, `Celebrating`, `Learning interaction`, dan pose duduk istirahat.
  2. **Layer 1 — Upper-Body Communicative (`Override` dgn Avatar Mask lengan/kepala, Weight `0.0–1.0`):** Memungkinkan `Talking`, `Waving`, `Pointing`, `Listening`, atau `Thinking` berjalan mulus baik saat berdiri maupun berjalan pelan.
  3. **Layer 2 — Facial & Lip-Sync (`Additive/Blendshape` via C# `FacialController`):** Memisahkan kontrol ekspresi (`Neutral..Excited`) dari viseme bicara `id-ID` / `en-US` tanpa konflik *keyframe*.
- **Unity Animation Rigging (`Multi-Aim Constraint`):** Tulang kepala (`head`) dan mata diberi target *Look-At* bertenaga lembut (`weight 0.45–0.7`, batas rotasi leher maks. ±35° horizontal / ±20° vertikal) agar karakter selalu menatap objek belajar yang disentuh anak atau menatap kamera saat menyapa.

---

## 4. Pipeline AI Animation & Validasi (Google Colab Ultra)

Sesuai `COLAB_INTEGRATION_PLAN.md`, Blender tetap menjadi authoring rig & *keyframe* utama, sedangkan **Google Colab Ultra** dimanfaatkan untuk:
1. Eksperimen *pose/motion retargeting* awal sebelum dihaluskan animator manusia/skrip Blender.
2. Render otomatis video/gambar *turntable* 11 state animasi secara *headless* untuk validasi visual di desktop sebelum kompilasi APK Android di GitHub Actions.
