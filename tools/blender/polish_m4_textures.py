"""EIRANIA Phase 3 (M4) — Non-Destructive Hand-Painted Storybook Texture Polish.

Runs inside Blender 4.5.10 LTS bundled Python (uses built-in `bpy` + `numpy`,
zero `pip install`) to apply an edge-preserving bilateral painterly brush pass,
warm/cool storybook gouache color grading, subtle canvas-tooth variation, and
micro-contrast refinement to the M3 baked albedo textures without altering any
mesh, UV, rig, LOD, or animation (approved Lenteru geometry stays 100% intact).

Usage:
  blender --background --factory-startup --python tools/blender/polish_m4_textures.py -- [--backup-dir path]
"""

import argparse
import pathlib
import shutil
import sys

import bpy
import numpy as np

REPO_ROOT = pathlib.Path(__file__).resolve().parents[2]

TARGETS = [
    (
        REPO_ROOT / "art-source/supporting/sup_w01/T_SUP_W01_A_Albedo.png",
        REPO_ROOT / "unity-project/Assets/_Eirania/Art/Supporting/SUP_W01_A/Textures/T_SUP_W01_A_Albedo.png",
        {"sat": 1.12, "tooth": 0.018, "sigma_c": 0.085, "warmth": 1.025, "protect_extremes": True},
    ),
    (
        REPO_ROOT / "art-source/environments/w01_test/T_PROP_W01_Tree_Albedo.png",
        REPO_ROOT / "unity-project/Assets/_Eirania/Art/Environments/W01_Test/Textures/T_PROP_W01_Tree_Albedo.png",
        {"sat": 1.16, "tooth": 0.024, "sigma_c": 0.11, "warmth": 1.03, "protect_extremes": False},
    ),
    (
        REPO_ROOT / "art-source/environments/w01_props/T_PROP_W01_Props_Albedo.png",
        REPO_ROOT / "unity-project/Assets/_Eirania/Art/Environments/W01_Props/Textures/T_PROP_W01_Props_Albedo.png",
        {"sat": 1.14, "tooth": 0.022, "sigma_c": 0.10, "warmth": 1.025, "protect_extremes": False},
    ),
    (
        REPO_ROOT / "art-source/environments/w01_props/T_W01_Clearing_Ground.png",
        REPO_ROOT / "unity-project/Assets/_Eirania/Art/Environments/W01_Props/Textures/T_W01_Clearing_Ground.png",
        {"sat": 1.10, "tooth": 0.016, "sigma_c": 0.10, "warmth": 1.02, "protect_extremes": True},
    ),
]


def bilateral_3x3(rgb: np.ndarray, sigma_c: float) -> np.ndarray:
    pad = np.pad(rgb, ((1, 1), (1, 1), (0, 0)), mode="edge")
    acc = np.zeros_like(rgb)
    wsum = np.zeros(rgb.shape[:2] + (1,), dtype=np.float32)
    inv2 = -0.5 / (sigma_c * sigma_c)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            ws = 1.0 if (dx == 0 and dy == 0) else (0.72 if dx == 0 or dy == 0 else 0.48)
            nb = pad[1 + dy : 1 + dy + rgb.shape[0], 1 + dx : 1 + dx + rgb.shape[1], :]
            diff = nb - rgb
            d2 = np.sum(diff * diff, axis=2, keepdims=True)
            w = ws * np.exp(d2 * inv2)
            acc += nb * w
            wsum += w
    return acc / np.maximum(wsum, 1e-6)


def make_gouache_tooth(h: int, w: int, seed: int = 42) -> np.ndarray:
    rng = np.random.default_rng(seed)
    coarse = rng.normal(0.0, 1.0, (h // 4, w // 4)).astype(np.float32)
    coarse = np.repeat(np.repeat(coarse, 4, axis=0), 4, axis=1)
    # Soft 3x3 directional brush average (slightly elongated horizontally)
    p = np.pad(coarse, ((1, 1), (1, 1)), mode="wrap")
    brush = (
        0.25 * p[1:-1, 1:-1]
        + 0.22 * p[1:-1, :-2]
        + 0.22 * p[1:-1, 2:]
        + 0.10 * p[:-2, 1:-1]
        + 0.10 * p[2:, 1:-1]
        + 0.055 * p[:-2, :-2]
        + 0.055 * p[2:, 2:]
    )
    return brush[:, :, None]


def polish_image(src: pathlib.Path, dst: pathlib.Path, cfg: dict, backup_dir: pathlib.Path | None):
    if backup_dir is not None:
        backup_dir.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, backup_dir / src.name)

    img = bpy.data.images.load(str(src), check_existing=False)
    img.colorspace_settings.name = "sRGB"
    w, h = img.size
    buf = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    rgba = buf.reshape((h, w, 4))
    rgb = rgba[:, :, :3].copy()

    # Work in linear/sRGB perceptual blend: 2 fast passes of edge-preserving bilateral brush
    smooth = bilateral_3x3(rgb, cfg["sigma_c"])
    smooth = bilateral_3x3(smooth, cfg["sigma_c"] * 0.85)
    # Blend painterly smooth + crisp original edge detail (0.55 smooth, 0.45 orig + gentle unsharp)
    detail = rgb - smooth
    out = smooth + detail * 0.62

    # Warm storybook gouache color grading: richer saturation + gentle warm highlight lift
    luma = 0.299 * out[:, :, 0:1] + 0.587 * out[:, :, 1:2] + 0.114 * out[:, :, 2:3]
    out = luma + (out - luma) * cfg["sat"]
    # Warm sunlit highlight tint, soft cozy shadow grounding
    hi = np.clip((luma - 0.45) / 0.55, 0.0, 1.0)
    lo = np.clip((0.40 - luma) / 0.40, 0.0, 1.0)
    warm_gain = np.array([[[cfg["warmth"], 1.008, 0.968]]], dtype=np.float32)
    cool_shadow = np.array([[[0.975, 0.970, 0.990]]], dtype=np.float32)
    out = out * (1.0 - hi * 0.35 + hi * 0.35 * warm_gain)
    out = out * (1.0 - lo * 0.20 + lo * 0.20 * cool_shadow)

    # Subtle hand-painted gouache brush tooth on midtones only
    mid_mask = np.clip(4.0 * luma * (1.0 - luma), 0.0, 1.0)
    tooth = make_gouache_tooth(h, w, seed=abs(hash(src.name)) % 10000)
    out = out + tooth * cfg["tooth"] * mid_mask

    if cfg["protect_extremes"]:
        # Keep pure white eye catchlights / wildflowers and crisp deep-black pupils untouched
        orig_luma = 0.299 * rgb[:, :, 0:1] + 0.587 * rgb[:, :, 1:2] + 0.114 * rgb[:, :, 2:3]
        keep = np.clip(np.maximum((orig_luma - 0.88) / 0.08, (0.10 - orig_luma) / 0.08), 0.0, 1.0)
        out = out * (1.0 - keep) + rgb * keep

    rgba[:, :, :3] = np.clip(out, 0.0, 1.0)
    img.pixels.foreach_set(rgba.ravel())
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, dst)
    print(f"[POLISH_OK] {src.name} ({w}x{h}) -> {src.stat().st_size}B")


def main():
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--backup-dir", default="")
    args = ap.parse_args(argv)
    bdir = pathlib.Path(args.backup_dir) if args.backup_dir else None
    for src, dst, cfg in TARGETS:
        if not src.exists():
            raise FileNotFoundError(f"Missing texture: {src}")
        polish_image(src, dst, cfg, bdir)
    print(f"[PASS] Polished {len(TARGETS)} albedo textures and synced to Unity")


if __name__ == "__main__":
    main()
