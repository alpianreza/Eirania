"""EIRANIA Phase 3 (M4) — Offline Audio, BGM, SFX, VO & Viseme Generator.

Produces:
  1. Warm kid-friendly pentatonic BGM loop (-26 LUFS) & 4 wooden/chime SFX (.ogg)
  2. Offline `en-US` VO draft clips (54 clips: 27 BOY + 27 GIRL) via local Windows SAPI
     (David / Zira, gently pitch-shifted for kid-friendly warmth, normalized to -16 LUFS)
     plus 30 fps RMS-envelope viseme JSON sidecars matching `LipSyncDriver`.
  3. Optional full native neural VO mode (`--mode edge-tts`) for both `id-ID`
     (`id-ID-ArdiNeural` / `id-ID-GadisNeural`) and `en-US`
     (`en-US-ChristopherNeural` / `en-US-AnaNeural`) when `edge-tts` is installed
     (e.g., on Google Colab Ultra via `colab/notebooks/p3_m4_offline_vo_batch_generator.ipynb`).
  4. Never routes `id-ID` text through an `en-US` voice (strict GEMINI.md rule:
     separate native voices per locale). When no native `id-ID` voice is installed
     locally, generates syllable-paced `.viseme.json` sidecars so `LipSyncDriver`
     stays synchronized while `OfflineVoiceOverService` plays a gentle chime + subtitle.

Zero third-party Python dependencies required for default mode (uses stdlib + `ffmpeg`
+ Windows SAPI on Windows). Portable paths (no hardcoded developer directories).
"""

import argparse
import json
import math
import pathlib
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import wave
from concurrent.futures import ThreadPoolExecutor

REPO_ROOT = pathlib.Path(__file__).resolve().parents[2]
MANIFEST_PATH = REPO_ROOT / "unity-project" / "Assets" / "_Eirania" / "Resources" / "Contracts" / "w01_vo_manifest.json"
RES_AUDIO = REPO_ROOT / "unity-project" / "Assets" / "_Eirania" / "Resources" / "Audio"
VO_DIR = RES_AUDIO / "VO"
VISEME_DIR = RES_AUDIO / "Visemes"
BGM_DIR = RES_AUDIO / "BGM"
SFX_DIR = RES_AUDIO / "SFX"

SAMPLE_RATE = 24000


def write_wav_mono(path: pathlib.Path, samples: list[float], sr: int = SAMPLE_RATE):
    path.parent.mkdir(parents=True, exist_ok=True)
    peak = max((abs(s) for s in samples), default=1.0)
    scale = 0.88 / peak if peak > 0.88 else 1.0
    data = bytearray()
    for s in samples:
        v = max(-1.0, min(1.0, s * scale))
        data.extend(struct.pack("<h", int(v * 32767.0)))
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        wf.writeframes(bytes(data))


def synth_marimba_note(buf: list[float], start_s: float, freq: float, dur_s: float, amp: float, sr: int = SAMPLE_RATE):
    i0 = int(start_s * sr)
    n = int(dur_s * sr)
    for i in range(n):
        idx = i0 + i
        if idx >= len(buf):
            break
        t = i / sr
        env = min(1.0, t / 0.008) * math.exp(-t * 5.2 / max(0.15, dur_s))
        # Warm marimba: fundamental + soft 4th harmonic (wood bar overtone) + gentle 2nd
        val = (
            math.sin(2.0 * math.pi * freq * t)
            + 0.22 * math.sin(2.0 * math.pi * freq * 2.0 * t) * math.exp(-t * 9.0)
            + 0.14 * math.sin(2.0 * math.pi * freq * 4.0 * t) * math.exp(-t * 18.0)
        )
        buf[idx] += val * env * amp


def synth_chime_note(buf: list[float], start_s: float, freq: float, dur_s: float, amp: float, sr: int = SAMPLE_RATE):
    i0 = int(start_s * sr)
    n = int(dur_s * sr)
    for i in range(n):
        idx = i0 + i
        if idx >= len(buf):
            break
        t = i / sr
        env = min(1.0, t / 0.005) * math.exp(-t * 6.0 / max(0.15, dur_s))
        val = math.sin(2.0 * math.pi * freq * t) + 0.30 * math.sin(2.0 * math.pi * freq * 2.0 * t) * math.exp(-t * 10.0)
        buf[idx] += val * env * amp


def midi_hz(m: int) -> float:
    return 440.0 * (2.0 ** ((m - 69) / 12.0))


def build_bgm_and_sfx(tmp: pathlib.Path, ffmpeg: str):
    BGM_DIR.mkdir(parents=True, exist_ok=True)
    SFX_DIR.mkdir(parents=True, exist_ok=True)

    # 1. Seamless 12.8s warm C-major pentatonic forest marimba loop (32 eighth-notes @ 150 BPM -> 0.4s/step)
    dur = 12.8
    buf = [0.0] * int(dur * SAMPLE_RATE)
    # Soft warm pad chord progression: Cmaj7 - Am7 - Fmaj7 - G6
    chords = [(48, 55, 64), (45, 52, 60), (41, 48, 57), (43, 50, 59)]
    for ci, ch in enumerate(chords):
        t0 = ci * 3.2
        i0 = int(t0 * SAMPLE_RATE)
        n = int(3.2 * SAMPLE_RATE)
        for i in range(n):
            idx = i0 + i
            if idx >= len(buf):
                break
            t = i / SAMPLE_RATE
            env = math.sin(math.pi * (i / n)) ** 0.55
            s = sum(math.sin(2.0 * math.pi * midi_hz(m) * (t0 + t)) for m in ch) / len(ch)
            buf[idx] += s * env * 0.14

    melody = [
        72, None, 76, 79, 81, None, 79, 76,
        72, None, 74, 76, 72, None, 69, None,
        69, None, 72, 76, 79, None, 76, 72,
        74, None, 79, 76, 74, None, 72, None,
    ]
    for si, m in enumerate(melody):
        if m is not None:
            synth_marimba_note(buf, si * 0.4, midi_hz(m), 0.58, 0.34)
        # Gentle alternating bass pulse on beats 0, 2, 4, 6
        if si % 2 == 0:
            bass_m = chords[si // 8][0] if (si % 4 == 0) else chords[si // 8][1]
            synth_marimba_note(buf, si * 0.4, midi_hz(bass_m), 0.72, 0.20)

    # Gentle crossfade at loop seam (first/last 0.04s)
    xf = int(0.04 * SAMPLE_RATE)
    for i in range(xf):
        g = i / xf
        buf[i] *= g
        buf[-1 - i] *= g

    bgm_wav = tmp / "bgm_w01.wav"
    bgm_ogg = BGM_DIR / "bgm_w01_letter_forest.ogg"
    write_wav_mono(bgm_wav, buf)
    subprocess.run(
        [ffmpeg, "-y", "-i", str(bgm_wav), "-af", "loudnorm=I=-26:TP=-2:LRA=7", "-c:a", "libvorbis", "-q:a", "4", str(bgm_ogg)],
        check=True, capture_output=True,
    )

    # 2. SFX suite
    sfx_defs = [
        ("sfx_tap", 0.11, [(0.0, 680.0, 0.09, 0.65, "m")]),
        ("sfx_prompt", 0.20, [(0.0, 523.25, 0.16, 0.42, "m"), (0.06, 659.25, 0.16, 0.35, "c")]),
        ("sfx_success", 0.46, [(0.0, 523.25, 0.22, 0.45, "c"), (0.08, 659.25, 0.24, 0.48, "c"), (0.16, 783.99, 0.28, 0.52, "c"), (0.24, 1046.5, 0.34, 0.55, "c")]),
        ("sfx_gentle_retry", 0.30, [(0.0, 440.0, 0.18, 0.42, "m"), (0.11, 392.0, 0.20, 0.38, "m")]),
        ("sfx_celebrate", 1.05, [(0.0, 523.25, 0.30, 0.42, "c"), (0.10, 659.25, 0.30, 0.44, "c"), (0.20, 783.99, 0.32, 0.46, "c"), (0.32, 1046.5, 0.42, 0.50, "c"), (0.44, 1318.5, 0.45, 0.48, "c"), (0.58, 1567.98, 0.55, 0.52, "c")]),
    ]
    out_sizes = {"bgm_w01_letter_forest.ogg": bgm_ogg.stat().st_size}
    for name, sdur, notes in sfx_defs:
        sb = [0.0] * int(sdur * SAMPLE_RATE)
        for st, fr, nd, am, kind in notes:
            if kind == "m":
                synth_marimba_note(sb, st, fr, nd, am)
            else:
                synth_chime_note(sb, st, fr, nd, am)
        sw = tmp / f"{name}.wav"
        so = SFX_DIR / f"{name}.ogg"
        write_wav_mono(sw, sb)
        subprocess.run(
            [ffmpeg, "-y", "-i", str(sw), "-af", "loudnorm=I=-18:TP=-1.5:LRA=6", "-c:a", "libvorbis", "-q:a", "4", str(so)],
            check=True, capture_output=True,
        )
        out_sizes[f"{name}.ogg"] = so.stat().st_size
    return out_sizes


def clean_spoken_text(text: str) -> str:
    t = re.sub(r"\{[^}]+\}", "", text or "")
    t = re.sub(r"\s+", " ", t).strip()
    return t if t else "Hello"


def wav_to_viseme_json(wav_path: pathlib.Path, clip_key: str, text: str, fps: int = 30) -> dict:
    with wave.open(str(wav_path), "rb") as wf:
        sr = wf.getframerate()
        nch = wf.getnchannels()
        sw = wf.getsampwidth()
        raw = wf.readframes(wf.getnframes())
    fmt = "<h" if sw == 2 else "<b"
    step = sw * nch
    count = len(raw) // step
    hop = max(1, sr // fps)
    rms_list = []
    for i in range(0, count, hop):
        end = min(count, i + hop)
        acc = 0.0
        for k in range(i, end):
            v = struct.unpack_from(fmt, raw, k * step)[0] / (32768.0 if sw == 2 else 128.0)
            acc += v * v
        rms_list.append(math.sqrt(acc / max(1, end - i)))
    peak = max(rms_list, default=1.0)
    if peak < 1e-4:
        peak = 1.0
    low_t = text.lower()
    vowels = re.findall(r"[aeiou]", low_t) or ["a"]
    frames = []
    n = max(1, len(rms_list))
    for i, r in enumerate(rms_list):
        e = min(1.0, (r / peak) ** 0.78)
        if e < 0.08:
            frames.append([0.0, 0.0, 0.0, 0.0, 0.15, 0.0])
            continue
        vc = vowels[min(len(vowels) - 1, int((i / n) * len(vowels)))]
        if vc in ("e", "i"):
            frames.append([round(e * 0.45, 3), round(e * 0.85, 3), 0.0, 0.0, 0.0, 0.0])
        elif vc in ("o", "u"):
            frames.append([round(e * 0.50, 3), 0.0, round(e * 0.88, 3), round(e * 0.45, 3), 0.0, 0.0])
        else:
            frames.append([round(e * 0.92, 3), round(e * 0.18, 3), 0.0, 0.0, 0.0, 0.0])
    return {"clip_key": clip_key, "fps": fps, "source": "rms_envelope", "frames": frames}


def text_to_syllable_viseme_json(clip_key: str, text: str, fps: int = 30) -> dict:
    low = clean_spoken_text(text).lower()
    vowels = re.findall(r"[aeiou]", low) or ["a"]
    dur_s = max(0.45, min(3.5, 0.24 * len(vowels) + 0.20))
    total = int(dur_s * fps)
    frames = []
    for i in range(total):
        t = i / fps
        phase = (t / dur_s) * len(vowels)
        idx = min(len(vowels) - 1, int(phase))
        env = math.sin(math.pi * (phase - idx))
        vc = vowels[idx]
        if env < 0.12:
            frames.append([0.0, 0.0, 0.0, 0.0, 0.15, 0.0])
        elif vc in ("e", "i"):
            frames.append([round(env * 0.40, 3), round(env * 0.80, 3), 0.0, 0.0, 0.0, 0.0])
        elif vc in ("o", "u"):
            frames.append([round(env * 0.45, 3), 0.0, round(env * 0.82, 3), round(env * 0.40, 3), 0.0, 0.0])
        else:
            frames.append([round(env * 0.85, 3), round(env * 0.15, 3), 0.0, 0.0, 0.0, 0.0])
    return {"clip_key": clip_key, "fps": fps, "source": "syllable_placeholder_pending_native_id_vo", "frames": frames}


def synth_en_us_sapi_batch(clips: list[dict], tmp: pathlib.Path) -> dict[str, pathlib.Path]:
    jobs = []
    for i, cl in enumerate(clips):
        voice = "Microsoft David Desktop" if cl["voice_profile"] == "VOICE_HERO_BOY" else "Microsoft Zira Desktop"
        wav_out = tmp / f"sapi_{i:03d}.wav"
        jobs.append({"clip_key": cl["clip_key"], "voice": voice, "text": clean_spoken_text(cl["spoken_text"]), "out": str(wav_out)})
    jobs_file = tmp / "sapi_jobs.json"
    jobs_file.write_text(json.dumps(jobs, ensure_ascii=False), encoding="utf-8")
    ps = tmp / "run_sapi.ps1"
    ps.write_text(
        f'Add-Type -AssemblyName System.Speech\n'
        f'$jobs = Get-Content -Raw -Encoding UTF8 "{jobs_file}" | ConvertFrom-Json\n'
        f'$s = New-Object System.Speech.Synthesis.SpeechSynthesizer\n'
        f'$s.Rate = -1\n'
        f'$s.Volume = 100\n'
        f'foreach ($j in $jobs) {{\n'
        f'  $s.SelectVoice($j.voice)\n'
        f'  $s.SetOutputToWaveFile($j.out)\n'
        f'  $s.Speak($j.text)\n'
        f'  $s.SetOutputToNull()\n'
        f'}}\n'
        f'$s.Dispose()\n'
        f'Write-Host "SAPI_OK count=$($jobs.Count)"\n',
        encoding="utf-8",
    )
    r = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(ps)], capture_output=True, text=True)
    if r.returncode != 0:
        raise RuntimeError(f"SAPI batch failed: {r.stderr[:600]}")
    return {j["clip_key"]: pathlib.Path(j["out"]) for j in jobs}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out-json", default=str(pathlib.Path(tempfile.gettempdir()) / "m4_audio_report.json"))
    ap.add_argument("--mode", choices=("auto", "edge-tts"), default="auto")
    args = ap.parse_args()

    ffmpeg = shutil.which("ffmpeg")
    if not ffmpeg:
        raise SystemExit("ffmpeg not found on PATH")

    manifest = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
    clips = manifest["clips"]
    en_clips = [c for c in clips if c["locale"] == "en-US"]
    id_clips = [c for c in clips if c["locale"] == "id-ID"]

    with tempfile.TemporaryDirectory(prefix="eirania_m4_audio_") as td:
        tmp = pathlib.Path(td)
        music_sfx = build_bgm_and_sfx(tmp, ffmpeg)

        en_ok = 0
        id_ok = 0
        vis_ok = 0
        vo_bytes = 0

        if args.mode == "edge-tts":
            import asyncio
            import edge_tts  # type: ignore

            voice_map = {
                ("id-ID", "VOICE_HERO_BOY"): "id-ID-ArdiNeural",
                ("id-ID", "VOICE_HERO_GIRL"): "id-ID-GadisNeural",
                ("en-US", "VOICE_HERO_BOY"): "en-US-ChristopherNeural",
                ("en-US", "VOICE_HERO_GIRL"): "en-US-AnaNeural",
            }

            async def gen_all():
                for i, cl in enumerate(clips):
                    v = voice_map[(cl["locale"], cl["voice_profile"])]
                    mp3 = tmp / f"et_{i:03d}.mp3"
                    await edge_tts.Communicate(clean_spoken_text(cl["spoken_text"]), v, rate="-8%").save(str(mp3))

            asyncio.run(gen_all())
            for i, cl in enumerate(clips):
                mp3 = tmp / f"et_{i:03d}.mp3"
                wav = tmp / f"et_{i:03d}.wav"
                ogg = VO_DIR / cl["clip_key"]
                ogg.parent.mkdir(parents=True, exist_ok=True)
                subprocess.run([ffmpeg, "-y", "-i", str(mp3), "-ar", "24000", "-ac", "1", "-c:a", "pcm_s16le", "-af", "loudnorm=I=-16:TP=-1.5:LRA=7", str(wav)], check=True, capture_output=True)
                subprocess.run([ffmpeg, "-y", "-i", str(wav), "-c:a", "libvorbis", "-q:a", "3", str(ogg)], check=True, capture_output=True)
                vo_bytes += ogg.stat().st_size
                vf = VISEME_DIR / cl["viseme_sidecar"]
                vf.parent.mkdir(parents=True, exist_ok=True)
                vf.write_text(json.dumps(wav_to_viseme_json(wav, cl["clip_key"], cl["spoken_text"])), encoding="utf-8")
                vis_ok += 1
                if cl["locale"] == "en-US":
                    en_ok += 1
                else:
                    id_ok += 1
        else:
            # 1. Generate en-US via local Windows SAPI + pitch warmth + -16 LUFS
            raw_map = synth_en_us_sapi_batch(en_clips, tmp)

            def encode_en(cl):
                wav_in = raw_map[cl["clip_key"]]
                wav_norm = tmp / f"norm_{wav_in.name}"
                ogg = VO_DIR / cl["clip_key"]
                ogg.parent.mkdir(parents=True, exist_ok=True)
                is_boy = cl["voice_profile"] == "VOICE_HERO_BOY"
                # Youthful gentle pitch lift without changing tempo
                pitch = 1.24 if is_boy else 1.12
                af = f"aresample=24000,asetrate={int(24000 * pitch)},aresample=24000,atempo={1.0 / pitch:.5f},silenceremove=start_periods=1:start_threshold=-45dB:stop_periods=-1:stop_duration=0.12:stop_threshold=-45dB,loudnorm=I=-16:TP=-1.5:LRA=7"
                subprocess.run([ffmpeg, "-y", "-i", str(wav_in), "-ar", "24000", "-ac", "1", "-c:a", "pcm_s16le", "-af", af, str(wav_norm)], check=True, capture_output=True)
                subprocess.run([ffmpeg, "-y", "-i", str(wav_norm), "-c:a", "libvorbis", "-q:a", "3", str(ogg)], check=True, capture_output=True)
                vf = VISEME_DIR / cl["viseme_sidecar"]
                vf.parent.mkdir(parents=True, exist_ok=True)
                vf.write_text(json.dumps(wav_to_viseme_json(wav_norm, cl["clip_key"], cl["spoken_text"])), encoding="utf-8")
                return ogg.stat().st_size

            with ThreadPoolExecutor(max_workers=4) as ex:
                for sz in ex.map(encode_en, en_clips):
                    en_ok += 1
                    vis_ok += 1
                    vo_bytes += sz

            # 2. id-ID: strict GEMINI.md rule — NEVER route Indonesian through English SAPI voice!
            # Generate syllable-paced viseme JSON sidecars for LipSyncDriver while native id-ID VO
            # awaits Colab Ultra (`--mode edge-tts`) or human Indonesian voice talent.
            for cl in id_clips:
                vf = VISEME_DIR / cl["viseme_sidecar"]
                vf.parent.mkdir(parents=True, exist_ok=True)
                vf.write_text(json.dumps(text_to_syllable_viseme_json(cl["clip_key"], cl["spoken_text"])), encoding="utf-8")
                vis_ok += 1

    report = {
        "mode": args.mode,
        "bgm_and_sfx": music_sfx,
        "vo_en_us_ogg": en_ok,
        "vo_en_us_total": len(en_clips),
        "vo_id_id_ogg": id_ok,
        "vo_id_id_total": len(id_clips),
        "vo_id_id_status": "COMPLETE" if id_ok == len(id_clips) else "PENDING_NATIVE_ID_VOICE_OR_COLAB_EDGE_TTS",
        "viseme_sidecars": vis_ok,
        "viseme_total": len(clips),
        "vo_total_bytes": vo_bytes,
    }
    pathlib.Path(args.out_json).write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(f"[PASS] BGM/SFX={len(music_sfx)} en-US VO={en_ok}/{len(en_clips)} id-ID VO={id_ok}/{len(id_clips)} visemes={vis_ok}/{len(clips)} vo_kb={round(vo_bytes/1024,1)}")


if __name__ == "__main__":
    main()
