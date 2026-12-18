"""EIRANIA — Generate cozy seamless W01 Letter Forest ambience loop (OGG Vorbis).

Synthesizes a soft 24-second seamless loop of gentle sunlit meadow breeze
(filtered warm pink-ish noise with slow swell) plus delicate distant storybook
songbird chirps, normalized to ~ -26 LUFS, 24 kHz mono OGG Vorbis (via ffmpeg).
Zero pip dependencies.
"""

import math
import pathlib
import random
import struct
import subprocess
import tempfile
import wave

REPO_ROOT = pathlib.Path(__file__).resolve().parents[2]
OUT_OGG = REPO_ROOT / "unity-project/Assets/_Eirania/Resources/Audio/BGM/amb_w01_forest_breeze.ogg"
SR = 24000
DUR = 24.0
N = int(SR * DUR)


def main():
    rng = random.Random(2026)
    buf = [0.0] * N

    # 1) Soft warm breeze: 3-pole low-passed noise with slow breathing swell (periodic over DUR)
    lp1 = lp2 = lp3 = 0.0
    hp = 0.0
    prev_x = 0.0
    for i in range(N):
        t = i / SR
        w = rng.uniform(-1.0, 1.0)
        lp1 += 0.065 * (w - lp1)
        lp2 += 0.045 * (lp1 - lp2)
        lp3 += 0.030 * (lp2 - lp3)
        hp = 0.992 * (hp + lp3 - prev_x)
        prev_x = lp3
        swell = 0.55 + 0.30 * math.sin(2.0 * math.pi * t / DUR) + 0.15 * math.sin(4.0 * math.pi * t / DUR + 1.2)
        buf[i] += hp * swell * 0.62

    # 2) Delicate distant storybook bird chirps (periodic-safe, soft sine sweeps)
    chirp_times = [1.4, 3.8, 6.2, 8.9, 11.7, 14.5, 16.8, 19.6, 22.1]
    for idx, ct in enumerate(chirp_times):
        base_f = 2250.0 + (idx * 317) % 1050
        notes = 2 if idx % 2 == 0 else 3
        for k in range(notes):
            t0 = ct + k * 0.16
            ndur = 0.105
            f0 = base_f + k * 210.0
            f1 = f0 * (1.28 if k % 2 == 0 else 0.88)
            start = int(t0 * SR)
            count = int(ndur * SR)
            phase = 0.0
            for j in range(count):
                pos = (start + j) % N
                u = j / count
                freq = f0 + (f1 - f0) * (u * u * (3.0 - 2.0 * u))
                phase += 2.0 * math.pi * freq / SR
                env = math.sin(math.pi * u) ** 1.6
                buf[pos] += math.sin(phase) * env * 0.042

    # 3) Seamless crossfade edges (1.0s)
    fade = SR
    for i in range(fade):
        u = i / fade
        a = buf[i]
        b = buf[N - fade + i]
        buf[i] = a * u + b * (1.0 - u)

    peak = max(abs(x) for x in buf) or 1.0
    scale = 0.35 / peak

    OUT_OGG.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as td:
        wav_p = pathlib.Path(td) / "amb.wav"
        with wave.open(str(wav_p), "wb") as wf:
            wf.setnchannels(1)
            wf.setsampwidth(2)
            wf.setframerate(SR)
            pcm = bytearray(N * 2)
            for i, x in enumerate(buf):
                v = max(-32767, min(32767, int(x * scale * 32767.0)))
                struct.pack_into("<h", pcm, i * 2, v)
            wf.writeframes(pcm)

        cmd = [
            "ffmpeg", "-y", "-i", str(wav_p),
            "-af", "loudnorm=I=-26:TP=-3:LRA=7",
            "-ar", str(SR), "-ac", "1",
            "-c:a", "libvorbis", "-q:a", "2",
            str(OUT_OGG),
        ]
        res = subprocess.run(cmd, capture_output=True, text=True)
        if res.returncode != 0:
            raise RuntimeError(f"ffmpeg failed: {res.stderr[-400:]}")
    print(f"[AMB_OK] {OUT_OGG.name} -> {OUT_OGG.stat().st_size} B")


if __name__ == "__main__":
    main()
