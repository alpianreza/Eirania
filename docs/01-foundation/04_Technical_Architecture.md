# EIRANIA — TECHNICAL ARCHITECTURE DOCUMENT

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P1-004` |
| **Status** | `DRAFT — READY FOR REVIEW (Gate 1)` |
| **Assigned Agent** | `Product Architect & Unity Developer` |
| **Tanggal** | 17 Desember 2026 (Rev 1.1 — Master Init & Bilingual Core) |
| **Input** | Master Project Initialization (Bagian 12–13), Bilingual System, [Audit Rev 1.2](../../EIRANIA_STUDIO_INITIAL_AUDIT.md), [PRD](./01_PRD_Product_Requirement_Document.md) |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\01-foundation\04_Technical_Architecture.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Layer & Modul `.asmdef` (OK), `CP-2` Skema SQLite & Supabase Sync (OK), `CP-3` Pipeline Aset, CI & Keamanan (OK) |
| **Validation Results** | PASS (Rev 1.1) — 12.018 bytes pra-finalisasi, 181 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [PRD](./01_PRD_Product_Requirement_Document.md) | [GDD](./02_GDD_Game_Design_Document.md) | [LDD](./03_LDD_Learning_Design_Document.md) | [Visual](./05_Visual_Direction_Document.md) | [Brand](./06_Brand_Identity_Document.md) | [Bilingual Arch](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) | [ID Curr](./08_INDONESIAN_CURRICULUM.md) | [EN Curr](./09_ENGLISH_CURRICULUM.md) | [Bilingual Guide](./10_BILINGUAL_CONTENT_GUIDELINES.md) | [Audio/Voice](./11_AUDIO_AND_VOICE_DIRECTION.md) | [Colab Plan](../03-architecture/COLAB_INTEGRATION_PLAN.md)

---

## 1. Prinsip Arsitektur

1. **Offline-First by Design:** SQLite lokal adalah *source of truth* saat bermain; cloud bersifat opsional (sinkronisasi di balik Parent Gate).
2. **Modular Assembly Boundaries:** Setiap dunia pembelajaran dipisah lewat Unity `.asmdef` dan paket Addressables agar dapat diuji, dibangun, dan diunduh secara independen.
3. **Production-Runtime Decoupling:** Blender, Figma, dan skrip AI hanya berjalan pada tahap produksi aset (`art-source/`), **bukan** sebagai dependensi runtime di perangkat Android.
4. **Performance-Budgeted:** Dirancang sejak awal untuk perangkat Android kelas menengah (RAM 4 GB, GPU Adreno 610 / Mali-G52 setara) dengan alokasi memori dan *draw call* terukur.

---

## 2. Arsitektur Lapisan Sistem & Modul Unity (`.asmdef`)

```text
+-----------------------------------------------------------------------------+
| PRESENTATION: Unity 6 LTS + URP Mobile                                      |
|  • Eirania.UI (HUD Anak, Safe Area, Parent Gate, Parent Dashboard)          |
|  • Eirania.Worlds.* (W01_LetterForest .. W06_StoryCastle via Addressables)   |
+--------------------------------------+--------------------------------------+
                                       |
                                       v
+-----------------------------------------------------------------------------+
| DOMAIN & SERVICES (Modular C# .asmdef)                                      |
|  • Eirania.Core (AppLifecycle, SceneRouter, EventBus, TimeLimiter, Billing) |
|  • Eirania.Learning (Deterministic Adaptive Engine, Leitner Scheduler)      |
|  • Eirania.Audio (Voice-First Queue, Ducking BGM, Localization Audio Keys)  |
+--------------------------------------+--------------------------------------+
                                       |
                                       v
+-----------------------------------------------------------------------------+
| DATA & INFRASTRUCTURE                                                       |
|  • Eirania.Storage (SQLite Wrapper + Migrasi Skema)                         |
|  • Eirania.Sync (Opsional Phase 4+: Supabase REST/Auth di balik Parent Gate)|
+-----------------------------------------------------------------------------+
```

---

## 3. Struktur Repository & Proyek Unity

```text
Eirania/
├── .agents/ & GEMINI.md            # Aturan orkestrasi AGY & 12 role (Phase 0.5)
├── Localization/                   # id-ID/ & en-US/ JSON tables terpusat (tanpa hardcode)
├── docs/                           # 01-foundation/, 02-design-system/, 03-architecture/, 04-audit-logs/
├── art-source/                     # File .blend, tekstur mentah, ekspor Figma (Git LFS — di luar Unity)
├── audio-source/                   # Master WAV VO/SFX/BGM & skrip normalisasi FFmpeg
├── tools/                          # Skrip Python 3.11 (.venv) untuk validasi JSON/aset
├── backend/                        # Migrasi SQL & Edge Functions Supabase (Phase 4+)
└── unity-project/                  # Unity 6 LTS (URP Mobile, Android IL2CPP ARM64)
    └── Assets/_Eirania/
        ├── Core/ | Audio/ | AdaptiveLearning/ | Storage/ | UI/ | ParentDashboard/
        ├── Shared/                 # Shader stylized, karakter, prefab umum
        └── Worlds/                 # W01_LetterForest/ .. W06_StoryCastle/
```

---

## 4. Tech Stack & Strategi Compute (Memanfaatkan Google AI Ultra)

| Lapisan | Pilihan Teknologi | Justifikasi |
| :--- | :--- | :--- |
| **Game Engine** | **Unity 6 LTS** + **URP Mobile** + **Unity Input System** + **Unity Test Framework** | Dukungan matang ARM64/IL2CPP, Addressables, Play Asset Delivery, input sentuh adaptif, & otomasi uji Edit/PlayMode. |
| **Local Database** | **SQLite** (`sqlite-net-pcl` / native binding terverifikasi) | Cepat, tanpa server, 100% offline, transaksi ACID aman untuk progres anak per `locale`. |
| **Backend (Phase 4+)** | **Supabase** (PostgreSQL + Auth + **Row Level Security** + **REST API**) | Sync lintas perangkat opsional & verifikasi langganan aman untuk orang tua. |
| **3D, UI & Animasi** | **Blender** + Python API + MCP (FBX/glTF + **LOD system**); **Figma** (+ MCP) -> **Unity UI Toolkit atau uGUI**; **Blender Animation + Unity Animator + Animation Rigging** *(Rive opsional)* | Standar produksi ringan; `.blend` di `art-source/` via Git LFS. *(Jangan mengganti baseline tanpa alasan teknis & persetujuan.)* |
| **Compute & Pipeline** | **Google AI Ultra** (*Colab Ultra* ~1.000–2.000 CCU/bln, background 24j + **Google One 20–30 TB** + kredit **AI Studio/Cloud** USD 40–100/bln) + **GitHub Actions (GameCI)** | Colab Ultra menutup AI 3D, batch mesh/tekstur/audio/dataset, & eksperimen GPU ([COLAB_INTEGRATION_PLAN.md](../03-architecture/COLAB_INTEGRATION_PLAN.md)); GameCI mem-build APK/AAB agar tidak membebani PC lokal. |
| **Uji Perangkat** | **Android SDK + ADB + Android Emulator / MuMuPlayer 6.8.15.0 + Perangkat Fisik** | Validasi APK nyata, `adb logcat`, & `adb exec-out screencap`. |

---

## 5. Skema Database Lokal (SQLite DDL Ringkas)

```sql
CREATE TABLE parent_account (
  parent_id TEXT PRIMARY KEY,          -- UUID lokal; ditautkan ke Supabase hanya jika sync aktif
  pin_or_gate_mode TEXT NOT NULL,      -- 'MATH' | 'HOLD_3S'
  subscription_tier TEXT NOT NULL,     -- 'FREE' | 'PASS_MONTHLY' | 'PASS_YEARLY' | 'LIFETIME'
  cloud_sync_enabled INTEGER DEFAULT 0,
  updated_at TEXT NOT NULL
);

CREATE TABLE child_profiles (
  child_id TEXT PRIMARY KEY,           -- UUID lokal tanpa PII sensitif
  nickname TEXT NOT NULL,              -- Maks 16 karakter (bukan nama lengkap resmi)
  avatar_key TEXT NOT NULL,            -- 'CHAR_MC_BOY_01' | 'CHAR_MC_BOY_02' | 'CHAR_MC_GIRL_01' | 'CHAR_MC_GIRL_02'
  age_tier TEXT NOT NULL,              -- 'TIER_A' | 'TIER_B' | 'TIER_C'
  language_mode TEXT NOT NULL DEFAULT 'BILINGUAL', -- 'ID_ONLY' | 'EN_ONLY' | 'BILINGUAL' (Default: ID+Belajar EN)
  ui_locale TEXT NOT NULL DEFAULT 'id-ID',         -- 'id-ID' (default) | 'en-US'
  daily_limit_minutes INTEGER DEFAULT 30,
  created_at TEXT NOT NULL, updated_at TEXT NOT NULL
);

CREATE TABLE child_character_names (
  child_id TEXT NOT NULL,
  character_id TEXT NOT NULL CHECK (character_id IN ('CHAR_MC_BOY_01','CHAR_MC_BOY_02','CHAR_MC_GIRL_01','CHAR_MC_GIRL_02')),
  display_name TEXT NOT NULL DEFAULT '',           -- 0..16 char tervalidasi; kosong = fallback rantai
  used_suggestion INTEGER NOT NULL DEFAULT 0,      -- 1 jika orang tua memilih saran (Daru/Danis/Kinasih/Shafia)
  updated_at TEXT NOT NULL,
  PRIMARY KEY (child_id, character_id)
);

CREATE TABLE skill_mastery (
  child_id TEXT NOT NULL, skill_id TEXT NOT NULL,
  locale TEXT NOT NULL DEFAULT 'UNIVERSAL', -- 'id-ID' | 'en-US' | 'BILINGUAL' | 'UNIVERSAL'
  mastery_score REAL NOT NULL DEFAULT 0.0,
  status TEXT NOT NULL DEFAULT 'UNSEEN', -- UNSEEN|INTRODUCED|PRACTICING|MASTERED|NEEDS_REVIEW
  no_hint_streak INTEGER DEFAULT 0,
  distinct_days_mastered INTEGER DEFAULT 0,
  leitner_box INTEGER DEFAULT 0,
  last_practiced_at TEXT, next_review_at TEXT,
  PRIMARY KEY (child_id, skill_id, locale)
);

CREATE TABLE learning_sessions (
  session_id TEXT PRIMARY KEY, child_id TEXT NOT NULL,
  world_id TEXT NOT NULL, started_at TEXT NOT NULL, duration_sec INTEGER DEFAULT 0
);

CREATE TABLE attempt_logs (
  attempt_id TEXT PRIMARY KEY, session_id TEXT NOT NULL,
  child_id TEXT NOT NULL, skill_id TEXT NOT NULL, item_id TEXT NOT NULL,
  is_correct INTEGER NOT NULL, hint_level INTEGER DEFAULT 0,
  locale TEXT NOT NULL DEFAULT 'id-ID', language_mode TEXT NOT NULL DEFAULT 'BILINGUAL',
  response_ms INTEGER, created_at TEXT NOT NULL
);

CREATE TABLE collectibles (
  child_id TEXT NOT NULL, collectible_id TEXT NOT NULL,
  world_id TEXT NOT NULL, unlocked_at TEXT NOT NULL,
  PRIMARY KEY (child_id, collectible_id)
);

CREATE TABLE daily_missions (
  child_id TEXT NOT NULL, mission_date TEXT NOT NULL, mission_id TEXT NOT NULL,
  progress INTEGER DEFAULT 0, target INTEGER NOT NULL, completed INTEGER DEFAULT 0,
  PRIMARY KEY (child_id, mission_date, mission_id)
);

CREATE TABLE app_settings (
  setting_key TEXT PRIMARY KEY, setting_value TEXT NOT NULL
);
```

---

## 6. Sinkronisasi Opsional Supabase (Phase 4+, Di Balik Parent Gate)

- **Minimisasi PII:** Hanya mengunggah `parent_id` (Supabase Auth UUID orang tua), `child_id` pseudonim, `avatar_key` (`CHAR_MC_BOY_01`..`CHAR_MC_GIRL_02`), konfigurasi nama karakter kustom (`child_character_names` — maksimal 16 karakter dengan imbauan *nickname* non-PII di balik Parent Gate), progres `skill_mastery`, dan `collectibles`. **Dilarang** mengunggah tanggal lahir lengkap, nama lengkap asli, lokasi, foto, atau rekaman suara anak.
- **Row-Level Security (RLS):** Setiap tabel PostgreSQL wajib mengaktifkan kebijakan `auth.uid() = parent_id` secara ketat.
- **Resolusi Konflik:** Menggunakan strategi deterministik *per-entitas*: untuk `skill_mastery`, pilih skor `max(local, remote)` dengan penggabungan *timestamp* terbaru agar progres anak tidak pernah hilang akibat bermain offline di dua perangkat; untuk `child_character_names`, gunakan *Last-Write-Wins* berdasarkan `updated_at` UTC tanpa pernah mengubah `character_id`.

---

## 7. Pipeline Aset, Audio, Lokalisasi & Target Performa

- **Pipeline 3D (Blender -> Unity):** Pemodelan & UV di Blender (skala 1 unit = 1 meter, Y-Up saat ekspor FBX/GLB, transform ter-*apply*), tekstur *atlas* ramah mobile, baking AO/lightmap dapat dieksekusi di **Colab Ultra**, lalu impor ke Unity dengan kompresi **ASTC 6x6 / 8x8** untuk Android.
- **Pipeline Audio & Lokalisasi Terpusat:** Master WAV 48 kHz 16-bit diproses batch lewat `FFmpeg 9.0.2` (normalisasi `-16 LUFS`, konversi `.ogg`/`.mp3`). Seluruh teks, audio, dan subtitle dikelola di `Localization/{id-ID,en-US}/{UI,Instructions,Stories,LearningContent}.json` (**dilarang hardcode di C#**) dengan **suara native terpisah** (`id-ID` vs `en-US`) — lihat [07_BILINGUAL_LANGUAGE_ARCHITECTURE.md](./07_BILINGUAL_LANGUAGE_ARCHITECTURE.md) & [11_AUDIO_AND_VOICE_DIRECTION.md](./11_AUDIO_AND_VOICE_DIRECTION.md). **2 Profil VO Universal Offline & Dynamic Name Binding:** `CHAR_MC_BOY_01`/`02` memakai profil suara `VOICE_HERO_BOY`, sedangkan `CHAR_MC_GIRL_01`/`02` memakai `VOICE_HERO_GIRL`; audio tidak menyebut nama karakter secara hardcoded dan tidak memanggil live online TTS, sementara teks UI/subtitle menyuntikkan `{active_char_name}` dan `{char_mc_boy_01_name}`..`{char_mc_girl_02_name}` via `CharacterDisplayNameResolver` (saran opsional *Daru/Danis/Kinasih/Shafia* -> `"Sahabat"`/`"Friend"`).
- **Budget Performa Android Target (Mid-Range, RAM 4 GB, 1080p):**
  - Target FPS: **>= 30 FPS stabil** (60 FPS pada scene hub ringan); *frame time* <= 33 ms.
  - Alokasi Memori Runtime: **<= 900 MB total PSS** agar aman dari *Out-Of-Memory kill* pada perangkat RAM 3–4 GB.
  - Ukuran AAB Dasar: **<= 150 MB** + paket dunia Addressables offline **<= 60–90 MB/dunia**.
- **Pengujian & Keamanan Build:**
  - *Unit Test:* EditMode C# untuk seluruh rumus *Adaptive Learning Engine* & migrasi SQLite.
  - *Smoke & Visual Test:* PlayMode test + build Android otomatis di GitHub Actions -> pasang via `adb` ke MuMuPlayer / HP fisik -> verifikasi *screencap* & log bebas exception.
  - *Telemetry:* **Nol SDK iklan/pelacak perilaku anak**; crash log anonim opsional tanpa PII diizinkan hanya jika mematuhi *Google Play Families Policy*.
  - *Keystore:* File Android `.keystore` disimpan **di luar repositori Git**, dengan cadangan terenkripsi ganda di lokasi terpisah (serta GitHub Secrets untuk penandatanganan CI rilis).

---

## 8. Asumsi Terbuka untuk Gate 1

1. Pilihan paket Addressables vs *Play Asset Delivery* akan divalidasi pada Phase 4 berdasarkan ukuran akhir aset 6 dunia.
2. Pada Phase 3 (Vertical Slice), seluruh fitur berjalan 100% lokal (SQLite) tanpa mengharuskan koneksi Supabase aktif terlebih dahulu.
