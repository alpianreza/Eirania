# EIRANIA — PHASE 3 MAGICAL TREE ASSET QA REPORT (v3)
## `PROP_W01_MAGICAL_TREE_TEST` — Variasi Tajuk, Atlas AO `512x512`, `<= 2` Material, & `LOD0–LOD2`

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-MCP-DOC03` |
| **Status** | `DONE — VERIFIED v3 (UNCOMMITTED EXPERIMENT)` |
| **Assigned Agent** | 3D Artist + Art Director + QA Engineer + Unity Developer |
| **Tanggal** | 2026-12-17 |
| **Input** | [ENVIRONMENT_BIBLE.md](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/ENVIRONMENT_BIBLE.md), [build_magical_tree_mcp.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/build_magical_tree_mcp.py), [build_magical_tree_bpy.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/build_magical_tree_bpy.py) |
| **Output** | [PROP_W01_MAGICAL_TREE_TEST.blend](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_test/PROP_W01_MAGICAL_TREE_TEST.blend), [PROP_W01_MAGICAL_TREE_TEST.fbx](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Art/Environments/W01_Test/PROP_W01_MAGICAL_TREE_TEST.fbx), `T_PROP_W01_Tree_{Albedo,AO}.png`, `M_W01_Tree_{Atlas,Glow}.mat`, 6 preview visual |
| **Logs** | `mcp_v3_bench.json`, `bpy_v3_bench.json`, `unity_v3_preview.log`, `editmode_v3.xml` (`12/12`), `playmode_v3.xml` (`8/8`) |
| **Checkpoints** | CP-1 v2 baseline (`3` mat, tanpa LOD); CP-2 v3 variasi tajuk + 16 tuft/lumut + bake atlas AO `512x512` (`2` mat) + `LOD0/1/2`; CP-3 Unity URP penuh warna + `LODGroup(3)`; CP-4 Benchmark v3 vs `bpy` |
| **Validation Results** | **`PASS` (`15/15` langkah teknis, termasuk preview Unity 6.3 URP penuh warna!)** |

---

## 1. Perbandingan v2 vs v3

| Parameter | Target | v2 (Sebelumnya) | v3 (Saat Ini) | Status |
|---|---:|---:|---|:---:|
| **LOD0 Triangles** | `<= 4.000` | `3.664` | **`3.640`** *(Unity: `3.640`)* | `PASS` |
| **LOD1 Triangles** | `~50% LOD0` | *(belum ada)* | **`1.820`** *(50%, Unity: `1.820`)* | `PASS` |
| **LOD2 Triangles** | `~25% LOD0` | *(belum ada)* | **`910`** *(25%, Unity: `910`)* | `PASS` |
| **Unity `LODGroup`** | Otomatis `3` level | Tidak ada | **`True (3)`** | `PASS` |
| **Jumlah Material** | **`<= 2`** | `3` (warna datar) | **`2`** (`M_W01_Tree_Atlas` + `M_W01_Tree_Glow`) | `PASS` |
| **Tekstur & AO** | Ringan (`<= 512`) | Tidak ada | **`T_PROP_W01_Tree_Albedo.png`** (`512x512`, `376 KB`) + **`T_PROP_W01_Tree_AO.png`** (`512x512`, `167 KB`) | `PASS` |
| **Variasi Tajuk & Detail** | Kaya, bulat, ramah anak | `10` puff polos | **`12` puff asimetris** + **`12` klaster kuncup daun bulat** + **`4` bantalan lumut akar** + **fluting kulit kayu** | `PASS` |
| **Gradasi & AO** | Tidak datar | Warna datar tunggal | Gradasi puncak `#B5E68B` -> sage `#5DAF7C` -> bayangan `#357D60` + variasi tint per-puff + AO *forest-teal* `#2B5F4C` + *warm bounce* lentera `#FFD166` + serat kayu `#4F3026..#B57E67` | `PASS` |
| **Tinggi & Pivot** | `3,20–4,80 m`, `Y=0` | `3,750 m`, `Y=0,000` | **`3,750 m`**, pivot `(0,011, 0,000, -0,020)` | `PASS` |
| **Topology (`measure check`)** | `0 error, 0 warning` | `0 err, 0 warn` | **Semua 3 LOD `watertight`, `0 err, 0 warn` (`0 n-gon`)** | `PASS` |
| **Preview Visual Unity URP** | Penuh warna, akurat | `PARTIAL` (bug GT 610 CBuffer) | **`PASS` — hijau/cokelat/AO/kuning emas penuh warna!** | `PASS` |

---

## 2. Verifikasi Unity `6000.3.30f1` (URP Mobile) & Regresi
- **`SetupMagicalTreeMaterials()`** otomatis mengimpor `T_PROP_W01_Tree_Albedo.png` (`sRGB`, max `512`) dan `T_PROP_W01_Tree_AO.png` (`Non-Color`, max `512`), membuat `M_W01_Tree_Atlas.mat` (`URP/Lit`, `_BaseColor=white`, `_BaseMap=Albedo`, `_OcclusionMap=AO`, `_OcclusionStrength=0.30`, `_Smoothness=0.28`) dan `M_W01_Tree_Glow.mat` (`URP/Lit`, `_BaseColor=#FFB703`, `_EMISSION` `1.8x`), serta me-*remap* FBX external objects.
- **Resolusi `MT-05` (GT 610):** Dengan merampingkan pohon menjadi **1 material `URP/Lit` bertekstur** (`M_W01_Tree_Atlas`) + 1 material emisif (`M_W01_Tree_Glow`) dan lantai preview `URP/Unlit`, bug *constant-buffer* driver lama `NVIDIA GeForce GT 610` (`388.13`) **tidak lagi terjadi** pada preview prop ini! *(Catatan jujur: pada scene M5 dengan banyak prop `URP/Lit` berbeda tanpa atlas tunggal, verifikasi tetap wajib di perangkat Android / GPU modern.)*
- **Log Validasi:**
  - `[EIRANIA-M3-PROP] PASS path=.../PROP_W01_MAGICAL_TREE_TEST.fbx lod0=3640 lod1=1820 lod2=910 lodGroup=True(3) mats=2 height=3,750m pivot=(0,011,0,000,-0,020) animType=None readable=False warnings=none`
  - **Unity EditMode:** **`12/12 PASS`** (`0,492 s`, `0 error CS`, `0 warning CS`).
  - **Unity PlayMode:** **`8/8 PASS`** (`12,885 s`, `0 error CS`, `0 warning CS`).
- **Catatan `verify_reimport` Blender (`-12` tri):** Re-import scratch Blender membaca `3.640 / 1.816 / 902` (`6.358` vs `6.370`, selisih `0,19%` khusus micro-face hasil `DECIMATE` pada `LOD1`/`LOD2`). **Unity 6.3 sendiri mengimpor tepat `3.640 / 1.820 / 910` (`0` segitiga hilang).**

---

## 3. Benchmark v3: Rust Blender MCP `v0.5.7` vs Pure Python `bpy`
Pengujian *apples-to-apples* (`LOD0=3.640, LOD1=1.820, LOD2=910, mats=2` **identik**) pada `i7-3770`, Windows 11, Blender `4.5.10 LTS`:

| Tahap / Skenario | Rust Blender MCP `v0.5.7` (`guarded`) | Pure Python `bpy` (`--background`) | Rasio & Catatan Jujur |
|---|---:|---:|---|
| **Warm Build `LOD0`** | **`368,60 ms`** | `688,79 ms` | MCP **1,87x lebih cepat** |
| **Bake `512x512` (Albedo + AO) + Collapse 2 Mat** | **`4.371,75 ms`** *(alb `1.789,8`, ao `2.385,6`, col `74,6`)* | `11.466,04 ms` | MCP **2,62x lebih cepat** *(catatan: file PNG MCP lebih besar `376 KB` vs `155 KB` karena tingkat kompresi PNG/preset Cycles default berbeda)* |
| **Generasi `LOD1` & `LOD2`** | `92,26 ms` | **`48,34 ms`** | `bpy` **1,91x lebih cepat** *(operasi kecil in-process tanpa IPC)* |
| **Save `.blend` + Export `.fbx`** | `805,99 ms` *(12,39 + 793,60 **termasuk `verify_reimport`**; `+ GLB` = `1.343,90`)* | **`651,42 ms`** *(tanpa `verify_reimport`)* | `bpy` 1,24x lebih cepat karena tanpa re-import scratch |
| **Cold Single-Shot** *(start + build + bake + LOD + save + fbx)* | **`~6.373 ms`** *(33,2 + 701,3 + 368,6 + 4.371,8 + 92,3 + 806,0)* | `13.835,78 ms` *(rata-rata 2 run: `13.858,6` & `13.813,0`)* | MCP **2,17x lebih cepat** |
| **10x Query `bounds` Iteratif** | **`10,88 ms`** *(`1,09 ms/call`)* | `7.907,29 ms` *(`790,73 ms/call`)* | MCP **727x lebih cepat** (**11,1x** incl. 1x launch `701,3 ms`) |
| **10x Query In-Process** | `10,88 ms` | **`0,0924 ms`** | `bpy` in-process 118x lebih cepat |
| **Ukuran `.fbx` / `.blend` (compressed, packed)** | `237.596 B` / `800.457 B` | `194.396 B` / `461.779 B` | Selisih ukuran `.blend` berasal dari ukuran PNG packed (`376+167 KB` vs `155+89 KB`) |

---

## 4. Preview Visual & Penilaian Kualitas Jujur
- **Artifact Lengkap:** [m3_magical_tree_v3_preview.md](file:///C:/Users/REZA/.gemini/antigravity/brain/85170fb4-a583-4402-8aba-0f2bd7cb4721/m3_magical_tree_v3_preview.md)
- **File Gambar:** [prop_w01_tree_hero.png](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_test/prop_w01_tree_hero.png), [prop_w01_tree_unity_preview.png](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_test/prop_w01_tree_unity_preview.png), [prop_w01_tree_8angles.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_test/prop_w01_tree_8angles.jpg), [prop_w01_tree_lods_board.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_test/prop_w01_tree_lods_board.jpg), [prop_w01_tree_wireframe.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_test/prop_w01_tree_wireframe.jpg), [prop_w01_tree_face_orientation.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/environments/w01_test/prop_w01_tree_face_orientation.jpg).
- **Penilaian Jujur v3:** Lompatan visual sangat signifikan dibanding v2 (gradasi, AO, lumut akar, *lantern bounce*, `<= 2` material, `LOD0–LOD2`, & render Unity URP penuh warna). Status naik menjadi ***experimental vertical-slice ready prop*** (siap ditempatkan di greybox-plus `W01_LETTER_FOREST`), namun **masih eksperimental** sebelum M4 final art karena:
  1. Beberapa kuncup daun `Leaf_*` (`ico_sphere sub=1`, mis. `Leaf_07` di depan-tengah) tampak sedikit berfaset pentagon pada jarak sangat dekat.
  2. Cakupan UV `36,176%` (`314` island dari `smart_project`) masih bisa dioptimalkan di atas `65%` via UV manual/seam di M4 untuk kepadatan texel lebih tinggi.
  3. Dipercepat bake MCP menghasilkan PNG `376 KB` yang bisa dikompres ulang via ASTC 6x6 di Unity Android build settings (M5).
