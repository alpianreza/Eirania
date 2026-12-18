# EIRANIA — ANDROID DEVICE QA GUIDE (M5)
## Panduan Instalasi & Pengujian Perangkat Fisik Android ARM64

> **Status Pengujian Perangkat Fisik:** `NOT TESTED` — APK ARM64 telah berhasil dibangun (`0` error/warning), namun **belum diuji di perangkat Android fisik** karena tidak ada perangkat yang terhubung via `adb` maupun Android Emulator di workstation.

| Field | Value |
|---|---|
| **Task ID** | `EIR-P3-M5-QA-GUIDE` |
| **Status** | `READY FOR DEVICE TESTING` |
| **Assigned Agent** | QA Engineer + Unity Integration |
| **Tanggal** | 2026-12-18 |
| **Input** | `unity-project/Builds/Eirania_M5_ARM64.apk` (`com.eirania.studio.app`, `v0.2.0`, `arm64-v8a`, `targetSdkVersion=36`), [PHASE_3_FINAL_QA_REPORT.md](file:///c:/Users/REZA/Documents/Eirania/PHASE_3_FINAL_QA_REPORT.md) |
| **Output** | Panduan ini & script [install_and_logcat.ps1](file:///c:/Users/REZA/Documents/Eirania/tools/android/install_and_logcat.ps1) |
| **Logs** | Disimpan otomatis ke `eirania_android_logcat.txt` saat menjalankan helper script |
| **Checkpoints** | CP-1 Instalasi & launch; CP-2 Verifikasi visual 3 atlas URP; CP-3 Gameplay A–E & `Lenteru`; CP-4 Audio offline & mode pesawat; CP-5 Performa FPS/RAM |
| **Validation Results** | Build APK: `PASS` (`40,43 MB`, SHA-256 `20B0AD1E...A4DB`, `4/4` karakter 3D final V2 + `11` animasi + `102/102` VO native + UI Nunito + tekstur `1024px` + dunia `W01` `48×48 m`); Emulator **MuMu Player Android 15**: **`PASS`** (`0` error logcat, RAM `255 MB`); Uji perangkat fisik: **`NOT TESTED`** (menunggu perangkat Anda) |

---

## 1. Spesifikasi APK & Persyaratan Perangkat

- **File APK:** `unity-project/Builds/Eirania_M5_ARM64.apk` (`42.398.559 B` / `40,43 MB`)
- **SHA-256:** `20B0AD1EBCB08900C3D40A8CFD4FBF9C264205C2ED0CCA46AAF134C84CA4A4DB`
- **Package / Versi:** `com.eirania.studio.app` | `versionName=0.2.0` (`versionCode=2`)
- **Perangkat Minimum:** Android `8.0` (API `26`), arsitektur **`arm64-v8a`**, RAM `>= 2 GB`, OpenGL ES 3.0+.

---

## 2. Cara Instalasi

### Opsi A — Otomatis via USB & ADB (Direkomendasikan)
1. Aktifkan **Developer Options -> USB Debugging** di HP/tablet Android Anda, lalu hubungkan kabel USB dan pilih **Allow / Izinkan** pada popup *RSA fingerprint*.
2. Jalankan dari root repo (PowerShell):
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\android\install_and_logcat.ps1
   ```
   Script akan memverifikasi perangkat, menginstal `Eirania_M5_ARM64.apk`, membuka aplikasi **EIRANIA**, dan merekam log Unity/EIRANIA (`Ctrl+C` untuk berhenti).

### Opsi B — Manual Tanpa ADB
1. Salin `unity-project/Builds/Eirania_M5_ARM64.apk` ke folder `Download` HP/tablet.
2. Buka lewat *File Manager*, izinkan **Install unknown apps**, lalu ketuk **Install**.

---

## 3. Daftar Uji Perangkat Fisik (12 Poin)

| # | Area Uji | Langkah Pengujian | Kriteria Lulus (`PASS`) | Status |
|---:|---|---|---|---|
| 1 | **Instalasi & Launch** | Buka ikon **EIRANIA** | *Splash* -> `Bootstrap` -> `MainMenu` tanpa crash / layar hitam (`< 8 dtk`) | `[ ]` |
| 2 | **UI Rounded & Safe Area** | Cek `MainMenu`, `CharacterSelection`, `WorldMap`, `W01_LetterForest` | Kartu/tombol bersudut membulat, tidak terpotong *notch*/kamera depan | `[ ]` |
| 3 | **Visual 3 Atlas URP (Kritis)** | Masuk `W01_LetterForest` | **`Lenteru` (cokelat-krem-hati emas), `PROP_W01_LETTER_STUMP` (cincin kayu+jamur), 5 `Magical Tree` (hijau+lentera), rumput, batu, & lantai meadow tampil benar — tidak tertukar tekstur** *(konfirmasi bebas quirk GT 610 host)* | `[ ]` |
| 4 | **Posisi & Animasi `Lenteru`** | Amati `Lenteru` di atas tunggul | Bertengger pas di atas tunggul (`y = 0,50 m`), tidak melayang/tenggelam; kedip & napas halus | `[ ]` |
| 5 | **Ambient Motion** | Amati pohon & rumput `~5 dtk` | 5 pohon dan 12 rumput bergoyang lembut tanpa jitter | `[ ]` |
| 6 | **Gameplay A–E (Benar)** | Mulai mini-game, pilih jawaban benar | `Lenteru` melompat (`Happy`), SFX sukses berbunyi, Bintang Usaha bertambah | `[ ]` |
| 7 | **Gameplay A–E (Salah & Hint)** | Pilih jawaban salah 1–2x | **Nol hukuman/suara keras**; `Lenteru` `Sad`/`Explain` lembut, SFX retry hangat, hint kartu menyala | `[ ]` |
| 8 | **Audio Offline & Auto-Ducking** | Dengarkan BGM + VO (`EN_ONLY`) | BGM marimba mengalun halus, volume BGM mengecil otomatis saat VO `en-US` bicara, `Lenteru` menggerakkan paruh (*lip-sync*) | `[ ]` |
| 9 | **Mode Bahasa (`ID_ONLY`, `EN_ONLY`, `BILINGUAL`)** | Ganti mode via **Parent Gate -> Settings** | Teks berubah sesuai bahasa, **Bintang Usaha tidak hilang**, VO `id-ID` (`48/48`) dan `en-US` (`54/54`) masing-masing memakai suara native terpisah & *lip-sync* | `[ ]` |
| 10 | **4 Karakter & Custom Naming** | Ubah nama 1 karakter di `Settings` (1–16 huruf & nama panjang 16 huruf) | Tampil rapi (`Auto Size + Ellipsis`), tersimpan setelah aplikasi ditutup & dibuka ulang | `[ ]` |
| 11 | **Mode Pesawat (Offline-First)** | Aktifkan *Airplane Mode*, restart aplikasi, mainkan 1 ronde | Seluruh gameplay, SQLite progres, BGM/SFX, & **`102/102` VO (`id-ID` + `en-US`)** berjalan penuh tanpa error jaringan | `[ ]` |
| 12 | **Performa & Stabilitas** | Main 3 menit, cek suhu & frame rate | Lancar (`>= 30 fps`, target `60 fps`), nol ANR/crash, `0` izin kamera/lokasi/iklan diminta | `[ ]` |

---

## 4. Perintah Diagnostik FPS & Memori (Opsional via ADB)

```powershell
# Reset & ambil statistik frame time setelah bermain 30 detik:
adb shell dumpsys gfxinfo com.eirania.studio.app reset
adb shell dumpsys gfxinfo com.eirania.studio.app framestats | Select-Object -First 40
# Cek pemakaian RAM (PSS):
adb shell dumpsys meminfo com.eirania.studio.app | Select-String -Pattern "TOTAL PSS|Native Heap|Graphics"
```
