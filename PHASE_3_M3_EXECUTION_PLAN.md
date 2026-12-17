# EIRANIA — PHASE 3 MILESTONE 3 (M3) EXECUTION PLAN
## Shared Rig & Character Asset Pipeline (`W01_LETTER_FOREST`)

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-PLAN` |
| **Status** | `DRAFT — AWAITING DESIGN & TOOL APPROVAL` |
| **Assigned Agent** | AGY Director + Art Director + Character Designer + 3D Artist + Animator + Unity Developer + Colab Engineer + QA Engineer |
| **Tanggal** | 2026-12-17 |
| **Input** | Baseline M2 commit `2f065b0`, [PHASE_3_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/PHASE_3_EXECUTION_PLAN.md), [EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/EIRANIA_CHARACTER_SYSTEM_V2_INDONESIA.md), [ENVIRONMENT_BIBLE.md](file:///c:/Users/REZA/Documents/Eirania/docs/02-design-system/ENVIRONMENT_BIBLE.md), [11_AUDIO_AND_VOICE_DIRECTION.md](file:///c:/Users/REZA/Documents/Eirania/docs/01-foundation/11_AUDIO_AND_VOICE_DIRECTION.md), [COLAB_INTEGRATION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/COLAB_INTEGRATION_PLAN.md) |
| **Output** | Dokumen ini (`PHASE_3_M3_EXECUTION_PLAN.md`), paket review visual [PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md), serta artefak teknis M3 (Track A pra-approval & Track B pasca-approval) |
| **Logs** | Log validasi Blender, Colab Ultra, & Unity Editor disimpan di scratch AGY (di luar repo) |
| **Checkpoints** | CP-1 Plan & Visual Review Packet dibuat; CP-2 Track A (kontrak teknis, rig/anim spec, pipeline script, konsep `SUP_W01`) selesai; CP-3 **Gerbang Persetujuan User** (Visual V2 + Blender LTS + opsi prioritas); CP-4 Track B (shared rig, 4 model V2, 11 animasi, integrasi Unity); CP-5 QA M3 & laporan |
| **Validation Results** | Menunggu eksekusi Track A & Gerbang Persetujuan User (`FINAL_3D_MODELS = 0`) |

---

## 0. Posisi pada Roadmap Resmi Phase 3 (Tidak Diubah)

| Milestone | Ruang Lingkup Resmi | Status |
|---|---|---|
| **M1** | Core Domain Engine, Localization, SQLite, Colab Preparation | **DONE** (`5f02bcd`) |
| **M2** | Unity Bootstrap dan Playable Greybox A–E (7 scene) | **DONE** (`2f065b0`) |
| **M3** | **Shared Rig dan Character Asset Pipeline** *(Aktif — Tahap Perencanaan)* | **IN PROGRESS (PLANNING)** |
| **M4** | Audio dua profil VO, UI Polish, dan visual refinement | **PENDING** |
| **M5** | Android APK ARM64, device testing, dan final vertical slice QA | **PENDING** |

**Pemisahan Tegas Pekerjaan M3 (Pre-Approval vs Post-Approval):**

| Track | Status Izin | Daftar Pekerjaan |
|---|---|---|
| **Track A — Pre-Approval** *(Boleh dikerjakan sekarang tanpa persetujuan desain final)* | **DISETUJUI (tanpa model final)** | 1. Arsitektur & spesifikasi *shared rig* (`JSON`/spec)<br>2. Spesifikasi 11 state animasi & kontrak `AnimatorController` di Unity (placeholder/greybox rig)<br>3. `ICharacterAvatarView`, `CharacterAnimatorDriver`, & `LipSyncDriver` stub (Unity C#)<br>4. Unity `AssetPostprocessor` & validator otomatis (polycount, LOD, bone, material, tinggi, UV)<br>5. Template script Python Blender (`bpy`) untuk validasi/ekspor FBX (tanpa menjalankan modeling)<br>6. Notebook/config Colab Ultra untuk turntable 360° & audit polycount otomatis<br>7. Konsep & lembar 3 kandidat orisinal `SUP_W01` + daftar aset (*asset checklist*)<br>8. Manifest lengkap baris VO `W01` A–E & kontrak metadata viseme (persiapan M4)<br>9. Dokumen review visual 4 karakter V2 ([PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md)) |
| **Track B — Post-Approval** *(DILARANG dikerjakan sebelum user menyetujui gerbang desain & instalasi)* | **TERKUNCI — BUTUH APPROVAL** | 1. Instalasi Blender LTS (stabil) di host lokal *(butuh izin instalasi)*<br>2. Modeling 3D final `CHAR_MC_BOY_01`, `BOY_02`, `GIRL_01`, `GIRL_02` (`.blend`/`.fbx`)<br>3. Rigging & *skin weighting* final 4 karakter pada *shared base rig*<br>4. Pembuatan 18 *blendshapes* wajah final & 11 klip animasi final<br>5. Modeling, rigging, & animasi final `SUP_W01` (setelah konsep & riset nama disetujui)<br>6. Pembuatan prop/lingkungan 3D final `W01_LETTER_FOREST` (pohon, tunggul, ubin huruf) |

---

## 1. Shared Character Rig Architecture

Keempat karakter utama anak Indonesia (`CHAR_MC_BOY_01` `IB1`, `CHAR_MC_BOY_02` `IB3`, `CHAR_MC_GIRL_01` `IG1`, `CHAR_MC_GIRL_02` `IG3`) wajib berbagi **1 *Shared Base Rig*** agar seluruh klip animasi tubuh dapat dipakai ulang 100% tanpa animasi terpisah per karakter.

**Dimensi & Proporsi Kanonik (`Unity 1 unit = 1 meter`):**
- Tinggi total: **`1.00 m`** (termasuk batas atas peci `IB3`, goggles `IB1`, puncak kuncir `IG1`, dan *bergo* `IG3` agar framing kamera & hitbox seragam).
- Rasio kepala-ke-tubuh: **`1 : 2.8`** (kepala `~0.35 m`, usia visual 4–6 tahun ramah balita).
- Tinggi bahu: **`0.65 m`** | Tinggi pinggul (`Hips`): **`0.40 m`** | Pivot `Root`: `(0, 0, 0)` tepat di tengah telapak kaki, menghadap `+Z` di Unity (`-Y` di Blender sebelum rotasi ekspor).

**Hierarki Tulang (`38` bone inti + `4` bone sekunder opsional = `42` bone, dalam batas `35–45` bone):**

```text
Root (0, 0, 0)                                  # Ground pivot & root-motion reference (1)
└── Hips (y=0.40m)                              # Center of mass (2)
    ├── Spine (y=0.47m)                         # Lower torso (3)
    │   └── Chest (y=0.56m)                     # Upper torso & breath cycle (4)
    │       ├── Neck (y=0.65m)                  # (5)
    │       │   └── Head (y=0.72m)              # (6)
    │       │       ├── Eye_L / Eye_R           # Look-at & blink support (7–8)
    │       │       ├── Jaw                     # Optional backup utk viseme lebar (9)
    │       │       ├── [Socket_Headwear]       # Anchor non-deform: goggles/peci
    │       │       └── [Hair_Ponytail_01..02]  # Sekunder opsional (hanya aktif IG1, 2 bone)
    │       ├── Shoulder_L / Shoulder_R         # Clavicle (10–11)
    │       │   ├── UpperArm_L / UpperArm_R     # (12–13)
    │       │   ├── LowerArm_L / LowerArm_R     # (14–15)
    │       │   └── Hand_L / Hand_R             # (16–17)
    │       │       ├── Thumb_01/02_L,R         # (18–21)
    │       │       ├── Index_01/02_L,R         # Utk pose menunjuk hint (22–25)
    │       │       └── MidRing_01/02_L,R       # Mitten-block ramah balita (26–29)
    │       │       └── [Socket_Hand_R]         # Prop pegangan (non-deform)
    │       └── [Bergo_Drape_L / _R]            # Sekunder opsional (hanya IG3, 2 bone rotasi lembut)
    ├── [Socket_Hip_Compass] / [Socket_Satchel] # Anchor aksesori pinggang/selempang
    ├── UpperLeg_L / UpperLeg_R                 # (30–31)
    │   ├── LowerLeg_L / LowerLeg_R             # (32–33)
    │   ├── Foot_L / Foot_R                     # (34–35)
    │   └── Toe_L / Toe_R                       # (36–37)
    └── [Total Deform Inti = 37 bone; +2 IG1 atau +2 IG3 = 39 bone; maks 41–42 bone]
```

**Aturan Anti-Clipping per Karakter:**
- **`IB1` (Goggles):** Dipasang kaku pada `Socket_Headwear` mengikuti `Head`; tali goggles menjadi bagian mesh kepala/band dengan *weight* 100% `Head` agar tidak menembus rambut saat menoleh.
- **`IB3` (Peci Navy):** Dipasang kaku pada `Socket_Headwear` (100% `Head`); kerah koko melekat pada `Chest`/`Neck` tanpa lipatan tipis ganda.
- **`IG1` (Kuncir Kuda Satu):** **Hanya 1 ponytail** (bukan *twin buns*). Pangkal pita terikat 100% `Head`; `Hair_Ponytail_01` & `02` menerima animasi sekunder *follow-through* / rotasi spring ringan (`max ±25 deg`, nol simulasi rambut berat).
- **`IG3` (Hijab *Bergo*):** Menutup rambut & leher **100% tanpa celah** pada rotasi kepala ekstrem (`yaw ±55 deg`, `pitch ±30 deg`, `roll ±20 deg`). Bagian mahkota 100% `Head`; kelim bahu (*tucked shoulder drape*) memakai *smooth weight blend* (`Chest 60% / Neck 25% / Shoulder 15%`) + maksimal 2 bone lembut `Bergo_Drape_L/R` (tanpa Unity Cloth simulation yang berat & rentan *clipping*).

**Rig Type Unity (Generic vs Humanoid):**
- Karena proporsi anak *stylized* `1 : 2.8` (kepala besar, lengan pendek) sering mengalami distorsi bahu pada *Humanoid muscle retargeting*, M3 merekomendasikan **uji banding cepat di Track A/B** dengan **`Animation Type = Generic` (berbagi 1 `Avatar` skeleton identik)** sebagai pilihan utama, dan `Humanoid` sebagai fallback hanya jika di fase berikutnya kita mengimpor animasi eksternal.

---

## 2. Blender-to-Unity Pipeline

**Aturan Sumber & Repositori (Git LFS sudah aktif di `.gitattributes`):**
```text
art-source/                                    # Sumber produksi (BUKAN runtime dependency)
├── characters/
│   ├── shared/
│   │   ├── EIR_CHAR_SharedRig_v01.blend       # Master rig + 18 blendshape template (Track B)
│   │   └── animations/EIR_ANIM_Shared_v01.blend
│   ├── char_mc_boy_01/EIR_CHAR_BOY_01_v01.blend
│   ├── char_mc_boy_02/EIR_CHAR_BOY_02_v01.blend
│   ├── char_mc_girl_01/EIR_CHAR_GIRL_01_v01.blend
│   └── char_mc_girl_02/EIR_CHAR_GIRL_02_v01.blend
└── supporting/sup_w01/EIR_SUP_W01_v01.blend

unity-project/Assets/_Eirania/Art/             # Hasil ekspor FBX/tekstur tervalidasi
├── Characters/
│   ├── Shared/ (Avatar, AnimatorController, M_Char_MatteSatin.shadergraph, Animations/*.fbx)
│   ├── CHAR_MC_BOY_01/ (SK_CHAR_MC_BOY_01.fbx, T_CHAR_MC_BOY_01_D.png, M_CHAR_MC_BOY_01.mat)
│   ├── CHAR_MC_BOY_02/
│   ├── CHAR_MC_GIRL_01/
│   └── CHAR_MC_GIRL_02/
└── Supporting/SUP_W01/
```

**Preset Ekspor FBX Blender -> Unity (diotomatisasi via `tools/blender/export_eirania_fbx.py`):**
- Format: **FBX 7.4 Binary** | Scale: `1.0` | Apply Scalings: `FBX Units Scale`
- Axis: **`-Z Forward`**, **`Y Up`** | `Use Space Transform = ON` | `Apply Modifiers = ON` (kecuali `Armature`)
- Geometry: `Smoothing = Face` | `Tangent Space = OFF` (hemat memori) | `Apply Transform = ON`
- Armature: **`Only Deform Bones = ON`** | **`Add Leaf Bones = OFF`**
- Animation:
  - Mesh FBX (`SK_*.fbx`): `Bake Animation = OFF` (hanya mesh + LOD0/1/2 + armature + 18 blendshapes).
  - Anim FBX (`ANIM_*.fbx`): `Bake Animation = ON`, `30 fps`, *All Actions = OFF*, ekspor 1 NLA strip per file, `Simplify = 0.25`.

**Otomasi & Peran Google Colab Ultra (`COLAB_INTEGRATION_PLAN.md`):**
- **Blender Lokal (CPU/headless):** Authoring, rigging, weight painting, validasi pre-export, ekspor FBX.
- **Google Colab Ultra (GPU):** Karena GPU lokal hanya **GT 610 (Fermi)**, *rendering turntable 360°*, *AO/curvature baking*, kompresi/batch atlas tekstur, dan eksperimen AI-assisted *concept/blockout* dialihkan ke Colab Ultra (Blender headless Linux di Colab GPU) lalu dikirim balik via Google Drive (`gdrive` CLI 30 TB) / GitHub.
- **Unity `AssetPostprocessor` (`EiraniaModelImportPostprocessor.cs`):** Otomatis memeriksa & menerapkan `importScale = 1`, `meshCompression = Medium`, `isReadable = false`, `importCameras = false`, `importLights = false`, `maxBonesPerVertex = 4`, `ASTC 6x6`, serta memunculkan error jelas bila ada file melanggar budget M3.

---

## 3. Character Asset Specifications

| Parameter | `CHAR_MC_BOY_01` (`IB1`) | `CHAR_MC_BOY_02` (`IB3`) | `CHAR_MC_GIRL_01` (`IG1`) | `CHAR_MC_GIRL_02` (`IG3`) |
|---|---|---|---|---|
| **Tinggi / Rasio** | `1.00 m` / `1:2.8` | `1.00 m` / `1:2.8` | `1.00 m` / `1:2.8` | `1.00 m` / `1:2.8` |
| **Ciri Siluet Khas** | Aviator goggles + rompi biru tenun + kompas pinggul | Peci navy berpin bintang + koko hijau + satchel | **1 kuncir kuda** berpita kuning + jaket koral-berry | **Hijab *bergo* mustard** + tunik teal batik |
| **LOD0 / LOD1 / LOD2** | `6k–10k` / `~50%` / `~25%` tris | `6k–10k` / `~50%` / `~25%` tris | `6k–10k` / `~50%` / `~25%` tris | `6k–10k` / `~50%` / `~25%` tris |
| **Material Maks** | `1–2` (Body Atlas + Eye) | `1–2` (Body Atlas + Eye) | `1–2` (Body Atlas + Eye) | `1–2` (Body Atlas + Eye) |
| **Tekstur Atlas** | `1024x1024` (ASTC 6x6) | `1024x1024` (ASTC 6x6) | `1024x1024` (ASTC 6x6) | `1024x1024` (ASTC 6x6) |
| **Shader URP** | Stylized Matte-Satin + Fresnel Rim `+15–20%` | Sama | Sama | Sama |
| **Bone Sekunder** | `0` (goggles di socket) | `0` (peci di socket) | `2` (`Hair_Ponytail_01..02`) | `2` (`Bergo_Drape_L/R`) |
| **Blendshapes** | `18` standar | `18` standar | `18` standar | `18` standar |

**Daftar 18 Facial Blendshapes Standar (identik di 4 karakter):**
- **Mata & Kedip (4):** `eyeBlink_L`, `eyeBlink_R`, `eyeWide`, `eyeSquintHappy`
- **Alis (4):** `browUp_L`, `browUp_R`, `browSadSoft`, `browCurious`
- **Emosi Mulut (4):** `mouthSmile`, `mouthSmileBig`, `mouthFrownSoft`, `mouthOpenExcited`
- **Lip-Sync / Viseme `id-ID` & `en-US` (6):** `jawOpen` (`/a/`), `mouthEE` (`/i/`, `/e/`), `mouthO` (`/o/`), `mouthFunnel` (`/u/`, `/w/`), `mouthClosedMBP` (`/m/`, `/b/`, `/p/`), `mouthFV` (`/f/`, `/v/`).

**Penamaan & Konvensi File:** `SK_<ID>.fbx`, `M_<ID>.mat`, `T_<ID>_Albedo.png`, `T_<ID>_ORM.png` *(R=AO, G=Roughness, B=Metallic)*, `ANIM_Shared_<State>.fbx`.

---

## 4. Animation Requirements (11 State Wajib + Animator Controller)

| # | State Name | Durasi | FPS | Loop | Blend In | Parameter / Trigger Unity | Catatan Perilaku Anak (2–7 thn) |
|---|---|---|---|---|---|---|---|
| 1 | `Idle` | `3.0 s` | 30 | Ya | `0.20 s` | Default (`Speed < 0.05`) | Napas lembut, kedip otomatis `3–5 s`, *bored wave* jika diam `> 8 s` |
| 2 | `Walking` | `0.8 s` | 30 | Ya | `0.15 s` | `Speed` (`0.1 – 1.8 m/s`) | Langkah ringan `1.4 m/s`, ayunan lengan membulat ceria |
| 3 | `Running` | `0.55 s` | 30 | Ya | `0.12 s` | `Speed` (`> 1.8 m/s`) | Lari *playful* `2.6 m/s`, *squash-stretch* halus `5–8%`, hijab/satchel stabil |
| 4 | `Jumping` | `0.75 s` | 30 | Tidak | `0.08 s` | `TriggerJump` | Lompatan pendek `0.35 m`, mendarat empuk |
| 5 | `Talking` | `2.0 s` | 30 | Ya | `0.15 s` | `IsTalking` (bool) | Gestur tangan ramah (layer upper-body/additive); mulut dikontrol `LipSyncDriver` |
| 6 | `Happy` | `1.2 s` | 30 | Tidak | `0.10 s` | `TriggerHappy` | Tepuk tangan ceria & goyang bahu hangat (jawaban benar) |
| 7 | `Sad` | `0.8 s` | 30 | Tidak | `0.15 s` | `TriggerSad` | Geleng lembut & bahu sedikit turun, **tanpa tangis/marah**, langsung lanjut *encouraging* |
| 8 | `Surprised` | `0.9 s` | 30 | Tidak | `0.08 s` | `TriggerSurprised` | Lonjakan kecil `10 cm` penuh takjub |
| 9 | `Celebrating` | `1.8 s` | 30 | Tidak | `0.12 s` | `TriggerCelebrate` | Putaran tarian kecil akhir ronde `A–E` |
| 10 | `Interaction` | `1.1 s` | 30 | Tidak | `0.12 s` | `TriggerInteract` + `HintLevel` | Menunjuk kartu huruf saat Hint Level 1–2 / menunduk mengambil benda |
| 11 | `Sleepy_Rest` | `2.6 s` | 30 | Ya | `0.30 s` | `IsResting` (bool) | Menguap manis & melambai istirahat saat `DailyLimitMinutes` tercapai |

*Catatan Integrasi M2:* `CharacterAnimatorDriver` pada `Eirania.App` akan menerima event dari `LetterForestSceneController` (tetap aman tanpa error bila karakter yang terpasang masih placeholder greybox `GreyboxAvatarFactory` tanpa `Animator`).

---

## 5. Supporting Character `SUP_W01` (Konsep Awal — Bukan Karakter Utama)

Sesuai aturan `GEMINI.md` dan `ENVIRONMENT_BIBLE.md`: `SUP_W01` adalah **karakter pendukung non-manusia orisinal** khas `W01_LETTER_FOREST` (membantu demonstrasi & memberi petunjuk lembut, **bukan** pengganti 4 anak manusia Indonesia). Nama lama V1 (*Kiko/Bubu/Lala/Momo*) **dilarang** digunakan.

**Spesifikasi Teknis Target `SUP_W01`:**
- Tinggi: **`0.45 – 0.55 m`** (setengah tinggi anak `1.00 m` agar tidak mendominasi framing).
- Polycount: **`<= 3.500 tris`** (`LOD0`), `LOD1 ~50%`.
- Rig: **`12 – 22 bone`** (Generic, ringkas).
- Tekstur: **`512x512`** atlas (ASTC 6x6), `1` material.
- Animasi (6 state ringkas): `Idle`, `Hover_or_Hop`, `Talking`, `PointHint`, `Happy`, `Sleepy`.

**3 Kandidat Konsep Orisinal (untuk dipilih user sebelum riset nama & visual turnaround):**
1. **Kandidat `SUP_W01_A` — Anak Burung Hantu Kayu-Lentera:** Bulu bundar cokelat kayu & krem, perut berpendar kuning hangat `#FFB703` saat membacakan bunyi huruf, topi daun kecil. *(Cocok dengan tema lentera `W01` & mudah dibaca di siluet kecil).*
2. **Kandidat `SUP_W01_B` — Kunang-Kunang Bersayap Daun:** Tubuh mungil membulat kuning-madu, sayap daun sage `#68B684` berpola urat lembut, melayang tenang menunjuk kartu huruf pada Hint Level 1–2.
3. **Kandidat `SUP_W01_C` — Tupai Hutan Penjaga Daun Huruf:** Ekor berbulu halus bundar melengkung, tas kecil berisi daun berukir huruf, ekspresif dan lincah di atas tunggul kayu.

---

## 6. Audio Preparation (Jembatan M3 -> M4, Tanpa Mengubah Roadmap)

Produksi rekaman/TTS VO, mastering FFmpeg (`-16 LUFS` VO / `-26 LUFS` BGM), auto-ducking, dan SFX/BGM **tetap berada di M4**. Yang disiapkan di M3 hanyalah **kontrak & hook karakter** agar rig & kode siap menerima audio M4 tanpa rework:
1. **Kontrak `IVoiceOverService`:** Memisahkan interface dari `AudioVoStub` M2 sehingga M4 tinggal menukar implementasi ke `OfflineAddressablesVoiceOverService`.
2. **Kontrak `LipSyncDriver` + Metadata Viseme:** Format JSON ringan per klip (`{ "clip": "...", "fps": 30, "frames": [[jaw, ee, o, u, mbp, fv], ...] }`) atau *fallback* amplitude envelope `AudioSource.GetOutputData` yang memetakan langsung ke 6 blendshape viseme di `SkinnedMeshRenderer`.
3. **Manifest Lengkap Baris VO `W01` A–E (siap produksi M4):**
   - `2` profil universal (`VOICE_HERO_BOY`, `VOICE_HERO_GIRL`) × `2` locale native terpisah (`id-ID`, `en-US`) × (`5` bunyi huruf + `5` kata objek + `5` kosakata bridge + `11` baris `Instructions.json` + `3` baris `Stories.json`) = **`~116` klip pendek offline** (tanpa 1 pun hardcode nama karakter, dan tanpa live online TTS).
   - Verifikasi konsistensi format ekstensi: seluruh referensi `LearningContent.json` memakai `.ogg` (Vorbis `96–128 kbps`, mono, 48 kHz master WAV di arsip produksi).

---

## 7. Asset Optimization untuk Android Mid-Range (30–60 FPS)

| Parameter | Target Maksimum | Penegakan di Unity 6 LTS + URP Mobile |
|---|---|---|
| **Total Scene Aktif (`W01`)** | `<= 60.000 – 90.000 tris` | `LODGroup` pada karakter & landmark; culling distance pada prop kecil |
| **Draw Calls per Frame** | `<= 65 draw calls` | SRP Batcher ON, Static Batching (prop statis), GPU Instancing (rumput/daun) |
| **Skin Weights** | `4` bones (`LOD0`), `2` (`LOD1/2`) | `QualitySettings.skinWeights` & per-`SkinnedMeshRenderer` |
| **Tekstur Karakter / Prop** | `1024x1024` ASTC 6x6 / `512x512` ASTC 8x8 | `Read/Write Enabled = OFF`, `Mipmap = ON`, `Generate Physics Shape = OFF` |
| **Pencahayaan Mobile** | `1` Directional Light + Baked Lightmap + SH | Tanpa real-time point light banyak; shadow resolution Low/Medium `1024` |
| **Ukuran Paket (M5 target)** | Base AAB `<= 150 MB`; pack `W01` `<= 60–90 MB` | Addressables groups: `chars_shared`, `char_boy_01..girl_02`, `w01_env`, `w01_audio_id`, `w01_audio_en` |
| **Git & `.gitattributes`** | Aset biner via Git LFS | Tambahkan rule teks `*.unity`, `*.asset`, `*.prefab`, `*.mat`, `*.meta` (dan `*.so` LFS sebelum M5) |

---

## 8. QA & Definition of Done (DoD) M3

**Verifikasi Otomatis & Manual:**
1. **Blender Pre-Export Validator (`bpy`):** cek skala `1.00 m ± 0.02 m`, pivot `(0,0,0)`, tris `LOD0 <= 10.000`, `35–45` bone, `18` blendshape, nama bone sesuai kontrak, nol *non-manifold* / *inverted normal*, UV dalam `[0,1]` dengan padding `>= 8 px`.
2. **Unity `AssetPostprocessor` & EditMode Tests:** cek semua FBX di `Assets/_Eirania/Art/Characters/` otomatis memenuhi batas, `AnimatorController` memiliki tepat 11 state + seluruh parameter, dan `ICharacterAvatarView` lulus uji swap 4 karakter (`CHAR_MC_BOY_01..CHAR_MC_GIRL_02`).
3. **Colab Ultra 360° Turntable & Pose Extremes Check:** render otomatis tampak depan/samping/belakang/3-4 + pose ekstrem (`head yaw ±55 deg`, `arm raise 160 deg`, `jump`, `sit`) untuk memverifikasi nol *clipping* pada hijab `IG3`, kuncir `IG1`, peci `IB3`, dan goggles `IB1`.
4. **Siluet & Readability:** uji kontras pada ukuran `48px / 64px / 128px` di atas latar `#68B684` (`W01`).
5. **Regresi M1 & M2:** `validate_m1.py`, `validate_m2.py`, UTF EditMode & PlayMode tetap **100% PASS** (`0` error/warning).

**Definition of Done M3:**
- **Gate M3-A (Pre-Approval):** Spesifikasi rig/animasi, `AssetPostprocessor`, `CharacterAnimatorDriver`, `LipSyncDriver`, script Blender validator/exporter, config Colab turntable, manifest VO `W01`, dan lembar 3 kandidat `SUP_W01` selesai & lolos uji (`FINAL_3D_MODELS = 0`).
- **Gate M3-B (Post-Approval):** Setelah user menyetujui visual V2 & instalasi Blender LTS — *shared rig*, model final 4 karakter V2 (`LOD0–2`, `18` blendshapes), 11 animasi, dan konsep/model `SUP_W01` terintegrasi mulus ke `CharacterSelection` & `W01_LetterForest` di Unity `6000.3.30f1`, menggantikan primitif greybox tanpa mematahkan PlayMode tests.

---

## 9. Dependency & Risiko Teknis

| Risiko / Dependency | Dampak | Mitigasi |
|---|---|---|
| **Persetujuan visual V2 belum diberikan** | Track B terkunci | Selesaikan seluruh Track A terlebih dahulu; sediakan paket review siap klik [PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/PHASE_3_M3_CHARACTER_VISUAL_REVIEW.md) |
| **Blender belum terpasang di host** | Tidak bisa menjalankan `bpy` lokal | Minta izin instalasi **Blender LTS** stabil gratis; siapkan script `bpy` sejak Track A |
| **GPU lokal GT 610 (Fermi, tanpa Vulkan, 2 GB VRAM)** | Viewport Blender/Unity berat & Cycles/Eevee lambat | Offload render turntable 360° & AO baking ke **Google Colab Ultra**; gunakan `-nographics` / `-force-d3d11` secara lokal |
| **Clipping hijab `IG3` / ponytail `IG1` saat bergerak** | Mengurangi kualitas visual & kesopanan desain | *Tucked shoulder drape* + weight blend tanpa cloth simulation; batas rotasi bone sekunder `±25 deg`; uji pose ekstrem otomatis |
| **Distorsi bahu Humanoid retargeting pada proporsi `1:2.8`** | Animasi terlihat aneh | Default ke **Generic shared skeleton** (1 Avatar identik); uji banding sebelum mengunci |
| **Ukuran aset melebihi target Android** | AAB > 150 MB atau FPS < 30 | Penegakan budget otomatis di `AssetPostprocessor` + pemisahan Addressables per karakter & locale |
| **Native `libsqlite3.so` ARM64 (catatan M2 -> M5)** | Android API 24+ jatuh ke fallback JSON jika belum dibundel | Tetap ditandai sebagai *carry-over* resmi untuk **M5** (Android APK build), tidak menggeser urutan M3 |
