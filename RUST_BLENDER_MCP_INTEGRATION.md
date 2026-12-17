# EIRANIA — RUST BLENDER MCP INTEGRATION GUIDE
## Jalur Kontrol AI Agent -> Blender 4.5.10 LTS (Policy `guarded`)

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M3-MCP-DOC01` |
| **Status** | `DONE — VERIFIED (UNCOMMITTED EXPERIMENT)` |
| **Assigned Agent** | 3D Artist + Product Architect + QA Engineer |
| **Tanggal** | 2026-12-17 |
| **Input** | `https://github.com/EL4CTEO/rust-blender-mcp` (`v0.5.7`), [PHASE_3_M3_EXECUTION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_3_M3_EXECUTION_PLAN.md), [eirania-agent-team.md](file:///c:/Users/REZA/Documents/Eirania/.agents/rules/eirania-agent-team.md) |
| **Output** | Panduan instalasi, konfigurasi AGY, kebijakan keamanan `guarded`, daftar tool, & fallback `bpy` ini |
| **Logs** | Instalasi `v0.5.7` via GitHub Release (SHA-256 terverifikasi), `doctor` exit `0`, uji 14/14 PASS |
| **Checkpoints** | CP-1 Audit source & SHA-256; CP-2 Instalasi ekstensi Blender 4.5; CP-3 Registrasi `mcp_config.json`; CP-4 Verifikasi 14 kapabilitas & fallback `bpy` |
| **Validation Results** | `PASS` (14/14 kapabilitas MCP aktif, `0` port TCP terbuka, `guarded` memblokir `subprocess`/`open`/`os.environ`) |

---

## 1. Ringkasan & Peran dalam Arsitektur EIRANIA
**Rust Blender MCP (`v0.5.7`, lisensi `Apache-2.0`)** adalah jalur kontrol utama bagi AGY untuk melakukan modeling interaktif, inspeksi geometri, render diagnostik 8 sudut, transaksi batch atomik, dan ekspor FBX/GLB langsung ke **Blender `4.5.10 LTS`**.

Prinsip arsitektur yang tetap dijaga:
- **Blender `4.5.10 LTS`** adalah alat produksi aset *offline*, **bukan** *runtime dependency* Unity/Android.
- **Python `bpy` headless** tetap dipertahankan sebagai **fallback resmi** dan jalur utama untuk batch deterministik di **CI** maupun **Google Colab Ultra** ([COLAB_INTEGRATION_PLAN.md](file:///c:/Users/REZA/Documents/Eirania/docs/03-architecture/COLAB_INTEGRATION_PLAN.md)).
- Tidak ada skrip Blender M3 Track A yang dihapus atau ditimpa ([validate_eirania_rig.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/validate_eirania_rig.py), [export_eirania_fbx.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/export_eirania_fbx.py), [create_dummy_rig_fbx.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/create_dummy_rig_fbx.py)).

```mermaid
flowchart LR
    AGY["AGY / Python Runner"] -->|"stdio JSON-RPC (MCP)"| SRV["rust-blender-mcp.exe v0.5.7 (--exec guarded)"]
    SRV -->|"Windows Named Pipe + MessagePack (0 TCP)"| BR["bmcp_bridge.pyd (PyO3 abi3-py311)"]
    BR -->|"In-process guard.rs AST + runtime hook"| BL["Blender 4.5.10 LTS (headless / GUI)"]
    BL -->|"save_as"| BLEND["art-source/**/*.blend (Git LFS)"]
    BL -->|"export preset=unity + verify_reimport"| FBX["unity-project/Assets/_Eirania/Art/**/*.fbx"]
    FBX -->|"AssetPostprocessor + EiraniaAssetValidator"| UNI["Unity 6000.3.30f1 (URP Mobile)"]
```

---

## 2. Spesifikasi Instalasi & Verifikasi Integritas

| Komponen | Lokasi / Versi | Verifikasi Integritas |
|---|---|---|
| **Server Binary** | `C:\Users\REZA\AppData\Local\rust-blender-mcp\bin\rust-blender-mcp.exe` (`12.297.216 B`) | Diunduh dari GitHub Release `v0.5.7` (npm hanya `0.5.5`) |
| **Bridge Library** | `C:\Users\REZA\AppData\Local\rust-blender-mcp\bin\bmcp_bridge.dll` (`8.407.040 B`) | SHA-256 `8dc4bd4fcd042643af66e8e95b76f213fe3cfc8c289f692c26e7e013afe1b3bb` (cocok `bridge.sha256` & `SHA256SUMS`) |
| **Arsip Release ZIP** | `rust-blender-mcp-x86_64-pc-windows-msvc.zip` (`v0.5.7`, 2026-12-14) | SHA-256 `d854de33200818319916c5eb261a1e31003dbab645e9c876fdfdad4e71d625ab` |
| **Blender Extension** | `C:\Users\REZA\AppData\Roaming\Blender Foundation\Blender\4.5\extensions\user_default\rust_blender_mcp\` | Berisi `blender_manifest.toml`, `bmcp_bridge.pyd`, `__init__.py` |
| **Blender Host** | `C:\Program Files\Blender Foundation\Blender 4.5\blender.exe` | `4.5.10 LTS` (Python `3.11.11`, `blender_version_min = 4.2.0`) |
| **Doctor Check** | `rust-blender-mcp doctor --blender "..."` | Exit `0` (`Everything looks good.`, `exec policy: Guarded`) |

> **Catatan Instalasi (Quirk Minor):** Menjalankan `rust-blender-mcp install` pada run kedua mengembalikan exit code `1` tanpa pesan stderr, tetapi direktori ekstensi beserta `bmcp_bridge.pyd` (`8.407.040 B`) terpasang utuh, `doctor` mengembalikan exit `0`, dan seluruh 14 uji koneksi live berhasil `PASS`.

---

## 3. Konfigurasi AGY MCP Server
Server didaftarkan pada konfigurasi MCP AGY lokal:
`C:\Users\REZA\.gemini\config\mcp_config.json`

```json
{
  "mcpServers": {
    "blender": {
      "command": "C:\\Users\\REZA\\AppData\\Local\\rust-blender-mcp\\bin\\rust-blender-mcp.exe",
      "args": [
        "--exec",
        "guarded",
        "--blender",
        "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe"
      ],
      "env": {
        "BMCP_EXEC": "guarded"
      }
    }
  }
}
```

> **Catatan Aktivasi Sesi:** AGY memuat ulang daftar MCP *lazy-loaded* pada sesi baru atau setelah reload menu **Additional Options (...) -> MCP Servers**. Untuk skrip otomatisasi atau eksekusi CLI deterministik, skrip Python seperti [build_magical_tree_mcp.py](file:///c:/Users/REZA/Documents/Eirania/tools/blender/build_magical_tree_mcp.py) berkomunikasi langsung ke `rust-blender-mcp.exe` melalui stdio JSON-RPC `2024-11-05`.

---

## 4. Kebijakan Keamanan (`guarded` & Nol Port TCP)
1. **Execution Policy Wajib `guarded`:** Diterapkan ganda via argumen CLI `--exec guarded` dan variabel lingkungan `BMCP_EXEC=guarded`. Mode `full` **dilarang** diaktifkan tanpa alasan teknis jelas dan persetujuan eksplisit user.
2. **Mekanisme `guard.rs`:** Memeriksa kode Python dua lapis (AST statis + *runtime builtins/import hook*). Mengizinkan modul matematika/3D (`bpy`, `bmesh`, `mathutils`, `numpy`, `math`, `json`) serta *stub* `os`/`os.path` khusus manipulasi string. Memblokir `subprocess`, `open`, `eval`, `exec`, `sys`, `socket`, `ctypes`, `pathlib`, `shutil`, `pickle`, `bpy.ops.script/console/preferences/extensions/text`, `url_open`, `addon_install`, `save_mainfile`, dan seluruh *dunder* selain 8 yang aman.
3. **Batasan Jujur (`guard.rs:3-4`):** Penulis repo menegaskan *guarded* **"bukan sandbox terhadap penyerang gigih"**. Selain itu, *typed tools* seperti `file` (`save_as`/`export`) dan `render` tetap dapat menulis file ke disk sesuai desain (`permissions.files` pada `blender_manifest.toml`). Oleh karena itu, jangan menjalankan prompt/kode Python tidak tepercaya.
4. **Nol Port TCP Publik:** Transport default adalah *Windows named pipe* (`interprocess` + MessagePack). Verifikasi `netstat -ano -p TCP` membuktikan **`0` port LISTENING** pada proses Blender headless. Variabel `BMCP_TCP_LISTEN` **tidak** disetel. Jika koneksi jarak jauh diperlukan di masa depan, wajib ikat ke `127.0.0.1` dan terowongan SSH (*SSH tunnel*) karena token handshake TCP dikirim tanpa TLS.
5. **Nol Token di Repository:** Tidak ada API key, token Google, atau token TCP yang disimpan di `c:\Users\REZA\Documents\Eirania`.

---

## 5. Daftar 21 Tool MCP & Konvensi Penting
Konvensi wajib yang diverifikasi dari skema JSON `v0.5.7`:
- **`session`:** `list`, `use`, `launch` (`headless: true`), `close`. Output `list` berupa **teks polos** (`* pid <N> | Blender 4.5.10 LTS | ...`), bukan JSON — parse PID dengan regex `pid\s+(\d+)`. Selalu panggil `session close` sebelum mematikan proses agar file *instance* bersih.
- **`file`:** `new` (`discard_changes: true` — **catatan:** memuat ulang *startup scene* default beserta `Cube`, `Camera`, `Light`, jadi selalu hapus objek awal sebelum modeling!), `open`, `save_as`, `export` (`preset: "unity"`, `objects: [...]`, `verify_reimport: true`).
- **`batch`:** Setiap elemen `steps` wajib memakai kunci **`"op"`** (bukan `"tool"`) dan `"args"`. Setel `atomic: true` agar kegagalan di tengah otomatis di-*rollback* ke revisi sebelumnya dalam 1 langkah undo.
- **`object`:** `create` (gunakan `ico_sphere`, `uv_sphere`, `cylinder`, `cube`, dll.), `transform`, `apply`, `join`, `rename`, `delete`.
- **`material`:** `set` (`base_color` memakai **linear RGB**, bukan sRGB!), `assign` (`objects: [...]`).
- **`modifier` / `mesh_edit` / `uv`:** `modifier` (`add`, `apply`, `list`), `mesh_edit` (`delete_loose`, `normals`, `shade_smooth`, `shade_auto`, `triangulate`, `decimate`, `bevel`, dll.), `uv` (`smart`, `unwrap`, `cube`, `audit`).
- **`inspect` / `measure`:** `inspect` (`action: "mesh"`, `object: "..."`), `measure` (`bounds`, `check` dengan `profile: "game"` dan `max_tris`).
- **`stage` / `look` / `render`:** `stage` (kamera, lampu `studio`/`sun`/`none`, `world`, `ground`), `look` (`view: "angles"` mendukung 8 sudut `front, back, left, right, top, bottom, iso, iso_back` serta shading `material`, `wireframe`, `face_orientation` — **bekerja di mode headless**! Setel `labels: false` agar banner nama objek tidak menutupi tengah model), `render` (`configure`, `run`).
- **`undo`:** `steps: N`, `redo: bool`.
- Lainnya: `scene`, `set`, `nodes`, `animate`, `bake`, `assets`.

---

## 6. Fallback Resmi Python `bpy` & Aturan Pemakaian
Jika Rust Blender MCP tidak tersedia (misalnya di Google Colab Ultra, GitHub Actions CI, atau jika proses MCP *crash*), jalankan Blender headless secara langsung:

| Skenario | Jalur Utama | Perintah / Skrip |
|---|---|---|
| Pemodelan interaktif, iterasi cepat, QA visual AI | **Rust Blender MCP (`guarded`)** | `.venv/Scripts/python.exe tools/blender/build_magical_tree_mcp.py` |
| Validasi rig karakter shared 37 bone (CI/lokal) | **Python `bpy` headless** | `blender --background <file.blend> --python tools/blender/validate_eirania_rig.py -- --contract ...` |
| Ekspor FBX rig tervalidasi | **Python `bpy` headless** | `blender --background <file.blend> --python tools/blender/export_eirania_fbx.py -- --contract ... --out ...` |
| Fallback build prop pohon (tanpa MCP) | **Python `bpy` headless** | `blender --background --factory-startup --python tools/blender/build_magical_tree_bpy.py -- --fbx ... --blend ...` |
| Batch turntable & polycount di Colab GPU | **Google Colab Ultra (`bpy`)** | [p3_m3_turntable_and_polycount_audit.ipynb](file:///c:/Users/REZA/Documents/Eirania/colab/notebooks/p3_m3_turntable_and_polycount_audit.ipynb) |

**Aturan Eskalasi Fallback:** Jika `session launch` atau `batch` gagal 2 kali berturut-turut, catat pesan error, hentikan proses Blender yatim via `session close`, lalu alihkan pekerjaan ekspor/validasi ke skrip `bpy` headless tanpa menghapus file `.blend` terakhir.
