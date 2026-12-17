# EIRANIA — `SUP_W01` SUPPORTING CHARACTER CONCEPT COMPARISON
## 3 Kandidat Orisinal Pendamping `W01_LETTER_FOREST` (Belum Dikunci)

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-SUP01` |
| **Status** | `ARCHIVED DECISION — OPTION A SELECTED FOR CONCEPT DEV (D4)` |
| **Assigned Agent** | Character Designer + Art Director + Learning Designer |
| **Tanggal** | 2026-12-17 |
| **Input** | Keputusan `D4: D`, [ENVIRONMENT_BIBLE.md](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/ENVIRONMENT_BIBLE.md), [PHASE_3_M3_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_3_M3_EXECUTION_PLAN.md) |
| **Output** | 3 lembar konsep `art-source/supporting/sup_w01/sup_w01_{a_owlet,b_firefly,c_squirrel}.jpg`, papan perbandingan `sup_w01_3concepts_comparison.jpg`, & dokumen ini |
| **Logs** | Dihasilkan via `image-generator` (*lineless 3D matte-satin PBR*) & diverifikasi visual via `read_file` |
| **Checkpoints** | CP-1 3 lembar konsep orisinal lulus QC visual (0 teks, 0 outline 2D); CP-2 Papan perbandingan siap; CP-3 Menunggu pilihan user |
| **Validation Results** | `PASS` (3/3 visual bersih; **belum ada desain final, belum ada nama final, 0 model 3D final**) |

---

## 1. Peran & Aturan `SUP_W01`
- `SUP_W01` adalah **karakter pendukung non-manusia orisinal** (bukan pengganti 4 karakter utama anak Indonesia `IB1`, `IB3`, `IG1`, `IG3`).
- Tinggi **`0.45 – 0.55 m`** (setengah tinggi anak `1.00 m`) agar tidak mendominasi layar.
- Nama lama V1 (*Kiko, Bubu, Lala, Momo*) **dilarang** digunakan. Riset nama orisinal & cek kemiripan dilakukan **setelah** Anda memilih 1 konsep visual.

---

## 2. Preview Visual (Klik untuk Membuka)
- **Papan Perbandingan Side-by-Side (3 Kandidat + Palet + Skala):** [sup_w01_3concepts_comparison.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_3concepts_comparison.jpg)
- **Uji Siluet Solid & Skala (`#1F2D4D` + badge `56 px` vs Acuan `1.00 m`):** [sup_w01_silhouettes.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_silhouettes.jpg)
- **Opsi A — Anak Burung Hantu Kayu-Lentera:** [sup_w01_a_owlet.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_a_owlet.jpg)
- **Opsi B — Kunang-Kunang Bersayap Daun:** [sup_w01_b_firefly.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_b_firefly.jpg)
- **Opsi C — Tupai Penjaga Daun Huruf:** [sup_w01_c_squirrel.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/sup_w01_c_squirrel.jpg)

---

## 3. Matriks Perbandingan Desain & Kecocokan `W01_LETTER_FOREST`

| Kriteria | Opsi A: Anak Burung Hantu Kayu-Lentera | Opsi B: Kunang-Kunang Bersayap Daun | Opsi C: Tupai Penjaga Daun Huruf |
|---|---|---|---|
| **Tinggi / Skala** | `~0.50 m` (bertengger / berjalan) | `~0.45 m` (melayang tenang) | `~0.52 m` (berdiri / melompat) |
| **Siluet & Readability (`48–128 px`)** | **Sangat kuat** — bundar khas burung hantu + topi daun bertangkai + jumbai telinga lembut | **Kuat** — sayap daun melebar + 2 antena pendek + ekor lentera bundar | **Sangat kuat** — ekor melengkung besar membedakan instan dari siluet anak |
| **Palet Warna Utama** | `#D9B382`, `#8D5B4C`, `#68B684`, `#FFB703` | `#FFB703`, `#FFE08A`, `#68B684`, `#D9B382` | `#C68642`, `#D9B382`, `#68B684`, `#FFB703` |
| **Kontras thd Rumput `#68B684`** | **Tinggi** (cokelat kayu hangat + hati lentera kuning) | **Sangat tinggi** (kuning madu cerah, namun sayap hijau menyatu tipis di jauh) | **Tinggi** (karamel hangat + perut krem) |
| **Karakteristik & Emosi** | Bijak namun ceria, menenangkan, seperti pemandu dongeng | Magis, lembut, fokus membimbing pandangan mata anak | Lincah, antusias, seperti sahabat bermain yang suka mengumpulkan huruf |
| **Peran Gameplay & Hint** | Dada lentera menyala lembut saat membacakan bunyi huruf; sayap menunjuk kartu | Melayang langsung ke atas kartu target pada **Hint Level 1–2** tanpa perlu *pathfinding* lantai | Melompat di tunggul kayu & mengeluarkan gulungan daun saat membuka koleksi `A–E` |
| **Kecocokan Tema `W01`** | **Sangat tinggi** — selaras langsung dengan motif *Lentera Fonik* & *Pohon Akar Huruf* | **Tinggi** — selaras dengan ambient kunang-kunang & daun hutan | **Tinggi** — selaras dengan tunggul kayu & koleksi daun huruf |
| **Kompleksitas 3D & Rig (Android)** | **Ringkas (`~2.400 tris`, `14` bone)** — bentuk bundar mulus, nol risiko clipping | **Paling ringkas (`~2.000 tris`, `16` bone)** — sayap mudah dianimasikan, nol kontak kaki-tanah | **Sedang (`~3.100 tris`, `18` bone)** — ekor melengkung & tali tas butuh weight paint rapi |
| **Potensi Animasi (`Idle/Hint/Celebrate`)** | Kedip mata besar, kepak sayap menunjuk, *head-tilt* penasaran, pulsasi lentera dada | *Hover* lembut berpola angka-8, kibas sayap daun, jejak kilau menuju kartu target | Lompat kecil (*squash-stretch*), ekor mengembang saat *Celebrate*, buka gulungan daun |
| **Kesesuaian Usia 2–7 Tahun** | **Sangat aman (2–7 thn)** — mata ramah & siluet bundar menenangkan balita 2–3 thn | **Aman (2–7 thn)** — cahaya hangat menarik fokus tanpa stimulus menyilaukan | **Aman (3–7 thn optimal)** — energi tinggi cocok untuk anak lebih aktif |

---

## 4. Rekomendasi Art Director (Non-Final)
- **Rekomendasi Utama: Opsi A (Anak Burung Hantu Kayu-Lentera)** — siluet paling ikonik untuk tema literasi/lentera `W01`, kontras terbaik terhadap rumput sage `#68B684`, paling hangat/menenangkan untuk anak usia 2–7 tahun, dan paling ringkas untuk Android.
- **Alternatif Kuat: Opsi B (Kunang-Kunang)** jika Anda memprioritaskan animasi *hint* melayang langsung menuju kartu huruf tanpa sistem jalan di lantai.

*Belum ada keputusan final. Silakan pilih **A**, **B**, **C**, atau sebutkan revisi sebelum riset nama & modeling Track B.*
