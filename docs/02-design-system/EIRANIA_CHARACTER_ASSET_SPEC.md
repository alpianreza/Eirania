# EIRANIA — CHARACTER ASSET SPECIFICATION (PHASE 2.4)

> **[SUPERSEDED BY V2 — ARCHIVED]:** Dokumen V1 ini disimpan sebagai arsip historis (aset visual dipindahkan ke `art-source/_archive/`). Acuan aktif terbaru: [EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md](./EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md).

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P2-007` |
| **Status** | `DRAFT — PENDING USER APPROVAL` |
| **Assigned Agent** | `3D Artist, Unity Developer & Colab Engineer` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | [Character Bible](./EIRANIA_CHARACTER_BIBLE.md), [Technical Architecture](../01-foundation/04_Technical_Architecture.md), & [Colab Plan](../03-architecture/COLAB_INTEGRATION_PLAN.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\02-design-system\EIRANIA_CHARACTER_ASSET_SPEC.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Budget Geometri & Rig (OK), `CP-2` Shader, Tekstur & ASTC (OK), `CP-3` Pipeline Blender -> Colab -> Unity (OK) |
| **Validation Results** | PASS — 6.474 bytes pra-finalisasi, 87 baris, 0 model 3D final, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Character Bible](./EIRANIA_CHARACTER_BIBLE.md) | [Turnaround](./EIRANIA_CHARACTER_TURNAROUND.md) | [Expression Guide](./EIRANIA_CHARACTER_EXPRESSION_GUIDE.md) | [Animation Guide](./EIRANIA_CHARACTER_ANIMATION_GUIDE.md)

> **STATUS PRODUKSI 3D:** Dokumen ini adalah spesifikasi teknis persiapan. **Belum ada file model 3D final (`.blend`, `.fbx`, `.glb`) yang dibuat** sebelum *Character Bible* dan lembar *turnaround* disetujui pengguna.

---

## 1. Budget Geometri, Topologi & Sistem LOD

Target performa perangkat Android kelas menengah (RAM 4 GB, GPU setara Adreno 610 / Mali-G52, **>= 30 FPS stabil / 60 FPS ideal**):

| Parameter | `LOD0` (Gameplay Dekat / UI Hub) | `LOD1` (Eksplorasi Sedang) | `LOD2` (Jauh / Adventure Map) |
| :--- | :---: | :---: | :---: |
| **Batas Triangle (`CHAR_MC_BOY` / `CHAR_MC_GIRL`)** | **6.000 – 10.000 tris** *(target manis ~8.200)* | **3.500 – 5.000 tris** | **1.800 – 2.500 tris** |
| **Screen Height Switch (Unity LOD Group)** | `>= 35%` | `15% – 34%` | `< 15%` *(Cull `< 3%`)* |
| **Topologi & Deformasi** | *All-quads* bersih di wajah, bahu, siku, lutut (3 *edge loops* di sendi utama); tanpa *n-gon* atau *non-manifold* | Hapus detail jahitan/resleting kecil; pertahankan siluet *goggles* & *twin puff buns* | Siluet luar murni, animasi tulang sederhana |

---

## 2. Spesifikasi Skala, Pivot, Pose & Rigging

- **Skala Dunia:** `1 Blender Unit = 1.00 Meter` (`Scale = 1, 1, 1` ter-*apply* penuh sebelum ekspor). Tinggi karakter total **`1.00 m`**.
- **Orientasi & Pivot:** Pivot tepat di antara kedua telapak kaki pada titik lantai **`(0.0, 0.0, 0.0)`**; karakter menghadap sumbu depan Unity (`+Z` setelah konversi ekspor `-Z Forward, Y Up` dari Blender).
- **Pose Dasar (*Bind Pose*):** **`A-Pose`** ringan (lengan turun ~45 derajat dari bahu, jari terbuka rileks, kaki sejajar selebar pinggul) untuk mencegah distorsi ketiak bahu rompi *quilted* dan jaket koral.
- **Hierarki Tulang (*Skeleton*):**
  - Total **`35 – 45` bones** (batas keras `<= 48` agar aman untuk *GPU skinning* Android & batas 4 *bone weights per vertex*).
  - Kompatibel penuh dengan **Unity Humanoid Avatar** (memungkinkan *animation retargeting* dasar antar kedua karakter anak bila perlu, tetap ditimpa aksen gerak kepribadian masing-masing).
  - **Tulang Sekunder (*Spring/Dynamic Bones* ringan):** 2 tulang rambut depan + 1 tali kompas untuk `CHAR_MC_BOY`; 2 tulang *twin puff buns* (`L`/`R`) + 2 ujung pita + 1 tali tas kompas untuk `CHAR_MC_GIRL`.

---

## 3. Material, UV, Tekstur & Shader URP Mobile

| Parameter | Standar Teknis | Catatan Optimasi |
| :--- | :--- | :--- |
| **Jumlah Material per Karakter** | **Maksimal 2 material** (Target ideal: **1 material Atlas Utama + opsional 1 material Mata/Lensa**) | Meminimalkan *draw call* dan kompatibel penuh dengan **Unity URP SRP Batcher**. |
| **UV Layout** | 1 UV map rapi (`0–1` space), *texel density* wajah **2x lebih rapat** daripada sepatu/celana | Menjaga detail mata dan ekspresi tetap tajam saat *close-up* cerita *Story Castle*. |
| **Resolusi & Packing Tekstur** | **Maks `1024x1024 px`** untuk Albedo (`_BaseMap`); `512x512 px` untuk ORM (`R: AO`, `G: Roughness`, `B: Metallic`) & Normal Map (opsional) | Gunakan gradasi warna lembut pada *palette region* pakaian untuk menghindari artefak kompresi. |
| **Kompresi Android** | **ASTC 6x6** (Albedo) / **ASTC 8x8** (ORM/Atlas); nonaktifkan *Read/Write Enabled*; aktifkan *Mipmaps* | Menghemat RAM tekstur runtime (target total PSS app <= 900 MB). |
| **Shader** | **URP Stylized Lit** (Single Directional Light + *Baked/Vertex Ambient* + *Rim Light* lembut 15% + warna bayangan hangat, bukan hitam pekat) | Dilarang memakai *multi-pass fur shader*, *tessellation*, atau *real-time cloth simulation*. |

---

## 4. Pipeline Produksi: Blender -> Google Colab Ultra -> Unity 6

```text
[1. Blender Lokal / Colab Script]
  • Modeling + Sculpted Hair + UV + Rig + 17 Blendshapes + 11 Animasi
  • Simpan sumber .blend di art-source/characters/<char>/ (dilacak Git LFS — BUKAN Unity Assets/)
        │
        ▼
[2. Google Colab Ultra Batch Processing (via Google Drive `gdrive` CLI)]
  • Upload job/blend via `gdrive` -> Colab GPU (A100/L4/T4) jalankan Blender headless (`bpy`):
    - Bake Ambient Occlusion & Texture Atlas 1024x1024
    - Generate LOD1 & LOD2 otomatis + cek mesh manifold/triangle count
    - Render Turntable PNG 4-sudut untuk visual QA sebelum impor Unity
        │
        ▼
[3. Ekspor ke Unity 6 LTS (`unity-project/Assets/_Eirania/Shared/Characters/`)]
  • Format: FBX (Binary, Embedded Media OFF, Apply Transform ON, Bake Animation 30 FPS) atau glTF/GLB
  • Pengaturan Unity Import: Rig = Humanoid, Compression = Optimal, Read/Write = OFF, LOD Group aktif
```

---

## 5. Konvensi Penamaan File & Checklist QA Aset

- **Folder Sumber (LFS):** `art-source/characters/narelo_b2/` & `art-source/characters/talina_g1/`
- **Penamaan Aset:**
  - Sumber: `char_mc_boy_master.blend`, `char_mc_girl_master.blend`
  - Ekspor Unity: `SK_MC_Boy.fbx`, `SK_MC_Girl.fbx`
  - Tekstur: `T_MC_Boy_Albedo.png`, `T_MC_Boy_ORM.png`, `T_MC_Girl_Albedo.png`, `T_MC_Girl_ORM.png`
  - Animasi: `anim_mc_boy_<state>.fbx` / `anim_mc_girl_<state>.fbx` (sesuai 11 state wajib).
- **Checklist QA Sebelum Masuk Vertical Slice:** (1) Tris `<= 10.000` (LOD0), (2) Tinggi tepat `1.00 m`, pivot `(0,0,0)`, (3) Tulang `<= 45` & `<= 4` *skin weights/vertex*, (4) Seluruh 17+ *blendshapes* dan 11 klip animasi bebas tembus mesh (*clipping*), (5) Material `<= 2` & lolos *ASTC 6x6* tanpa warna pecah.
