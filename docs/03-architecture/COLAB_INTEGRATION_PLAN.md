# EIRANIA — GOOGLE COLAB ULTRA & DRIVE INTEGRATION PLAN

| Field | Detail |
| :--- | :--- |
| **Task ID** | `EIR-P0.5-002` |
| **Status** | `DRAFT — READY FOR REVIEW` |
| **Assigned Agent** | `Colab Engineer` |
| **Tanggal** | 17 Desember 2026 (UTC+7) |
| **Input** | Master Project Initialization (Bagian 13, 15, 18) & audit lingkungan host |
| **Output** | `c:\Users\REZA\Documents\Eirania\docs\03-architecture\COLAB_INTEGRATION_PLAN.md` |
| **Logs** | `C:\Users\REZA\.gemini\antigravity\brain\85170fb4-a583-4402-8aba-0f2bd7cb4721\.system_generated\` |
| **Checkpoints** | `CP-1` Audit CLI/Package/Env (OK), `CP-2` Desain Bridge 8 Kapabilitas (OK), `CP-3` Resource & Security Governance (OK) |
| **Validation Results** | PASS — 7.988 bytes pra-finalisasi, 79 baris, < 32 KB, 0 kebocoran sensitif. |

**Dokumen Terkait:** [Audit Awal Rev 1.2](../../EIRANIA_STUDIO_INITIAL_AUDIT.md) | [Technical Architecture](../01-foundation/04_Technical_Architecture.md) | [Change & Decision Report](../../EIRANIA_CHANGE_AND_DECISION_REPORT.md)

---

## 1. Posisi Resmi Google Colab Ultra dalam Arsitektur EIRANIA

**Google Colab Ultra adalah bagian resmi arsitektur cloud & AI processing EIRANIA**, dipelihara permanen berdampingan dengan Unity 6 LTS dan Blender. Namun, Colab **bukan pengganti Unity Editor maupun lingkungan build final Android** (Unity Editor + final Android build tetap berjalan di workstation / CI GameCI).

### 10 Cakupan Beban Kerja Colab Ultra EIRANIA
1. *AI-assisted asset production* (konsep bantu, *depth/normal pass*, variasi props).
2. *Batch asset processing* (konversi massal, *atlas packing*).
3. *3D mesh processing* (decimation LOD, cek manifold/UV, Blender `bpy` headless + baking tekstur).
4. *Texture processing* (upscale, PBR roughness/AO bake, validasi resolusi mobile).
5. *AI animation experiments* (uji prototipe retargeting/pose referensi).
6. *Audio processing* (batch noise-gate, pemotongan klip, normalisasi loudness).
7. *Voice processing* (eksperimen/validasi prototipe TTS terpisah `id-ID` dan `en-US`).
8. *Dataset preparation* (bank kosakata, pasangan gambar-kata bilingual, JSON kurikulum).
9. *Educational content processing* (validasi skema & paritas kunci JSON `Localization/`).
10. *GPU-intensive experiments* (tugas berat yang terblokir di GPU lokal GT 610).

---

## 2. Hasil Audit Kesiapan Lingkungan Colab & Google Drive Saat Ini

Pemeriksaan *read-only* langsung pada host Windows menunjukkan:

| Komponen Diperiksa | Kondisi Terobservasi | Status | Kebutuhan Tindak Lanjut |
| :--- | :--- | :---: | :--- |
| **Google AI Ultra Subscription** | Aktif (dikonfirmasi user: ~1.000–2.000 CCU/bln, prioritas A100/H100/RTX Pro, background 24j, Google One 20–30 TB, kredit AI Studio/Cloud USD 40–100/bln) | `READY` (Akun) | Verifikasi aktivasi prepay billing min. USD 5 untuk penggunaan Gemini API. |
| **CLI Tools (`gcloud`, `gsutil`, `rclone`, `jupyter`, `papermill`, `gdown`, `colab`, `gh`)** | Seluruhnya tidak ditemukan di `PATH` | `MISSING` | Pilih bridge utama: plugin Marketplace `gdrive` + Python `.venv` (`nbformat`, `gdown`, `google-api-python-client`) + `gh` CLI. |
| **Google Drive Desktop (`G:\`)** | `G:\` = `False`; hanya folder `Chrome` di `C:\Program Files\Google` | `MISSING` | Tidak wajib Drive Desktop jika memakai plugin resmi `gdrive` / API; opsional dipasang user jika ingin mount lokal. |
| **Paket Python (3.11 & 3.14)** | `nbformat`, `papermill`, `jupyter`, `googleapiclient`, `gdown`, `pydrive2` = `False` *(3.11 hanya punya `requests`; 3.14 punya `requests`/`httpx`)* | `MISSING` | Pasang `tools/requirements.txt` ke `.venv` Python 3.11 setelah persetujuan user. |
| **Env Vars Google/Colab/Drive** | **0 credential Google/GCP di env OS**; OAuth2 dikelola aman oleh plugin `gdrive` | `READY` | Tidak ada secret terbuka di repo/env; `gdrive readonly` berjalan mulus. |
| **Marketplace Plugin AGY** | **`antigravity-plugins-official/plugin/gdrive` TERPASANG & TERKONEKSI** (`gdrive` CLI `cl/1015343799`, kuota `30720.0 GB` / 30 TB, terpakai `1.2 MB`, folder `Colab Notebooks` terbaca) | `READY` (Drive) | Tidak ada plugin khusus Colab; upload `.ipynb` via `gdrive mutate upload --mime-type "application/vnd.google.colaboratory"`. |

---

## 3. Arsitektur Integrasi AGY <-> Colab Ultra (8 Kapabilitas)

> **Realitas Teknis Transparan:** Google Colab standar (termasuk Pro/Ultra) tidak menyediakan API eksekusi *headless* publik gratis dari CLI lokal seperti Vertex/Colab Enterprise (yang berbiaya terpisah di GCP). Oleh karena itu, AGY menggunakan **Hybrid GitHub + Google Drive + Browser Bridge** yang stabil dan bebas *hack* rapuh:

| Kapabilitas AGY–Colab | Mekanisme Implementasi yang Sah & Andal | Status Saat Ini |
| :--- | :--- | :---: |
| **1. Membuat Notebook** | AGY menghasilkan `.ipynb` di `colab/notebooks/` via Python (`nbformat`) & dapat mengunggah langsung sebagai Colab native (`--mime-type "application/vnd.google.colaboratory"`). | `PARTIAL` (`gdrive` siap, tunggu `nbformat`) |
| **2. Menjalankan Notebook** | Jalur utama aman: user/browser subagent membuka notebook di Colab Ultra via GitHub/Drive dan menekan *Run All* (mendukung *background execution* 24j). *Alternatif opsional berbayar: Vertex AI / Colab Enterprise API via kredit GCP.* | `PARTIAL` (manual/browser trigger) |
| **3. Mengirim Parameter** | AGY menulis `colab/configs/<job_id>_params.json` lalu mem-push ke GitHub atau mengunggah via `gdrive mutate upload` (dengan izin user) ke `/Eirania_Colab/jobs/`. | `READY` (via `gdrive` CLI + izin) |
| **4. Memantau Status** | Sel notebook di Colab menulis progres ke `/Eirania_Colab/status/<job_id>.json` di Drive; AGY membaca via `gdrive readonly` (atau `schedule`). | `READY` (via `gdrive` CLI) |
| **5. Mengambil Hasil** | Output (`.fbx`, `.png`, `.wav`) disimpan ke `/Eirania_Colab/outputs/<job_id>/` di Drive, lalu diunduh AGY lewat `gdrive readonly download`. | `READY` (via `gdrive` CLI) |
| **6. Validasi Output** | AGY menjalankan skrip lokal Python 3.11 (cek SHA-256 checksum, ukuran file, jumlah poligon/resolusi, loudness FFmpeg, & inspeksi visual `read_file` gambar). | `PARTIAL` (`FFmpeg` & `read_file` siap) |
| **7. Simpan ke Google Drive** | Notebook me-mount `/content/drive/MyDrive/Eirania_Studio/` (kapasitas 20–30 TB Google One Ultra) sebagai penyimpanan persisten master aset. | `READY` (secara arsitektur Colab) |
| **8. Integrasi ke GitHub** | Notebook atau AGY lokal hanya menaruh kode, JSON kecil, dan pointer LFS ke GitHub — aset biner raksasa/mentah tetap di Google Drive agar tidak memboroskan kuota Git LFS. | `MISSING` (tunggu `gh` & remote repo) |

---

## 4. Manajemen Resource & Batasan Colab Ultra

| Dimensi Audit | Fakta & Kebijakan Operasional |
| :--- | :--- |
| **Compute Units (CCUs)** | Paket Ultra menyertakan ~1.000–2.000 CCU/bulan. Gunakan GPU tinggi (A100/H100) **hanya** untuk job berat; pakai runtime CPU/T4/L4 untuk skrip konversi ringan demi efisiensi CCU. |
| **Ketersediaan GPU** | **Tidak dijamin 100% tersedia setiap detik** bahkan di Ultra; notebook wajib menangani fallback perangkat (`torch.cuda.is_available()`) dengan pesan error jelas, bukan *silent fail*. |
| **Runtime & Sesi** | Disk `/content` bersifat **ephemeral** (hilang saat runtime reset). Seluruh hasil penting wajib langsung ditulis ke Drive sebelum sel selesai. |
| **Background Execution** | Ultra mendukung eksekusi latar hingga **24 jam** meski tab ditutup — ideal untuk baking tekstur massal atau batch rendering malam hari. |
| **Penyimpanan** | Google One **20–30 TB** (Ultra) memadai untuk arsip `.blend`, video turntable, dan WAV master; jaga struktur folder Drive bersih (`raw/`, `jobs/`, `outputs/`, `backups/`). |
| **Akses API & Auth** | **DILARANG** menyimpan token Google, file `credentials.json`, atau refresh token di dalam repository Git (`.gitignore` sudah memblokirnya). |
| **Efisiensi Biaya** | Maksimalkan CCU & kredit AI Studio/Cloud bulanan (USD 40–100/bln) sebelum menyewa GPU komersial eksternal; verifikasi terlebih dahulu di Google Cloud Billing apakah kredit bulanan mencakup Compute Engine VM bila sewaktu-waktu dibutuhkan. |
