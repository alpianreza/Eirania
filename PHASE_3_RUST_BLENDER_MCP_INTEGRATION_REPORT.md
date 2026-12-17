# EIRANIA — PHASE 3 RUST BLENDER MCP INTEGRATION REPORT
## Audit Repository, Verifikasi 14 Kapabilitas, Benchmark vs `bpy`, & Rekomendasi

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-MCP-DOC02` |
| **Status** | `APPROVED PERMANENT (GUARDED) — AWAITING COMMIT APPROVAL` |
| **Assigned Agent** | AGY Director + 3D Artist + QA Engineer |
| **Tanggal** | 2026-12-17 |
| **Input** | `https://github.com/EL4CTEO/rust-blender-mcp` (`v0.5.7`), [RUST_BLENDER_MCP_INTEGRATION.md](file:///c:/Users/REZA/Documents/Eirania/RUST_BLENDER_MCP_INTEGRATION.md), [build_magical_tree_mcp.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/build_magical_tree_mcp.py), [build_magical_tree_bpy.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/build_magical_tree_bpy.py) |
| **Output** | Laporan audit kode, keamanan, 14 uji live, benchmark terukur, keterbatasan, risiko, & rekomendasi permanen |
| **Logs** | `smoke_results.json` (14/14 PASS), `mcp_bench.json`, `bpy_bench.json`, `git push` M3 Track A `862d691` |
| **Checkpoints** | CP-1 Push M3 Track A bersih (`862d691`); CP-2 Audit source & instalasi `v0.5.7`; CP-3 14/14 uji live; CP-4 Benchmark apples-to-apples |
| **Validation Results** | `PASS` (14/14 uji live MCP, `0` port TCP, `guarded` aktif, SHA-256 cocok; belum di-commit sesuai instruksi) |

---

## 1. Finalisasi M3 Track A (Commit Terpisah)
Sebelum memulai eksperimen Rust Blender MCP, seluruh **53 file** M3 Track A telah diperiksa (`SECRET_HITS=0`, `BAD_OR_MCP_FILES=0`), di-commit, dan di-push ke `origin/main`:
- **Commit SHA:** `862d6910a94071bc95fd64199c0238da419b5a4b`
- **Commit Message:** `feat(phase3): complete M3 shared character rig and asset pipeline foundation`
- **Statistik:** `53 files changed, 5437 insertions(+), 7 deletions(-)` | Total file terlacak: `335` | `origin/main == HEAD` | Working tree bersih sebelum eksperimen.
- **Isolasi:** **Nol** file eksperimen Rust Blender MCP masuk ke commit `862d691`.

---

## 2. Audit Repository `EL4CTEO/rust-blender-mcp` (`v0.5.7`)

| Aspek Audit | Temuan Aktual | Status |
|---|---|:-:|
| **Lisensi** | `Apache-2.0` (aman untuk game komersial & distribusi) | `PASS` |
| **Rilis & Integritas** | npm `@el4cteo/rust-blender-mcp` hanya sampai `0.5.5`; GitHub Release menyediakan **`v0.5.7`** (2026-12-14) dengan `SHA256SUMS`. Diunduh langsung dari GitHub Release; ZIP SHA-256 `d854de33...25ab` & `bmcp_bridge.dll` SHA-256 `8dc4bd4f...b3bb` cocok dengan `crates/server/src/bridge.sha256` | `PASS` |
| **Dependensi Utama** | `rmcp 3.12` (stdio MCP), `tokio`, `interprocess`, `rmp-serde` (MessagePack), `sha2`, `ureq` (rustls, dipakai unduh bridge & aset opsional Poly Haven/Sketchfab/Poly Pizza), `pyo3 0.30` (`abi3-py311`) | `PASS` |
| **Kebutuhan Rust / Node** | Binary pre-built tidak butuh compile Rust atau Node.js saat runtime (host memiliki `rustc 1.100.1`, `node v24.14.0`, `.venv` Python `3.11.9`) | `PASS` |
| **Kompatibilitas Blender** | `blender_manifest.toml` menetapkan `blender_version_min = "4.2.0"` & `abi3-py311`; cocok penuh dengan **Blender `4.5.10 LTS`** (Python `3.11.11`) | `PASS` |
| **Mekanisme Transport** | Default *Windows named pipe* (`interprocess` + MessagePack). **Nol port TCP terbuka.** TCP opsional hanya jika `BMCP_TCP_LISTEN` disetel (handshake token tanpa TLS, timeout 10s hello / 30s write, `MAX_HANDSHAKES=32`) | `PASS` |
| **Keamanan `guard.rs`** | Dual AST statis + runtime import/builtins hook. Memblokir `subprocess`, `open`, `eval`, `exec`, `sys`, `socket`, `ctypes`, `pathlib`, `shutil`, `pickle`, `bpy.ops.{script,console,preferences,extensions,text}`, `url_open`, `addon_install`, `save_mainfile`. Penulis mencatat secara eksplisit di `guard.rs:3-4`: *bukan sandbox penuh terhadap penyerang gigih* | `PASS` *(dengan catatan)* |
| **Biaya** | Gratis (`0 USD`), open-source lokal | `PASS` |

---

## 3. Hasil Pengujian Live 14 Kapabilitas (Blender `4.5.10 LTS` Headless)

Seluruh pengujian dijalankan dengan `rust-blender-mcp.exe --exec guarded --blender "C:\Program Files\Blender Foundation\Blender 4.5\blender.exe"` (tanpa TCP):

| # | Pengujian | Hasil Aktual Terukur | Status |
| :-: |---|---|:-:|
| 1 | MCP Connection (stdio JSON-RPC) | `startup_ms = 34,9 ms`, `21` tool ditemukan (`server 0.5.7`) | `PASS` |
| 2 | Blender Discovery & Launch | `launch = 709 ms`, headless `pid 20764`, `bridge 0.5.7`, `capabilities: batch, revisions` | `PASS` |
| 3 | Security: Nol Port TCP | `netstat -ano -p TCP` -> `0` port `LISTENING` untuk `pid 20764` | `PASS` |
| 4 | Scene Inspection | `scene = 2,1 ms` (`536` chars) | `PASS` |
| 5 | Object Creation & Transform | `create = 4,5 ms`, `transform = 2,4 ms` | `PASS` |
| 6 | Material Creation & Assign | `set = 3,2 ms`, `assign = 2,4 ms` | `PASS` |
| 7 | Modifier Operation | `BEVEL add = 3,6 ms` | `PASS` |
| 8 | UV Operation | `smart UV = 6,8 ms` | `PASS` |
| 9 | Mesh Inspection & Measure | `inspect = 1,2 ms`, `bounds = 1,1 ms`, `check(game) = 1,6 ms` | `PASS` |
| 10 | Security: Policy `guarded` | `1+41 -> 42` (`2,3 ms`); `import subprocess` **BLOCKED**; `open('C:/Windows/win.ini')` **BLOCKED**; `os.environ` **tidak terekspos** | `PASS` |
| 11 | Batch Transaction & Rollback | `5` `ico_sphere` atomik `16,9 ms`; batch gagal sengaja (`delete NON_EXISTENT`) **di-rollback penuh** (`fail_rolled_back=True`) | `PASS` |
| 12 | Undo / Rollback | `undo(steps=1) = 6,6 ms`, seluruh 5 objek batch terhapus dalam 1 langkah | `PASS` |
| 13 | Stage, `look`, & Render | `stage=True`, `look` headless menghasilkan `1` gambar (`29.081 B`), Cycles CPU 4 samples `256x256` selesai `1.659 ms` (`58.557 B`) | `PASS` |
| 14 | Export FBX & GLB | `fbx` preset `unity` = `16.828 B` (`659 ms`); `glb` = `8.752 B` (`375 ms`) | `PASS` |
| 15 | AGY Config Registration | Ditulis ke `C:\Users\REZA\.gemini\config\mcp_config.json`; pemuatan *lazy MCP* oleh host AGY berlaku setelah reload/sesi baru | `PARTIAL` *(aktif di sesi berikut; sudah diuji live via stdio JSON-RPC)* |
| 16 | Unity Import & Regression | `EiraniaAssetValidator.ValidatePropAsset` `PASS` (`3.664 tris, 3 mats, 3,750 m, pivot Y=0,000 m`); EditMode **`12/12 PASS`** (`0,543 s`); PlayMode **`8/8 PASS`** (`22,201 s`); `0 error CS`, `0 warning CS` | `PASS` |

---

## 4. Benchmark: Rust Blender MCP `v0.5.7` vs Pure Python `bpy`
Pengujian *apples-to-apples* dilakukan pada mesin yang sama (`i7-3770`, `15,95 GB RAM`, Windows 11, Blender `4.5.10 LTS`) menggunakan geometri **identik** `PROP_W01_MAGICAL_TREE_TEST` (**`1.898 verts, 4.184 edges, 2.352 faces, 3.664 tris, 3 materials`**).

| Skenario Uji | Rust Blender MCP `v0.5.7` (`guarded`) | Pure Python `bpy` (`--background`) | Rasio / Catatan Jujur |
|---|---:|---:|---|
| **Warm Mesh Build** *(di dalam Blender aktif)* | **`282,43 ms`** *(12 ops, 5 batch)* | `514,13 ms` | MCP **1,82x lebih cepat** (batch Rust mengurangi *overhead* depsgraph/seleksi berulang `bpy.ops`) |
| **Save `.blend` + Export `.fbx`** | `769,27 ms` *(4,67 + 764,60, **termasuk `verify_reimport`**)* | **`686,67 ms`** *(tanpa `verify_reimport`)* | `bpy` sedikit lebih cepat `1,12x` karena MCP melakukan re-import scratch untuk verifikasi |
| **Cold Single-Shot** *(start + build + save + fbx)* | `1.794,18 ms` *(32,43 + 710,05 + 282,43 + 769,27; total `+ GLB` = `2.273,11 ms`)* | `2.142,06 ms` *(rata-rata 2 run: `2.183,41` & `2.100,71`)* | MCP **1,19x lebih cepat** (dengan `verify_reimport`); hampir imbang untuk 1 kali jalan dingin |
| **10x Query Iteratif (`bounds`) — Sesi Persisten vs Subprocess Dingin** | **`9,47 ms`** *(`0,95 ms/call`)* | `8.671,49 ms` *(`867,15 ms/call`, min `783,16`, max `1.027,74`)* | MCP **915x lebih cepat** (atau **12,05x** bila termasuk 1x `710,05 ms` launch awal!) |
| **10x Query Iteratif — `scene` / `inspect`** | `scene`: `21,09 ms` (`2,11 ms/call`); `inspect`: `26,38 ms` (`2,64 ms/call`) | *(setara ~8,7 detik jika subprocess dingin)* | Sangat dominan untuk agen AI yang bolak-balik memeriksa & merevisi |
| **10x Query In-Process** *(di dalam 1 skrip Python)* | `9,47 ms` *(IPC + JSON-RPC + MessagePack)* | **`0,0564 ms`** *(`0,0056 ms/call`)* | `bpy` in-process **168x lebih cepat** untuk *tight loop* internal tanpa IPC |
| **Batch 10 Primitif + Undo 1 Langkah** | `26,92 ms` + `7,84 ms` = `34,76 ms` | *(tidak ada undo atomik lintas-call)* | Keunggulan fitur & keamanan iterasi |
| **Ukuran File Output** | `.fbx`: `124.508 B` / `.blend`: `713.171 B` | `.fbx`: `101.740 B` / `.blend`: `655.021 B` | Geometri identik (`3.664 tris`); selisih kecil dari opsi preset FBX Unity & kompresi/metadata |

**Evaluasi Klaim "30x Lebih Cepat" Pembuat Repo:** Klaim tersebut **bukan** berarti MCP mengalahkan *tight loop* `bpy` in-process (yang tetap unggul karena nol IPC). Namun dalam **alur kerja agen AI iteratif multi-langkah** (30+ *call* buat -> cek -> ubah -> render -> undo), mempertahankan satu proses Blender persisten via named pipe + MessagePack + Rust bridge memang memberi percepatan **`~12x` pada 10 query** hingga **`~35x+` pada 30+ query** dibanding memanggil subprocess `blender --background` berulang, ditambah proteksi batch atomik dan *rollback*.

---

## 5. Keterbatasan & Risiko yang Ditemukan
1. **`rust-blender-mcp install` exit code `1` tanpa stderr:** Terjadi pada run kedua instalasi, meski ekstensi & `bmcp_bridge.pyd` terpasang benar dan `doctor` mengembalikan exit `0`. Mitigasi: selalu verifikasi dengan `rust-blender-mcp doctor` dan uji `session launch`.
2. **`file new` tidak mengosongkan *startup scene*:** `Cube`, `Camera`, dan `Light` bawaan tetap ada (tertangkap saat inspeksi visual render pertama `PROP_W01_MAGICAL_TREE_TEST`). Mitigasi: selalu jalankan pembersihan objek awal setelah `file new`.
3. **`uv method="pack"` gagal di mode headless (`{'CANCELLED'}`):** Terdeteksi saat batch v2 (batch otomatis di-*rollback* aman). Mitigasi: gunakan `uv method="smart"` (sudah memetakan & menata UV dalam `[0..1]`; cakupan `48,059%` dengan `angle_limit=72, margin=0.008`).
4. **File *instance* basi jika Blender di-`taskkill`:** Jika Blender dihentikan paksa tanpa `session close`, `session list` masih menampilkan PID lama hingga dibersihkan. Mitigasi: selalu panggil `session close` di blok `finally` dan beri jeda singkat sebelum fallback `taskkill`.
5. **npm tertinggal (`0.5.5` vs `0.5.7`):** Selalu periksa GitHub Releases + `SHA256SUMS` saat memperbarui versi.
6. **Batasan `guard.rs`:** Tidak setara sandbox OS; jangan pernah hubungkan ke prompt tidak tepercaya atau aktifkan `--exec full` / TCP publik.

---

## 6. Rekomendasi: Layak Menjadi Tool Permanen EIRANIA?
**YA — DIREKOMENDASIKAN sebagai tool permanen dengan pola HIBRIDA:**
1. **Rust Blender MCP `v0.5.7` (`guarded`) -> Jalur UTAMA** untuk pemodelan interaktif oleh agen AI, eksperimen *prop/environment*, perbaikan cepat, *rollback* batch atomik, dan inspeksi visual diagnostik 8 sudut / wireframe / face orientation secara lokal.
2. **Python `bpy` headless (`tools/blender/*.py`) -> Tetap PERTAHANKAN** sebagai fallback resmi, validator CI (`validate_eirania_rig.py`), ekspor rig deterministik (`export_eirania_fbx.py`), dan batch GPU di **Google Colab Ultra**.

**Alasan Utama:** Terbukti 14/14 lulus uji live, `0` port TCP, `guarded` aktif, lisensi `Apache-2.0` (`0 USD`), terintegrasi mulus dengan Blender `4.5.10 LTS` dan Unity `6000.3.30f1`, serta memangkas latensi iterasi agen AI dari ratusan milidetik per langkah menjadi **< 3 ms per query** dengan *atomic rollback* dan *built-in headless `look`*.
