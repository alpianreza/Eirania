# EIRANIA — `SUP_W01_A` 3D PRODUCTION REPORT
## Burung Hantu Kayu-Lentera — Pendamping `W01_LETTER_FOREST` (Phase 3 / M3)

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-SUP01A-PROD` |
| **Status** | `APPROVED — INTEGRATED TO PRODUCTION (M4 POLISH SCHEDULED)` |
| **Assigned Agent** | AGY Director + Art Director + 3D Asset Designer + Blender Artist + Animator + Unity Integration + Asset QA |
| **Tanggal** | 2026-12-17 |
| **Input** | Persetujuan user atas konsep visual v1 [SUP_W01_A_OWLET_CONCEPT_PACKAGE.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/SUP_W01_A_OWLET_CONCEPT_PACKAGE.md), turnaround & expression sheet v1, Rust Blender MCP `v0.5.7` (`guarded`), Blender `4.5.10 LTS`, Unity `6000.3.30f1` LTS |
| **Output** | [SUP_W01_A.blend](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/SUP_W01_A.blend), [SK_SUP_W01_A.fbx](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Art/Supporting/SUP_W01_A/SK_SUP_W01_A.fbx), `9` klip `ANIM_SUP_W01_A_*.fbx`, `3` tekstur baked PNG, `2` material URP Mobile, [AC_SUP_W01_A.controller](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Art/Supporting/SUP_W01_A/AC_SUP_W01_A.controller), [PF_SUP_W01_A.prefab](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Art/Supporting/SUP_W01_A/PF_SUP_W01_A.prefab), [sup_w01_a_contract.json](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Resources/Contracts/sup_w01_a_contract.json), [CompanionAvatarDriver.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/App/CompanionAvatarDriver.cs), [EiraniaSupW01APlayModeTests.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Tests/PlayMode/EiraniaSupW01APlayModeTests.cs), `8` render preview final, & laporan ini |
| **Logs** | Build MCP v5 (`73` ops, `2` atomic batch, `35.833,73 ms`), verifikasi fallback `bpy` (`11,99 s`, tekstur PNG byte-for-byte identik), Unity DX11 preview (`PASS`, `202.482 B`), EditMode (`13/13 PASS`, `0,490 s`), PlayMode (`9/9 PASS`, `12,672 s`) |
| **Checkpoints** | CP-1 Riset nama bilingual (`Lenteru`); CP-2 Model 3D + UV + bake + 14 bone + 9 blendshape + 3 LOD; CP-3 9 klip animasi 30 fps; CP-4 Perbaikan clipping kelopak (`nv=4`, `LidUV`, AO pop-out) & visibilitas LOD1/2; CP-5 Integrasi Unity prefab/controller/driver + `sharedMesh.bounds`; CP-6 Verifikasi UTF & fallback `bpy` |
| **Validation Results** | Blender `measure check`: `PASS` (`0` error, `0` warning di 3 LOD); Unity `ValidateSupportingCharacterAsset`: `PASS` (`warnings=none`); EditMode: `PASS` (`13/13`); PlayMode: `PASS` (`9/9`); `bpy` fallback: `PASS` (identik); Validator repo M2/M3/repo: `PASS`; `IB1..IG3`: `HOLD` (`0` model 3D); Git: `NO COMMIT/PUSH` |

---

## 1. Ringkasan Eksekutif & Board Preview Visual

Aset 3D final untuk karakter pendamping **`SUP_W01_A`** (*Burung Hantu Kayu-Lentera*, `W01_LETTER_FOREST`) telah selesai diproduksi end-to-end dan terintegrasi langsung ke proyek Unity 6.3 EIRANIA menggunakan jalur utama **Rust Blender MCP `v0.5.7` (`guarded`)** serta fallback headless **Python `bpy`**.

- **Board Preview Interaktif (Carousel):** [m3_sup_w01_a_final_3d_preview.md](file:///C:/Users/REZA/.gemini/antigravity/brain/85170fb4-a583-4402-8aba-0f2bd7cb4721/m3_sup_w01_a_final_3d_preview.md)
- **Hero Render (Blender Cycles, `640x640`):** [sup_w01_a_3d_hero.png](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/renders_3d/sup_w01_a_3d_hero.png)
- **Unity 6.3 URP DX11 Preview (`640x640`, GT 610):** [sup_w01_a_unity_preview.png](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/renders_3d/sup_w01_a_unity_preview.png)
- **Turnaround 4 Sudut:** [sup_w01_a_3d_turnaround.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/renders_3d/sup_w01_a_3d_turnaround.jpg)
- **Expression Sheet (6 State):** [sup_w01_a_3d_expressions_board.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/renders_3d/sup_w01_a_3d_expressions_board.jpg)
- **Animation Key-Pose Board (9 Klip):** [sup_w01_a_3d_animations_board.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/renders_3d/sup_w01_a_3d_animations_board.jpg)
- **LOD0 / LOD1 / LOD2 Board:** [sup_w01_a_3d_lods_board.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/renders_3d/sup_w01_a_3d_lods_board.jpg)
- **Wireframe & Face Orientation:** [sup_w01_a_3d_wireframe.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/renders_3d/sup_w01_a_3d_wireframe.jpg) | [sup_w01_a_3d_face_orientation.jpg](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/renders_3d/sup_w01_a_3d_face_orientation.jpg)

---

## 2. Riset Nama Orisinal Bilingual (`id-ID` + `en-US`)

**Aturan Wajib:** ID internal tetap **`SUP_W01_A`** dan tidak pernah berubah oleh nama tampilan. Nama kerja **`Lenteru`** telah **DISETUJUI** oleh user pada 2026-12-17 (cek merek formal DJKI/WIPO tetap dilakukan sebelum rilis komersial). Nama kandidat V1 yang dilarang (*Kiko, Bubu, Lala, Momo*) tidak digunakan.

### 2.1 Peringkat Kandidat Teratas

| Peringkat | Nama | Pelafalan (`id-ID` / `en-US`) | Akar Kata & Makna | Hasil Pencarian Web (Google, App/Game/Animasi) | Risiko Awal |
|---|---|---|---|---|---|
| **#1 (Rekomendasi)** | **`Lenteru`** | `len-TE-ru` / `len-TEH-roo` (3 suku kata) | Indonesia *lentera* + akhiran lembut suara burung hantu *-u* | **0** temuan aplikasi, game, kartun, merek, atau token kripto (Google hanya menyarankan *"Did you mean Lentera?"*) | **Rendah** *(perlu cek formal DJKI/WIPO)* |
| **#2** | `Pendaru` | `pen-DA-ru` / `pen-DAH-roo` | KBBI *pendar* (cahaya lembut) + *-u* | 0 aplikasi/game/merek; sedikit mirip fonetik dengan saran MC *Daru* & typo *ceiling pendant* | Rendah–Sedang |
| **#3** | `Linaru` | `li-NA-ru` / `lee-NAH-roo` | Neologisme ritmis (ringan untuk usia 2–7) | Hanya username MMO tersebar; tidak ada aplikasi/game/merek resmi; keterkaitan tema lentera lebih lemah | Rendah |
| **#4** | `Pelino` | `pe-LI-no` / `peh-LEE-noh` | *pelita* + *-no* | Konflik nama dengan merek permen Italia *Confetti Mario Pelino* (Kelas 30, tidak terkait game) | Sedang |

### 2.2 Kandidat yang Dieliminasi (dengan Bukti Pencarian)

| Kandidat | Alasan Eliminasi / Temuan Konflik |
|---|---|
| `Lumi` | Dipakai langsung oleh aplikasi anak burung hantu *Lumi Kids* |
| `Talu` | Dipakai oleh *TaLu Kids*, *TALU Town*, dan *Talu Math* |
| `Ulu` | Karakter burung hantu *Ulu* di animasi *Pico & Gusi* |
| `Celu` | Bahasa gaul Spanyol untuk ponsel (*celular*) |
| `Koyu` | Game burung *Kooyu* + arti kata Turki *"gelap"* |
| `Pinaru` | Lokasi wisata *Pinaru Park* (Subang) |
| `Suluna` | Token Solana & merek *Soluna* |
| `Pelaro` | Layanan hosting & merek sepeda |
| `Kubin` | Terlalu mirip puzzle *Kubik* / *Kubi* |
| `Binaru` | Terlalu mirip puzzle *Binairo* |
| `Oruka` | Game horor *O.R.U.K.A.* & perusahaan bioteknologi |
| `Kayru` | Mirip *Kiaru Games* & merek *Kayu Junior* |
| `Damaru` | Nama gendang sakral Hindu/Buddha & beberapa aplikasi |
| `Tebru`, `Nuvru`, `Peluki` | Situs e-commerce (*Tebru*), web studio (*Nuvru*), rilis Apple Music / typo *pelukis* (*Peluki*) |

> **Disclaimer HKI:** Hasil pencarian web terbuka **bukan** bukti resmi bebas merek dagang. Sebelum peluncuran komersial, **`Lenteru`** wajib melalui pencarian fonetik dan ejaan resmi pada **PDKI DJKI Indonesia** dan **WIPO Global Brand Database** (Kelas 9: perangkat lunak/game, Kelas 41: edukasi/hiburan).

---

## 3. Spesifikasi Model 3D, LOD, UV, & Material (URP Mobile)

Dibangun dengan [build_sup_w01_a_mcp.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/build_sup_w01_a_mcp.py) (v5) melalui `rust-blender-mcp v0.5.7` (`guarded`) pada Blender `4.5.10 LTS`.

### 3.1 Metrik Geometri & LOD (Blender vs Unity 6.3)

| Level | Verts (Blender) | Faces | Tris (Blender) | Tris (Unity 6.3) | Selisih | `measure check` (Profile Game) |
|---|---:|---:|---:|---:|---:|---|
| **`SK_SUP_W01_A_LOD0`** | `1.264` | `1.390` | **`2.344`** (`<= 2.400`) | **`2.344`** | `0` | `0 error(s), 0 warning(s)` *(info: 88 boundary edges dari 4 sheet kelopak mata terbuka)* |
| **`SK_SUP_W01_A_LOD1`** | `658` | `863` | **`1.172`** (`50%`) | **`1.172`** | `0` | `0 error(s), 0 warning(s)` *(info: 48 boundary edges)* |
| **`SK_SUP_W01_A_LOD2`** | `357` | `504` | **`586`** (`25%`) | **`586`** | `0` | `0 error(s), 0 warning(s)` *(info: 32 boundary edges)* |

- **Rincian Tris `LOD0` (`2.344`):** `Part_Body` (`660`), `Part_Eye_L/R` (`168 x 2`), `Part_LeafCap` (`144`), `Part_HeartLantern` (`144`), `Part_Foot_L/R` (`128 x 2`), `Part_Tail` (`108`), `Part_Wing_L/R` (`100 x 2`), `Part_Ear_L/R` (`64 x 2`), `Part_LidUp_L/R` & `Part_LidLo_L/R` (`56 x 4`), `Part_BeakUp/Lo` (`48 x 2`), `Part_Twig` (`48`).
- **Dimensi & Pivot:** Tinggi eksak **`0,500 m`**, bounds `(-0,184, -0,159, 0,000)` s.d. `(0,184, 0,180, 0,500)` (`0,368 x 0,338 x 0,500 m`), pivot kaki di **`Y = 0,000 m`** (terverifikasi identik di Blender & Unity).
- **UV Map (`LOD0`):** `1` layer `UVMap`, `129` island, coverage **`50,133%`**, rasio texel `1,06 m/UV unit` (`min 0,997`, `max 1,518`). `uv audit` mencatat `56 mirrored UV faces` akibat pembalikan normal keluar pada sheet kelopak mata setelah `smart_project` (aman karena tidak memakai normal map dan dibake langsung dari `BakeMeta`).
- **Face Orientation:** 100% biru (normal menghadap keluar) di seluruh sudut tampak (`Front`, `Back`, `Iso`, `Bottom`).

### 3.2 Material & Tekstur URP Mobile

| Material | Shader Unity | Slot | Tekstur Baked | Ukuran | Format / Target Android |
|---|---|---|---|---:|---|
| **`M_SUP_W01_A_Body`** | `Universal Render Pipeline/Lit` | 0 | `T_SUP_W01_A_Albedo.png` (`512x512`, sRGB) + `T_SUP_W01_A_AO.png` (`512x512`, Non-Color) | `337.834 B` + `184.324 B` | `ASTC_6x6`, max `512` (via `EiraniaModelImportPostprocessor`) |
| **`M_SUP_W01_A_Lantern`** | `Universal Render Pipeline/Lit` (Emissive) | 1 | `T_SUP_W01_A_Lantern.png` (`256x256`, sRGB) | `108.815 B` | `ASTC_6x6`, intensitas emisi dipulse via `MaterialPropertyBlock` (tanpa instansiasi material runtime) |

- **Master File & Export:** [SUP_W01_A.blend](file:///c:/Users/REZA/Documents/Eirania/art-source/supporting/sup_w01/SUP_W01_A.blend) (`869.443 B`, compressed, `3` tekstur packed) dan [SK_SUP_W01_A.fbx](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Art/Supporting/SUP_W01_A/SK_SUP_W01_A.fbx) (`232.812 B`, `LODGroup` 3 tingkat otomatis di Unity, `Read/Write = OFF`, `Generic` rig, `Standard` max 4 bone weight).

---

## 4. Rig 14 Bone, 9 BlendShapes, & 9 Animasi (30 fps)

### 4.1 Hierarki 14 Deform Bone
`Root` -> `Pelvis` -> `Spine` -> `Chest` -> `Neck` -> `Head` -> (`Ear_L`, `Ear_R`, `Leaf_Stem`), ditambah `Wing_L`, `Wing_R` (dari `Chest`), `Tail`, `Foot_L`, `Foot_R` (dari `Pelvis`). Maksimal `4` skin weight/vertex ternormalisasi.

### 4.2 9 BlendShapes (`LOD0`)
- **Ekspresi (6):** `BS_Blink_L`, `BS_Blink_R`, `BS_Smile`, `BS_Surprised`, `BS_Sad`, `BS_Happy_Squint`.
- **Viseme Lip-Sync (3, cocok persis dengan `LipSyncDriver.ChannelNames`):** `jawOpen`, `mouthEE`, `mouthO` (terikat otomatis oleh `LipSyncDriver.BindFaceMesh` -> `BoundChannelCount == 3`).

### 4.3 Daftar 9 Klip Animasi (30 fps, Armature + BlendShape Curves)

| # | Nama Klip | File FBX | Frame | Durasi | Loop | Ukuran | Fungsi Gameplay |
|---:|---|---|---:|---:|---|---:|---|
| 1 | `Idle` | `ANIM_SUP_W01_A_Idle.fbx` | 60 | `2,00 s` | Ya | `209.068 B` | Napas lembut, goyang daun & kedip natural |
| 2 | `Blink` | `ANIM_SUP_W01_A_Blink.fbx` | 12 | `0,40 s` | Tidak | `203.548 B` | Kedipan penuh `BS_Blink_L/R` |
| 3 | `Fly` | `ANIM_SUP_W01_A_Fly.fbx` | 20 | `0,67 s` | Ya | `202.716 B` | Kepak sayap ceria saat memandu anak |
| 4 | `Land` | `ANIM_SUP_W01_A_Land.fbx` | 24 | `0,80 s` | Tidak | `203.244 B` | Mendarat lembut dengan squash-stretch |
| 5 | `Walk` | `ANIM_SUP_W01_A_Walk.fbx` | 24 | `0,80 s` | Ya | `205.756 B` | Jalan goyang mungil (waddle) |
| 6 | `Talk` | `ANIM_SUP_W01_A_Talk.fbx` | 36 | `1,20 s` | Ya | `210.012 B` | Berbicara dengan gestur kepala & sayap |
| 7 | `Happy` | `ANIM_SUP_W01_A_Happy.fbx` | 36 | `1,20 s` | Tidak | `213.180 B` | Lompat gembira, sayap terangkat, `BS_Smile` |
| 8 | `Sad` | `ANIM_SUP_W01_A_Sad.fbx` | 48 | `1,60 s` | Tidak | `211.116 B` | Empati lembut (bukan marah/menghukum) saat salah |
| 9 | `Explain` | `ANIM_SUP_W01_A_Explain.fbx` | 48 | `1,60 s` | Ya | `218.492 B` | Menunjuk/melambai saat memberi hint huruf A–E |

---

## 5. Integrasi Shared Character Pipeline Unity 6.3

Integrasi dilakukan **tanpa mengubah satu baris pun** kontrak maupun skrip inti 4 karakter utama:
- **Tidak disentuh (`0` diff dari `862d691`):** `shared_rig_contract.json`, `ICharacterAvatarView.cs`, `CharacterAnimatorDriver.cs`, `CharacterRoster.cs`, `LipSyncDriver.cs`, `EiraniaM2PlayModeTests.cs`, `tools/validate_m1.py`, `tools/validate_m2.py`. *(Catatan: `EiraniaModelImportPostprocessor.cs` tidak diubah untuk `SUP_W01_A`; hanya menyimpan diff `+4/-2` sebelumnya dari eksperimen `Art/Environments/` Magical Tree v3 karena `Art/Supporting/` sudah didukung sejak `862d691`.)*
- **File baru & ekstensi terisolasi:**
  - [sup_w01_a_contract.json](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Resources/Contracts/sup_w01_a_contract.json) — kontrak khusus `SUP_W01_A` (14 bone, 9 blendshape, 9 animasi, tinggi `0,50 m`, `<= 2.400 tris`, `<= 2` material).
  - [CompanionAvatarDriver.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/App/CompanionAvatarDriver.cs) — mengimplementasikan `ICharacterAvatarView` (kompatibel langsung dengan `LetterForest`), menggerakkan 9 `CompanionAnimationState`, mengatur auto-blink, mempulse emisi lentera hati via `MaterialPropertyBlock`, dan mengikat `LipSyncDriver` ke `SK_SUP_W01_A_LOD0`.
  - [EiraniaAssetValidator.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Editor/EiraniaAssetValidator.cs) — menambahkan `ValidateSupportingCharacterAsset(...)` dengan pengukuran bounds tepat dari 8 sudut `sharedMesh.bounds` yang ditransformasikan via `localToWorldMatrix` (bebas inflasi AABB bone terrotasi & tetap kompatibel dengan `Read/Write = OFF`).
  - [EiraniaM3PipelineBuilder.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Editor/EiraniaM3PipelineBuilder.cs) — menambahkan `SetupAndValidateSupW01A()` dan `CaptureSupW01AUnityPreview()` untuk membangun 2 material URP, remap FBX, mengonfigurasi 9 klip dengan `Avatar` Generic bersama, menyusun `AC_SUP_W01_A.controller` (`9` state) & `PF_SUP_W01_A.prefab`, memvalidasi kontrak, dan merender preview DX11.
  - [EiraniaM3PipelineTests.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Tests/UnityEditMode/EiraniaM3PipelineTests.cs) — menambahkan `M3_SupW01A_ContractPrefabAndAnimator_Valid`.
  - [EiraniaSupW01APlayModeTests.cs](file:///c:/Users/REZA/Documents/Eirania/unity-project/Assets/_Eirania/Tests/PlayMode/EiraniaSupW01APlayModeTests.cs) — menguji instansiasi prefab, `ICharacterAvatarView`, `LipSyncDriver` (`3` channel terikat, `ApplyVisemeFrame` + `LoadVisemeTimelineJson`), intensitas lentera, dan seluruh 9 state.
  - [validate_repo_assets.py](file:///c:/Users/REZA/Documents/Eirania/tools/validate_repo_assets.py) & [validate_m3.py](file:///c:/Users/REZA/Documents/Eirania/tools/validate_m3.py) — mengklasifikasikan `SUP_W01_A` ke kategori `approved_supporting_character_models` sambil tetap menegakkan `final_main_character_models == 0`.

---

## 6. Hasil Pengujian & Validasi

| Pengujian | Status | Detail Hasil Terverifikasi |
|---|---|---|
| **Blender MCP Build v5 (`guarded`)** | `PASS` | `73` ops, `2` atomic batch, total `35.833,73 ms` (`geom+uv 146,02 ms`, `bake 8.532,70 ms`, `rig+anim 351,12 ms`, `export 1.861,28 ms`, `22 render preview 24.131,94 ms`) |
| **Python `bpy` Fallback (`--factory-startup`)** | `PASS` | [build_sup_w01_a_bpy.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/build_sup_w01_a_bpy.py) selesai `11,99 s` (build+bake+export tanpa render preview); `3` tekstur PNG **byte-for-byte identik** (`337.834 / 184.324 / 108.815 B`), `SK_SUP_W01_A.fbx` `232.780 B`, `9` animasi FBX, `2.344 / 1.172 / 586` tris |
| **Unity Compile (`6000.3.30f1` LTS)** | `PASS` | `0` error CS, `0` warning CS |
| **Unity Asset Validator** | `PASS` | `[EIRANIA-SUP-W01-A] PASS lod0=2344 lod1=1172 lod2=586 lodGroup=True(3) bones=14 shapes=9 mats=2 clips=9 height=0,500m pivot=(0,000,0,000,-0,009) warnings=none` |
| **Unity URP DX11 Preview** | `PASS` | `202.482 B` penuh warna pada `NVIDIA GeForce GT 610` (termasuk emisi hati lentera hangat) |
| **Unity EditMode Tests** | `PASS` | **`13/13 PASS`** (`0,490 s`), termasuk `M3_SupW01A_ContractPrefabAndAnimator_Valid` (`0,058 s`), `M3_MagicalTreeProp_ValidatesWhenPresent` (`0,023 s`), `M1_CoreDomainSuite_All22Pass` (`0,038 s`) |
| **Unity PlayMode Tests** | `PASS` | **`9/9 PASS`** (`12,672 s`), termasuk `SupW01A_Prefab_InstantiatesAndDrivesAll9StatesAndLipSync` (`0,036 s`) |
| **Repo Validators (`M2`, `M3`, `repo_assets`)** | `PASS` | `validate_repo_assets`: `PASS` (`uncommitted=107`, `final_main_character_models=0`, `approved_supporting_models=11`, `experimental_environment_props=2`, `secrets=0`, `user_paths_in_code=0`, `temp_files=0`, `frozen_m1m2p2=0`, `lfs_ok=True`); `validate_m3`: `PASS` (`7` Blender scripts compiled, `CHAR_3D_MODELS=0`, `LEAKS=0`); `validate_m2`: `PASS` (`M1=22/22`, `M2=10/10`, `SQLite=3.45.1`, `97` keys/locale, `FINAL_3D_MODELS=13` historis = 11 `SUP_W01_A` + 2 Magical Tree v3) |
| **Device Android ARM64 Runtime** | `NOT TESTED` | Dijadwalkan pada **M5** sesuai roadmap resmi (APK build & uji perangkat fisik) |

---

## 7. Kendala yang Ditemukan & Perbaikan Selama Produksi

1. **Clipping kelopak mata pada v4 (`Blink`, `Happy`, `Sad`, `Celebrating`):** Skala normalisasi tinggi (`scale_factor=1,0048`) menggeser `EYE_C.z` sekitar `+3,6 mm` sehingga rekonstruksi sudut `tv` dari koordinat `Basis` terjepit, diperparah `nv=2` yang memotong lengkung bola mata. **Diperbaiki** di v5 dengan atribut vertex `LidUV`, `nv=4` (dan `Part_Body` `sides=22` agar tetap `<= 2.400`), `EYE_C` dihitung langsung dari bbox pasca-skala `Part_Eye`, radius kelopak `lry=0,0368 * sf_eye`, serta *AO pop-out* (`-0,045 m`) saat bake AO.
2. **`LOD1`/`LOD2` tidak tampil pada `lods_board` v4 & label bertumpuk:** `place_lods` lupa mereset `hide_render=False`, dan lebar label melebihi kolom. **Diperbaiki** (`hide_render=False`, sebaran `x=-0,50/0/+0,50`, capture `768 px`, label `12pt` rapi tanpa tumpang tindih).
3. **Fallback `bpy` menghasilkan UV `(0,0)` pada uji awal:** `bpy.ops.mesh.delete_loose()` menghapus seleksi sebelum `uv.smart_project`. **Diperbaiki** dengan menambahkan `select_mode(type='FACE')`, `select_all(action='SELECT')`, dan `use_uv_select_sync=True` — kini output PNG **byte-for-byte identik** dengan jalur MCP.
4. **EditMode `Height 0,600m` / `Pivot Y -0,026m`:** `SkinnedMeshRenderer.bounds` di Unity 6 membesar oleh AABB bone yang terrotasi sebelum frame render. **Diperbaiki** di `ValidateSupportingCharacterAsset` dengan mentransformasikan 8 sudut `sharedMesh.bounds` via `localToWorldMatrix` -> tepat **`0,500 m`** & **`0,000 m`**.
5. **PlayMode `LipSyncDriver` `0,0068` vs `> 0,7`:** `Update()` `LipSyncDriver` menimpa frame manual dengan envelope sinus prosedural saat `BeginSpeech` aktif tanpa timeline JSON. **Diperbaiki** di `EiraniaSupW01APlayModeTests` (tanpa mengubah `LipSyncDriver.cs`) untuk menguji keduanya: `ApplyVisemeFrame` langsung (`0,8f` / `80f`) **dan** `LoadVisemeTimelineJson` lintas frame.

---

## 8. Catatan Kejujuran Kualitas & Keterbatasan (M4 Polish)

- Model `SUP_W01_A` adalah **aset 3D prosedural-parametrik bersih siap pakai di Unity** (bukan sekadar blockout) yang memenuhi 100% spesifikasi teknis, ramah anak, dan setia pada konsep v1. Namun, dibanding sculpt manual seniman karakter profesional, detail serat kayu dan bulu masih sederhana dan dapat diperkaya pada **M4 (Visual Refinement)** jika diinginkan (mis. tekstur *hand-painted* tambahan atau `DELIMIT={'UV'}` saat desimasi `LOD2` `586 tris` agar tepi UV mask/perut pada jarak jauh tetap lebih tajam).
- `56` face UV kelopak mata tercatat *mirrored* oleh `uv audit` (tidak memengaruhi tampilan aktual karena tidak memakai normal map dan telah diverifikasi visual 100% normal biru di `face_orientation`).
- Pencarian merek `Lenteru` baru berbasis web terbuka; cek formal DJKI/WIPO tetap wajib sebelum rilis komersial.

---

## 9. Kepatuhan Guardrail & Status Git

- **Magical Tree v3 (`PROP_W01_MAGICAL_TREE_TEST`):** Dipertahankan utuh (`M3_MagicalTreeProp_ValidatesWhenPresent` `PASS`).
- **4 Karakter Utama (`IB1`, `IB3`, `IG1`, `IG3`):** Tetap **`HOLD`** (`0` model 3D utama).
- **M1 / M2 / M3 Track A:** Tidak diubah; `HEAD == origin/main == 862d6910a94071bc95fd64199c0238da419b5a4b`.
- **Keamanan:** `guarded` execution policy tetap aktif, `0` port TCP publik, `0` token/secret, `0` file `_tmp_*`.
- **Git:** Disetujui untuk commit & push terpisah (`C1` MCP integration, `C2` Magical Tree v3, `C3` `Lenteru` `SUP_W01_A` production) ke `origin/main` di atas base `862d6910a94071bc95fd64199c0238da419b5a4b`.
