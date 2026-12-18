"""EIRANIA — M4+ Hand-Painted Storybook Texture & Icon Upgrade (v2).

Runs inside Blender 4.5.10 LTS bundled Python (`bpy` + `numpy`, zero `pip install`).
Restores pristine pre-blocky M3 baked albedos (from git or `--orig-dir`), upscales
smoothly to 1024x1024, dilates UV island borders to eliminate mipmap black seams,
and applies material-aware hand-painted gouache detail (foliage tufts, bark ridges,
mossy stone, warm honey-gold lanterns, sharp Lenteru eyes). Also synthesizes:
  - 1024x1024 torus-seamless hand-painted sunlit meadow ground (T_W01_Clearing_Ground.png)
  - 512x512 soft-edged warm stepping-stone footpath tile (Resources/Textures/T_W01_Dirt_Path.png)
  - 8 crisp 256x256 storybook object icons + 4 UI icons (Resources/Icons/*.png)

Does NOT modify any mesh, UV, rig, LOD, or animation (Lenteru geometry stays 100% intact).

Usage:
  blender --background --factory-startup --python tools/blender/upgrade_m4_textures_v2.py
"""

import math
import pathlib
import shutil
import subprocess
import tempfile

import bpy
import numpy as np

REPO_ROOT = pathlib.Path(__file__).resolve().parents[2]
ART_SRC = REPO_ROOT / "art-source"
UNITY_ART = REPO_ROOT / "unity-project/Assets/_Eirania/Art"
UNITY_RES = REPO_ROOT / "unity-project/Assets/_Eirania/Resources"

# Pristine pre-blocky M3 commits (before 5d19568 added 4x4 repeat noise)
GIT_SOURCES = {
    "T_SUP_W01_A_Albedo.png": ("5623e53", "art-source/supporting/sup_w01/T_SUP_W01_A_Albedo.png"),
    "T_PROP_W01_Tree_Albedo.png": ("805547f", "art-source/environments/w01_test/T_PROP_W01_Tree_Albedo.png"),
    "T_PROP_W01_Props_Albedo.png": ("805547f", "art-source/environments/w01_props/T_PROP_W01_Props_Albedo.png"),
}

ATLAS_DESTS = {
    "T_SUP_W01_A_Albedo.png": (
        ART_SRC / "supporting/sup_w01/T_SUP_W01_A_Albedo.png",
        UNITY_ART / "Supporting/SUP_W01_A/Textures/T_SUP_W01_A_Albedo.png",
    ),
    "T_PROP_W01_Tree_Albedo.png": (
        ART_SRC / "environments/w01_test/T_PROP_W01_Tree_Albedo.png",
        UNITY_ART / "Environments/W01_Test/Textures/T_PROP_W01_Tree_Albedo.png",
    ),
    "T_PROP_W01_Props_Albedo.png": (
        ART_SRC / "environments/w01_props/T_PROP_W01_Props_Albedo.png",
        UNITY_ART / "Environments/W01_Props/Textures/T_PROP_W01_Props_Albedo.png",
    ),
}


# ---------------------------------------------------------------------------
# Image I/O (bpy, sRGB, top-to-bottom internal convention flipped at boundary)
# ---------------------------------------------------------------------------

def load_rgba(path: pathlib.Path) -> np.ndarray:
    img = bpy.data.images.load(str(path), check_existing=False)
    img.colorspace_settings.name = "sRGB"
    w, h = img.size
    buf = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    bpy.data.images.remove(img)
    return buf.reshape((h, w, 4))[::-1].copy()


def save_rgba(rgba: np.ndarray, path: pathlib.Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    h, w, _ = rgba.shape
    flipped = np.clip(rgba[::-1], 0.0, 1.0).astype(np.float32)
    img = bpy.data.images.new(name=path.name, width=w, height=h, alpha=True, float_buffer=False)
    img.colorspace_settings.name = "sRGB"
    img.pixels.foreach_set(flipped.ravel())
    img.filepath_raw = str(path)
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def extract_git_base(name: str, tmp_dir: pathlib.Path) -> pathlib.Path:
    rev, rel = GIT_SOURCES[name]
    out = tmp_dir / name
    res = subprocess.run(
        ["git", "-C", str(REPO_ROOT), "show", f"{rev}:{rel}"],
        capture_output=True,
        check=False,
    )
    if res.returncode == 0 and len(res.stdout) > 512:
        out.write_bytes(res.stdout)
        return out
    return ATLAS_DESTS[name][0]


# ---------------------------------------------------------------------------
# Math / Noise / Image Filters (vectorized numpy)
# ---------------------------------------------------------------------------

def smoothstep(e0: float, e1: float, x: np.ndarray) -> np.ndarray:
    t = np.clip((x - e0) / max(e1 - e0, 1e-6), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def resize_bilinear(arr: np.ndarray, out_h: int, out_w: int) -> np.ndarray:
    in_h, in_w = arr.shape[:2]
    if in_h == out_h and in_w == out_w:
        return arr.copy()
    ys = (np.arange(out_h, dtype=np.float32) + 0.5) * (in_h / out_h) - 0.5
    xs = (np.arange(out_w, dtype=np.float32) + 0.5) * (in_w / out_w) - 0.5
    y0 = np.clip(np.floor(ys).astype(np.int32), 0, in_h - 1)
    x0 = np.clip(np.floor(xs).astype(np.int32), 0, in_w - 1)
    y1 = np.clip(y0 + 1, 0, in_h - 1)
    x1 = np.clip(x0 + 1, 0, in_w - 1)
    wy = (ys - y0)[:, None]
    wx = (xs - x0)[None, :]
    if arr.ndim == 3:
        wy = wy[:, :, None]
        wx = wx[:, :, None]
    top = arr[y0[:, None], x0[None, :]] * (1.0 - wx) + arr[y0[:, None], x1[None, :]] * wx
    bot = arr[y1[:, None], x0[None, :]] * (1.0 - wx) + arr[y1[:, None], x1[None, :]] * wx
    return (top * (1.0 - wy) + bot * wy).astype(np.float32)


def torus_value_noise(h: int, w: int, gx: int, gy: int, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    grid = rng.random((gy, gx), dtype=np.float32)
    ys = np.arange(h, dtype=np.float32) * (gy / h)
    xs = np.arange(w, dtype=np.float32) * (gx / w)
    y0 = np.floor(ys).astype(np.int32) % gy
    x0 = np.floor(xs).astype(np.int32) % gx
    y1 = (y0 + 1) % gy
    x1 = (x0 + 1) % gx
    fy = ys - np.floor(ys)
    fx = xs - np.floor(xs)
    # Quintic smoothstep
    wy = (fy * fy * fy * (fy * (fy * 6.0 - 15.0) + 10.0))[:, None]
    wx = (fx * fx * fx * (fx * (fx * 6.0 - 15.0) + 10.0))[None, :]
    n00 = grid[y0[:, None], x0[None, :]]
    n10 = grid[y0[:, None], x1[None, :]]
    n01 = grid[y1[:, None], x0[None, :]]
    n11 = grid[y1[:, None], x1[None, :]]
    return ((n00 * (1.0 - wx) + n10 * wx) * (1.0 - wy) + (n01 * (1.0 - wx) + n11 * wx) * wy).astype(np.float32)


def torus_fbm(h: int, w: int, base_g: int, octaves: int, seed: int, aniso_x: float = 1.0) -> np.ndarray:
    acc = np.zeros((h, w), dtype=np.float32)
    amp = 0.5
    norm = 0.0
    freq = 1
    for o in range(octaves):
        gx = max(2, int(round(base_g * freq * aniso_x)))
        gy = max(2, base_g * freq)
        acc += amp * torus_value_noise(h, w, gx, gy, seed + o * 137)
        norm += amp
        amp *= 0.5
        freq *= 2
    return acc / max(norm, 1e-6)


def blur_3x3(rgb: np.ndarray, passes: int = 1) -> np.ndarray:
    out = rgb
    for _ in range(passes):
        p = np.pad(out, ((1, 1), (1, 1), (0, 0)), mode="edge")
        out = (
            0.25 * p[1:-1, 1:-1]
            + 0.125 * (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:])
            + 0.0625 * (p[:-2, :-2] + p[:-2, 2:] + p[2:, :-2] + p[2:, 2:])
        )
    return out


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


def dilate_uv_islands(rgb: np.ndarray, mask: np.ndarray, iters: int = 18) -> np.ndarray:
    out = rgb.copy()
    m = mask.copy().astype(np.float32)
    for _ in range(iters):
        if np.all(m > 0.5):
            break
        po = np.pad(out, ((1, 1), (1, 1), (0, 0)), mode="edge")
        pm = np.pad(m, ((1, 1), (1, 1)), mode="edge")
        acc = np.zeros_like(out)
        wsum = np.zeros_like(m)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx == 0 and dy == 0:
                    continue
                nm = pm[1 + dy : 1 + dy + m.shape[0], 1 + dx : 1 + dx + m.shape[1]]
                acc += po[1 + dy : 1 + dy + m.shape[0], 1 + dx : 1 + dx + m.shape[1], :] * nm[:, :, None]
                wsum += nm
        fill = (m < 0.5) & (wsum > 0.5)
        out[fill] = acc[fill] / wsum[fill, None]
        m[fill] = 1.0
    return out


def rgb_to_hsv(rgb: np.ndarray):
    r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
    cmax = np.maximum(np.maximum(r, g), b)
    cmin = np.minimum(np.minimum(r, g), b)
    delta = cmax - cmin
    h = np.zeros_like(cmax)
    nz = delta > 1e-5
    mr = nz & (cmax == r)
    mg = nz & (cmax == g)
    mb = nz & (cmax == b)
    h[mr] = ((g[mr] - b[mr]) / delta[mr]) % 6.0
    h[mg] = ((b[mg] - r[mg]) / delta[mg]) + 2.0
    h[mb] = ((r[mb] - g[mb]) / delta[mb]) + 4.0
    h = (h / 6.0) % 1.0
    s = np.where(cmax > 1e-5, delta / np.maximum(cmax, 1e-5), 0.0)
    return h, s, cmax


def hex_rgba(hx: str, a: float = 1.0):
    hx = hx.lstrip("#")
    return (int(hx[0:2], 16) / 255.0, int(hx[2:4], 16) / 255.0, int(hx[4:6], 16) / 255.0, a)


# ---------------------------------------------------------------------------
# 1. Atlas Upgraders (1024x1024, UV-preserving, zero 4x4 blocks, dilated seams)
# ---------------------------------------------------------------------------

def upgrade_atlas(src_path: pathlib.Path, mode: str) -> np.ndarray:
    raw = load_rgba(src_path)
    rgb0 = raw[:, :, :3]
    # Detect UV island mask cleanly before upscaling (keep Lenteru pupils inside mask via hole check)
    orig_mask = np.max(rgb0, axis=2) > 0.015
    # Fill tiny 1-2px enclosed dark spots (e.g. eye pupils) so dilation doesn't erase them
    pm = np.pad(orig_mask.astype(np.float32), 2, mode="constant")
    nbr = pm[:-4, 2:-2] + pm[4:, 2:-2] + pm[2:-2, :-4] + pm[2:-2, 4:]
    orig_mask = orig_mask | (nbr >= 3.5)

    # Dilate seams FIRST at native res (removes black fringe during upscale!)
    dil0 = dilate_uv_islands(rgb0, orig_mask, iters=16)
    # Upscale 512 -> 1024 cleanly
    S = 1024
    rgb = resize_bilinear(dil0, S, S)
    # Smooth painterly bilateral + subtle edge sharpen
    sm = bilateral_3x3(rgb, 0.095)
    sm = bilateral_3x3(sm, 0.075)
    rgb = np.clip(sm + (rgb - sm) * 0.78, 0.0, 1.0)

    hue, sat, val = rgb_to_hsv(rgb)
    luma = 0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]

    # Smooth continuous multi-scale procedural painterly patterns (zero pixel blocks!)
    leaf_broad = torus_fbm(S, S, 18, 4, seed=101)
    leaf_tuft = torus_fbm(S, S, 48, 3, seed=202)
    # Scalloped curved leaf-dab ridges
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    dab_wave = 0.5 + 0.5 * np.sin((xx * 0.14 + leaf_broad * 6.0)) * np.cos((yy * 0.18 + leaf_tuft * 5.0))
    # Flowing vertical wood-grain ridges (stretched vertically)
    bark_warp = torus_fbm(S, S, 10, 3, seed=303) * 14.0
    bark_lines = 0.5 + 0.5 * np.sin((xx * 0.34 + bark_warp) + torus_fbm(S, S, 24, 3, seed=304) * 3.2)
    bark_fine = torus_fbm(S, S, 36, 3, seed=305, aniso_x=3.0)
    # Stone painterly grain
    stone_n = torus_fbm(S, S, 20, 4, seed=404)
    stone_speck = torus_fbm(S, S, 72, 2, seed=405)
    # Subtle soft brush stroke sweep
    brush = torus_fbm(S, S, 32, 3, seed=505, aniso_x=0.55) - 0.5

    # Soft color-region masks
    m_green = smoothstep(0.20, 0.25, hue) * (1.0 - smoothstep(0.47, 0.54, hue)) * smoothstep(0.16, 0.28, sat)
    m_brown = (
        (smoothstep(0.02, 0.055, hue) * (1.0 - smoothstep(0.115, 0.155, hue)))
        * smoothstep(0.18, 0.32, sat)
        * smoothstep(0.10, 0.22, val)
    )
    m_yellow = smoothstep(0.125, 0.155, hue) * (1.0 - smoothstep(0.195, 0.225, hue)) * smoothstep(0.65, 0.85, sat) * smoothstep(0.75, 0.90, val)
    m_gray = (1.0 - smoothstep(0.09, 0.19, sat)) * smoothstep(0.22, 0.35, val) * (1.0 - smoothstep(0.78, 0.90, val))

    out = rgb.copy()

    if mode in ("tree", "props"):
        # 1) Foliage: layered sunlit yellow-green tips + rich cool emerald shadows
        fol_hi = np.clip((dab_wave * 0.65 + leaf_tuft * 0.35 - 0.42) * 1.9, 0.0, 1.0)
        fol_lo = np.clip((0.46 - (leaf_broad * 0.6 + dab_wave * 0.4)) * 1.8, 0.0, 1.0)
        hi_col = np.array([[[0.78, 0.95, 0.34]]], dtype=np.float32)
        lo_col = np.array([[[0.12, 0.42, 0.30]]], dtype=np.float32)
        mg = m_green[:, :, None]
        strength = 0.28 if mode == "tree" else 0.24
        out = out * (1.0 - mg * fol_hi[:, :, None] * strength) + hi_col * (mg * fol_hi[:, :, None] * strength)
        out = out * (1.0 - mg * fol_lo[:, :, None] * (strength * 0.95)) + lo_col * (mg * fol_lo[:, :, None] * (strength * 0.95))

        # 2) Bark/wood: stylized vertical grooves + warm sunlit ridge crests
        # On props, avoid over-striping the bright cream stump top rings (keep rings clean!)
        mb = m_brown[:, :, None]
        if mode == "props":
            mb = mb * (1.0 - smoothstep(0.56, 0.72, val)[:, :, None])
        ridge = (bark_lines * 0.65 + bark_fine * 0.35) - 0.5
        groove_dark = np.array([[[0.22, 0.12, 0.08]]], dtype=np.float32)
        ridge_warm = np.array([[[0.66, 0.43, 0.27]]], dtype=np.float32)
        d_mask = np.clip(-ridge * 2.1, 0.0, 1.0)[:, :, None] * mb
        h_mask = np.clip(ridge * 1.9, 0.0, 1.0)[:, :, None] * mb
        out = out * (1.0 - d_mask * 0.36) + groove_dark * (d_mask * 0.36)
        out = out * (1.0 - h_mask * 0.22) + ridge_warm * (h_mask * 0.22)

        # 3) Rocks (props): warm/cool stylized facets + soft moss speckles
        if mode == "props":
            mk = m_gray[:, :, None]
            st_hi = np.clip((stone_n - 0.52) * 2.6, 0.0, 1.0)[:, :, None] * mk
            st_lo = np.clip((0.46 - stone_n) * 2.6, 0.0, 1.0)[:, :, None] * mk
            out = out * (1.0 - st_hi * 0.24) + np.array([[[0.82, 0.80, 0.75]]], dtype=np.float32) * (st_hi * 0.24)
            out = out * (1.0 - st_lo * 0.30) + np.array([[[0.32, 0.36, 0.42]]], dtype=np.float32) * (st_lo * 0.30)
            out += (stone_speck[:, :, None] - 0.5) * 0.045 * mk

        # 4) Replace harsh pure neon yellow rings/lanterns with cozy honey-amber storybook gold
        my = m_yellow[:, :, None]
        gold = np.array([[[0.96, 0.68, 0.16]]], dtype=np.float32) * (0.90 + 0.16 * leaf_broad[:, :, None])
        out = out * (1.0 - my * 0.72) + gold * (my * 0.72)

    elif mode == "lenteru":
        # Gentle refined wood-feather brush grain on brown body; preserve crisp eyes, face, & chest lattice
        mb = m_brown[:, :, None] * (1.0 - smoothstep(0.62, 0.78, val)[:, :, None])
        feather = (bark_lines * 0.55 + bark_fine * 0.45) - 0.5
        out += feather[:, :, None] * 0.085 * mb
        # Enrich leaf cap greens softly
        mg = m_green[:, :, None]
        out += (dab_wave[:, :, None] - 0.5) * 0.09 * mg
        # Keep crisp pure-white eye catchlights & deep-black pupils untouched
        keep = np.clip(np.maximum((luma - 0.86) / 0.08, (0.12 - luma) / 0.08), 0.0, 1.0)[:, :, None]
        out = out * (1.0 - keep) + rgb * keep

    # Gentle cohesive storybook color grade + crisp unsharp mask + soft brush sweep
    out_l = 0.299 * out[:, :, 0:1] + 0.587 * out[:, :, 1:2] + 0.114 * out[:, :, 2:3]
    out = out_l + (out - out_l) * (1.14 if mode != "lenteru" else 1.08)
    out += brush[:, :, None] * 0.022
    hi = np.clip((out_l - 0.50) / 0.50, 0.0, 1.0)
    out = out * (1.0 + hi * np.array([[[0.03, 0.012, -0.028]]], dtype=np.float32))
    # Subtle micro-crispness
    blurred = blur_3x3(out, 1)
    out = np.clip(out + (out - blurred) * 0.35, 0.0, 1.0)

    if mode == "lenteru":
        keep = np.clip(np.maximum((luma - 0.88) / 0.07, (0.10 - luma) / 0.07), 0.0, 1.0)[:, :, None]
        out = out * (1.0 - keep) + rgb * keep

    # Re-ensure dilated mask cleanly covers 100% (alpha=1)
    rgba = np.ones((S, S, 4), dtype=np.float32)
    rgba[:, :, :3] = out
    return rgba


# ---------------------------------------------------------------------------
# 2. Brand-new 1024x1024 Seamless Hand-Painted Sunlit Meadow Ground
# ---------------------------------------------------------------------------

def build_seamless_meadow(S: int = 1024) -> np.ndarray:
    broad = torus_fbm(S, S, 4, 4, seed=701)
    mid = torus_fbm(S, S, 12, 3, seed=702)
    fine = torus_fbm(S, S, 36, 3, seed=703)
    dapple = torus_fbm(S, S, 3, 2, seed=704)

    # Rich vibrant sunlit storybook greens (no muddy olive, no radial vignette!)
    c_deep = np.array([0.22, 0.56, 0.25], dtype=np.float32)
    c_mid = np.array([0.36, 0.72, 0.30], dtype=np.float32)
    c_warm = np.array([0.55, 0.84, 0.32], dtype=np.float32)
    c_sun = np.array([0.74, 0.92, 0.40], dtype=np.float32)

    t1 = smoothstep(0.28, 0.72, broad * 0.7 + mid * 0.3)[:, :, None]
    rgb = c_deep * (1.0 - t1) + c_mid * t1
    t2 = smoothstep(0.42, 0.78, mid * 0.65 + fine * 0.35)[:, :, None]
    rgb = rgb * (1.0 - t2 * 0.68) + c_warm * (t2 * 0.68)
    ts = smoothstep(0.56, 0.82, dapple)[:, :, None]
    rgb = rgb * (1.0 - ts * 0.34) + c_sun * (ts * 0.34)

    # Subtle directional painterly grass-stroke texture
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    stroke = torus_fbm(S, S, 28, 2, seed=705, aniso_x=2.4)
    rgb += (stroke[:, :, None] - 0.5) * 0.065

    # Helper: stamp anti-aliased patch with wrap-around (torus seamless!)
    def stamp_ellipse_wrap(cx, cy, rx, ry, ang, col, alpha):
        rad = int(math.ceil(max(rx, ry) + 2.0))
        dy = np.arange(-rad, rad + 1, dtype=np.float32)[:, None]
        dx = np.arange(-rad, rad + 1, dtype=np.float32)[None, :]
        ca, sa = math.cos(ang), math.sin(ang)
        u = (dx * ca + dy * sa) / max(rx, 0.5)
        v = (-dx * sa + dy * ca) / max(ry, 0.5)
        dist = np.sqrt(u * u + v * v)
        cov = np.clip((1.0 - dist) * min(rx, ry) * 0.9, 0.0, 1.0) * alpha
        iy = (np.arange(int(round(cy)) - rad, int(round(cy)) + rad + 1) % S)[:, None]
        ix = (np.arange(int(round(cx)) - rad, int(round(cx)) + rad + 1) % S)[None, :]
        c = np.array(col, dtype=np.float32)[None, None, :]
        rgb[iy, ix] = rgb[iy, ix] * (1.0 - cov[:, :, None]) + c * cov[:, :, None]

    rng = np.random.default_rng(777)

    # Soft painterly clover / darker leaf patches (90)
    for _ in range(95):
        cx, cy = rng.uniform(0, S), rng.uniform(0, S)
        r = rng.uniform(10, 22)
        col = (0.20 + rng.uniform(0, 0.06), 0.52 + rng.uniform(0, 0.08), 0.22 + rng.uniform(0, 0.04))
        for k in range(3):
            a = k * 2.094 + rng.uniform(-0.3, 0.3)
            stamp_ellipse_wrap(cx + math.cos(a) * r * 0.45, cy + math.sin(a) * r * 0.45, r * 0.52, r * 0.42, a, col, 0.28)

    # Crisp hand-painted grass-blade tufts (420 clusters, 3 blades each!)
    blade_cols = [
        (0.18, 0.48, 0.22),
        (0.26, 0.60, 0.25),
        (0.46, 0.78, 0.28),
        (0.66, 0.88, 0.34),
    ]
    for _ in range(420):
        cx, cy = rng.uniform(0, S), rng.uniform(0, S)
        sc = rng.uniform(0.75, 1.45)
        # tiny soft ground shadow under tuft
        stamp_ellipse_wrap(cx, cy + 4 * sc, 9 * sc, 3.2 * sc, 0.0, (0.14, 0.38, 0.17), 0.24)
        base_ci = int(rng.integers(0, len(blade_cols)))
        for b in (-1, 0, 1):
            ang = b * 0.42 + rng.uniform(-0.12, 0.12)
            bh = (11.0 if b == 0 else 8.5) * sc
            bw = 2.6 * sc
            col = blade_cols[min(len(blade_cols) - 1, base_ci + (1 if b == 0 else 0))]
            stamp_ellipse_wrap(cx + b * 4.5 * sc, cy - bh * 0.38, bw, bh * 0.58, ang, col, 0.62)

    # Delicate tiny storybook wildflowers (48 — cream daisies, buttercups, sky-blue, soft pink)
    petal_palettes = [
        ((1.00, 0.99, 0.92), (1.00, 0.78, 0.18)),
        ((1.00, 0.92, 0.42), (0.96, 0.60, 0.14)),
        ((0.72, 0.90, 1.00), (1.00, 0.86, 0.28)),
        ((1.00, 0.78, 0.86), (1.00, 0.88, 0.32)),
    ]
    for _ in range(48):
        cx, cy = rng.uniform(0, S), rng.uniform(0, S)
        pcol, ccol = petal_palettes[int(rng.integers(0, len(petal_palettes)))]
        fr = rng.uniform(3.4, 5.6)
        stamp_ellipse_wrap(cx, cy + 2.0, fr * 1.4, fr * 1.1, 0.0, (0.16, 0.42, 0.19), 0.30)
        for k in range(5):
            a = k * (2.0 * math.pi / 5.0) + rng.uniform(-0.1, 0.1)
            stamp_ellipse_wrap(cx + math.cos(a) * fr * 0.72, cy + math.sin(a) * fr * 0.72, fr * 0.52, fr * 0.40, a, pcol, 0.92)
        stamp_ellipse_wrap(cx, cy, fr * 0.42, fr * 0.42, 0.0, ccol, 0.98)

    rgba = np.ones((S, S, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    return rgba


# ---------------------------------------------------------------------------
# 3. 512x512 Soft-Edged Hand-Painted Warm Dirt & Pebble Stepping Disc
# ---------------------------------------------------------------------------

def build_dirt_path_disc(S: int = 512) -> np.ndarray:
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    nx = (xx / S) * 2.0 - 1.0
    ny = (yy / S) * 2.0 - 1.0
    r = np.sqrt(nx * nx + ny * ny)
    edge_n = torus_fbm(S, S, 5, 3, seed=808)
    grain = torus_fbm(S, S, 18, 3, seed=809)

    c_center = np.array([0.89, 0.75, 0.50], dtype=np.float32)
    c_edge = np.array([0.74, 0.58, 0.36], dtype=np.float32)
    t = smoothstep(0.15, 0.78, r)[:, :, None]
    rgb = c_center * (1.0 - t) + c_edge * t
    rgb += (grain[:, :, None] - 0.5) * 0.09

    # Subtle cute rounded pebbles
    rng = np.random.default_rng(812)
    for _ in range(38):
        ang = rng.uniform(0, 2 * math.pi)
        dist = rng.uniform(0.05, 0.68)
        px = (0.5 + math.cos(ang) * dist * 0.5) * S
        py = (0.5 + math.sin(ang) * dist * 0.5) * S
        rx = rng.uniform(5.0, 13.0)
        ry = rx * rng.uniform(0.65, 0.92)
        d = np.sqrt(((xx - px) / rx) ** 2 + ((yy - py) / ry) ** 2)
        cov = np.clip((1.0 - d) * 3.5, 0.0, 1.0)
        pcol = np.array([0.82, 0.74, 0.58], dtype=np.float32) * rng.uniform(0.86, 1.08)
        rgb = rgb * (1.0 - cov[:, :, None] * 0.55) + pcol * (cov[:, :, None] * 0.55)

    # Organic feathered alpha border so overlapping discs blend into a winding footpath
    alpha = 1.0 - smoothstep(0.58, 0.90, r + (edge_n - 0.5) * 0.22)
    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(rgb, 0.0, 1.0)
    rgba[:, :, 3] = alpha
    return rgba


# ---------------------------------------------------------------------------
# 4. Crisp 256x256 Vector-SDF Storybook Object & UI Icons
# ---------------------------------------------------------------------------

class Canvas:
    def __init__(self, size: int = 256):
        self.s = size
        self.buf = np.zeros((size, size, 4), dtype=np.float32)
        g = np.linspace(-1.0, 1.0, size, dtype=np.float32)
        self.x, self.y = np.meshgrid(g, g)
        self.px = 2.0 / size

    def over(self, mask: np.ndarray, col):
        a = np.clip(mask, 0.0, 1.0) * col[3]
        da = self.buf[:, :, 3]
        oa = a + da * (1.0 - a)
        safe = np.maximum(oa, 1e-6)[:, :, None]
        c = np.array(col[:3], dtype=np.float32)[None, None, :]
        self.buf[:, :, :3] = (c * a[:, :, None] + self.buf[:, :, :3] * (da * (1.0 - a))[:, :, None]) / safe
        self.buf[:, :, 3] = oa

    def fill_sdf(self, d: np.ndarray, col, aa: float = 1.3):
        cov = np.clip(0.5 - d / (self.px * aa), 0.0, 1.0)
        self.over(cov, col)

    def fill_and_stroke(self, d: np.ndarray, fill, stroke="#1F2D4D", sw: float = 0.036):
        self.fill_sdf(d - sw, hex_rgba(stroke) if isinstance(stroke, str) else stroke)
        self.fill_sdf(d, hex_rgba(fill) if isinstance(fill, str) else fill)

    def circle(self, cx, cy, r):
        return np.sqrt((self.x - cx) ** 2 + (self.y - cy) ** 2) - r

    def ellipse(self, cx, cy, rx, ry, ang: float = 0.0):
        dx, dy = self.x - cx, self.y - cy
        ca, sa = math.cos(ang), math.sin(ang)
        u = (dx * ca + dy * sa) / rx
        v = (-dx * sa + dy * ca) / ry
        return (np.sqrt(u * u + v * v) - 1.0) * min(rx, ry)

    def rbox(self, cx, cy, hx, hy, r, ang: float = 0.0):
        dx, dy = self.x - cx, self.y - cy
        ca, sa = math.cos(ang), math.sin(ang)
        u, v = dx * ca + dy * sa, -dx * sa + dy * ca
        qx = np.abs(u) - (hx - r)
        qy = np.abs(v) - (hy - r)
        return np.sqrt(np.maximum(qx, 0.0) ** 2 + np.maximum(qy, 0.0) ** 2) + np.minimum(np.maximum(qx, qy), 0.0) - r

    def capsule(self, x0, y0, x1, y1, r):
        pax, pay = self.x - x0, self.y - y0
        bax, bay = x1 - x0, y1 - y0
        h = np.clip((pax * bax + pay * bay) / max(bax * bax + bay * bay, 1e-6), 0.0, 1.0)
        return np.sqrt((pax - bax * h) ** 2 + (pay - bay * h) ** 2) - r

    def add_sticker_shadow(self):
        self.fill_sdf(self.ellipse(0.0, 0.72, 0.56, 0.12), (0.12, 0.18, 0.30, 0.18), aa=8.0)

    def add_white_badge(self, bg_hex: str):
        self.fill_sdf(self.circle(0.0, 0.05, 0.88), (0.12, 0.18, 0.30, 0.14), aa=4.0)
        self.fill_sdf(self.circle(0.0, 0.0, 0.88), hex_rgba("#FFFFFF"))
        self.fill_sdf(self.circle(0.0, 0.0, 0.80), hex_rgba(bg_hex))


def smin(a, b, k=0.14):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0.0, 1.0)
    return b * (1.0 - h) + a * h - k * h * (1.0 - h)


def make_icon_apple():
    c = Canvas()
    c.add_white_badge("#FFF6DC")
    c.add_sticker_shadow()
    # Stem
    c.fill_and_stroke(c.capsule(0.0, -0.34, 0.06, -0.60, 0.055), "#7B4A2A", sw=0.03)
    # Leaf
    c.fill_and_stroke(c.ellipse(0.24, -0.50, 0.22, 0.11, -0.42), "#49C057", sw=0.03)
    # Apple body (two smooth-blended lobes)
    d = smin(c.ellipse(-0.18, 0.14, 0.38, 0.46, 0.08), c.ellipse(0.18, 0.14, 0.38, 0.46, -0.08), 0.14)
    c.fill_and_stroke(d, "#F03E47", sw=0.038)
    # Warm lower shade
    c.fill_sdf(np.maximum(d, -(c.y - 0.30)), (0.72, 0.08, 0.14, 0.28), aa=10.0)
    # Gloss highlight
    c.fill_sdf(c.ellipse(-0.26, -0.02, 0.10, 0.20, 0.32), (1.0, 1.0, 1.0, 0.62), aa=2.0)
    c.fill_sdf(c.circle(-0.19, 0.24, 0.045), (1.0, 1.0, 1.0, 0.55))
    return c.buf


def make_icon_ball():
    c = Canvas()
    c.add_white_badge("#E5F5FF")
    c.add_sticker_shadow()
    d = c.circle(0.0, 0.06, 0.58)
    c.fill_and_stroke(d, "#FFFDF7", sw=0.038)
    # Colorful stripes clipped to ball
    c.fill_sdf(np.maximum(d, c.circle(-0.52, -0.18, 0.54)), hex_rgba("#FF5964"))
    c.fill_sdf(np.maximum(d, c.circle(0.56, 0.10, 0.56)), hex_rgba("#38BDF8"))
    c.fill_sdf(np.maximum(d, c.circle(-0.08, 0.66, 0.48)), hex_rgba("#FFB800"))
    c.fill_and_stroke(c.circle(0.02, -0.04, 0.14), "#FFFFFF", sw=0.03)
    c.fill_sdf(c.ellipse(-0.22, -0.22, 0.16, 0.09, -0.55), (1.0, 1.0, 1.0, 0.62), aa=2.0)
    return c.buf


def make_icon_cup():
    c = Canvas()
    c.add_white_badge("#E6FAF4")
    c.add_sticker_shadow()
    # Handle ring
    dh = np.abs(c.circle(0.38, 0.10, 0.20)) - 0.065
    c.fill_and_stroke(dh, "#22B8A6", sw=0.032)
    # Saucer
    c.fill_and_stroke(c.ellipse(0.0, 0.54, 0.56, 0.10), "#FFB800", sw=0.032)
    # Cup body
    db = c.rbox(-0.02, 0.12, 0.42, 0.36, 0.16)
    c.fill_and_stroke(db, "#22B8A6", sw=0.038)
    c.fill_sdf(c.ellipse(-0.02, -0.20, 0.40, 0.08), hex_rgba("#7CE8D8"))
    c.fill_sdf(c.ellipse(-0.02, -0.20, 0.32, 0.055), hex_rgba("#7B4A2A"))
    # Cute star/dot & shine
    c.fill_sdf(c.circle(-0.02, 0.16, 0.11), hex_rgba("#FFE066"))
    c.fill_sdf(c.ellipse(-0.26, 0.10, 0.055, 0.18, 0.0), (1.0, 1.0, 1.0, 0.48), aa=2.0)
    # Cozy steam curls
    c.fill_sdf(c.capsule(-0.14, -0.36, -0.10, -0.54, 0.03), (1.0, 1.0, 1.0, 0.85))
    c.fill_sdf(c.capsule(0.08, -0.38, 0.12, -0.58, 0.03), (1.0, 1.0, 1.0, 0.85))
    return c.buf


def make_icon_leaf():
    c = Canvas()
    c.add_white_badge("#FFF8E0")
    c.add_sticker_shadow()
    # Stem
    c.fill_and_stroke(c.capsule(-0.52, 0.50, -0.22, 0.22, 0.045), "#6D4C2F", sw=0.03)
    # Pointed leaf (intersection of two big circles)
    d = np.maximum(c.circle(-0.22, -0.26, 0.78), c.circle(0.32, 0.28, 0.78))
    c.fill_and_stroke(d, "#38B84E", sw=0.038)
    # Sunlit upper half
    c.fill_sdf(np.maximum(d, c.x + c.y - 0.02), hex_rgba("#8AE64B", 0.58), aa=2.0)
    # Veins
    c.fill_sdf(c.capsule(-0.34, 0.34, 0.36, -0.36, 0.028), hex_rgba("#1E6B2C"))
    c.fill_sdf(c.capsule(-0.08, 0.08, -0.10, -0.22, 0.020), hex_rgba("#1E6B2C"))
    c.fill_sdf(c.capsule(0.10, -0.10, 0.34, -0.08, 0.020), hex_rgba("#1E6B2C"))
    c.fill_sdf(c.capsule(-0.06, 0.06, 0.20, 0.10, 0.020), hex_rgba("#1E6B2C"))
    return c.buf


def make_icon_bucket():
    c = Canvas()
    c.add_white_badge("#FFF0E5")
    c.add_sticker_shadow()
    # Wire handle arc above rim
    dh = np.maximum(np.abs(c.circle(0.0, -0.14, 0.44)) - 0.04, c.y + 0.16)
    c.fill_and_stroke(dh, "#FFB800", sw=0.028)
    # Tapered bucket body
    half_w = 0.44 - (c.y + 0.16) * 0.14
    db = np.maximum(np.abs(c.x) - half_w, np.abs(c.y - 0.20) - 0.38)
    db = smin(db, c.rbox(0.0, 0.20, 0.38, 0.36, 0.10), 0.06)
    c.fill_and_stroke(db, "#3B9EFF", sw=0.038)
    # Yellow stripe
    c.fill_sdf(np.maximum(db, np.abs(c.y - 0.24) - 0.10), hex_rgba("#FFD166"))
    # Rim
    c.fill_and_stroke(c.rbox(0.0, -0.16, 0.50, 0.085, 0.065), "#FF6B6B", sw=0.034)
    c.fill_sdf(c.ellipse(-0.22, 0.22, 0.055, 0.22, -0.10), (1.0, 1.0, 1.0, 0.45), aa=2.0)
    return c.buf


def make_icon_cat():
    c = Canvas()
    c.add_white_badge("#F3E8FF")
    c.add_sticker_shadow()
    # Pointy ears
    el = c.ellipse(-0.36, -0.36, 0.20, 0.30, -0.38)
    er = c.ellipse(0.36, -0.36, 0.20, 0.30, 0.38)
    head = c.ellipse(0.0, 0.08, 0.54, 0.46)
    d = smin(head, np.minimum(el, er), 0.08)
    c.fill_and_stroke(d, "#FF9F43", sw=0.038)
    # Inner pink ears
    c.fill_sdf(c.ellipse(-0.36, -0.36, 0.10, 0.16, -0.38), hex_rgba("#FFB3C6"))
    c.fill_sdf(c.ellipse(0.36, -0.36, 0.10, 0.16, 0.38), hex_rgba("#FFB3C6"))
    # Cream muzzle
    c.fill_sdf(c.ellipse(0.0, 0.22, 0.26, 0.18), hex_rgba("#FFF5E4"))
    # Eyes
    for sx in (-0.20, 0.20):
        c.fill_sdf(c.circle(sx, 0.02, 0.085), hex_rgba("#1F2D4D"))
        c.fill_sdf(c.circle(sx - 0.028, -0.008, 0.032), hex_rgba("#FFFFFF"))
    # Nose & rosy cheeks
    c.fill_sdf(c.ellipse(0.0, 0.15, 0.07, 0.05), hex_rgba("#FF6B8B"))
    c.fill_sdf(c.ellipse(-0.34, 0.16, 0.09, 0.055), hex_rgba("#FF6B8B", 0.42))
    c.fill_sdf(c.ellipse(0.34, 0.16, 0.09, 0.055), hex_rgba("#FF6B8B", 0.42))
    # Whiskers
    for sy in (0.14, 0.24):
        c.fill_sdf(c.capsule(-0.30, sy, -0.58, sy - 0.03, 0.018), hex_rgba("#1F2D4D"))
        c.fill_sdf(c.capsule(0.30, sy, 0.58, sy - 0.03, 0.018), hex_rgba("#1F2D4D"))
    return c.buf


def make_icon_duck():
    c = Canvas()
    c.add_white_badge("#E0F2FE")
    c.add_sticker_shadow()
    body = c.ellipse(-0.08, 0.30, 0.48, 0.32)
    head = c.circle(0.18, -0.14, 0.32)
    d = smin(body, head, 0.12)
    c.fill_and_stroke(d, "#FFD43B", sw=0.038)
    # Wing
    c.fill_and_stroke(c.ellipse(-0.14, 0.32, 0.24, 0.14, -0.22), "#FFC017", sw=0.03)
    # Orange bill
    c.fill_and_stroke(c.ellipse(0.50, -0.10, 0.18, 0.095, 0.08), "#FF7A1A", sw=0.032)
    # Eye & cheek
    c.fill_sdf(c.circle(0.24, -0.20, 0.07), hex_rgba("#1F2D4D"))
    c.fill_sdf(c.circle(0.22, -0.22, 0.026), hex_rgba("#FFFFFF"))
    c.fill_sdf(c.ellipse(0.16, -0.06, 0.075, 0.045), hex_rgba("#FF6B8B", 0.45))
    return c.buf


def make_icon_egg():
    c = Canvas()
    c.add_white_badge("#E8F8EE")
    c.add_sticker_shadow()
    # Egg shape (wider at bottom, gently pointed at top)
    rx = 0.46 * (1.0 + 0.18 * c.y)
    d = (np.sqrt((c.x / np.maximum(rx, 0.1)) ** 2 + ((c.y - 0.06) / 0.56) ** 2) - 1.0) * 0.44
    c.fill_and_stroke(d, "#FFF4DB", sw=0.038)
    # Soft pastel polka speckles
    for sx, sy, sr, hx in [(-0.18, -0.14, 0.085, "#A5B4FC"), (0.16, -0.02, 0.095, "#F9A8D4"), (-0.08, 0.26, 0.105, "#6EE7B7"), (0.22, 0.30, 0.07, "#FCD34D")]:
        c.fill_sdf(np.maximum(d, c.circle(sx, sy, sr)), hex_rgba(hx, 0.85))
    c.fill_sdf(c.ellipse(-0.20, -0.18, 0.07, 0.16, 0.28), (1.0, 1.0, 1.0, 0.65), aa=2.0)
    return c.buf


def make_icon_speaker():
    c = Canvas(128)
    c.fill_and_stroke(c.rbox(-0.32, 0.0, 0.20, 0.22, 0.06), "#FFFFFF", stroke="#1F2D4D", sw=0.05)
    cone = np.maximum(c.x - 0.14, np.maximum(-(c.x + 0.30), np.abs(c.y) - (0.16 + (c.x + 0.30) * 0.85)))
    c.fill_and_stroke(cone, "#FFFFFF", stroke="#1F2D4D", sw=0.05)
    for r in (0.34, 0.54):
        arc = np.maximum(np.abs(c.circle(0.08, 0.0, r)) - 0.055, np.maximum(-(c.x - 0.24), np.abs(c.y) - r * 0.72))
        c.fill_sdf(arc, hex_rgba("#FFFFFF"))
    return c.buf


def make_icon_play():
    c = Canvas(128)
    tri = np.maximum(-(c.x + 0.42), np.abs(c.y) - (0.52 - (c.x + 0.42) * 0.52))
    c.fill_and_stroke(tri - 0.06, "#1F2D4D", stroke="#FFFFFF", sw=0.06)
    return c.buf


def make_icon_compass():
    c = Canvas(128)
    c.fill_and_stroke(c.circle(0.0, 0.0, 0.72), "#FFF9E6", stroke="#1F2D4D", sw=0.07)
    n_up = np.maximum(c.y, np.abs(c.x) - (0.24 * (1.0 + c.y / 0.52)))
    c.fill_sdf(n_up, hex_rgba("#FF5964"))
    n_dn = np.maximum(-c.y, np.abs(c.x) - (0.24 * (1.0 - c.y / 0.52)))
    c.fill_sdf(n_dn, hex_rgba("#38BDF8"))
    c.fill_sdf(c.circle(0.0, 0.0, 0.12), hex_rgba("#1F2D4D"))
    return c.buf


def main():
    with tempfile.TemporaryDirectory(prefix="eir_tex_v2_") as td:
        tmp = pathlib.Path(td)
        for name, mode in [
            ("T_PROP_W01_Tree_Albedo.png", "tree"),
            ("T_PROP_W01_Props_Albedo.png", "props"),
            ("T_SUP_W01_A_Albedo.png", "lenteru"),
        ]:
            src = extract_git_base(name, tmp)
            rgba = upgrade_atlas(src, mode)
            dst_art, dst_unity = ATLAS_DESTS[name]
            save_rgba(rgba, dst_art)
            dst_unity.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(dst_art, dst_unity)
            print(f"[ATLAS_V2] {name} 1024x1024 -> {dst_art.stat().st_size} B (from {src.name})")

    meadow = build_seamless_meadow(1024)
    g_art = ART_SRC / "environments/w01_props/T_W01_Clearing_Ground.png"
    g_unity = UNITY_ART / "Environments/W01_Props/Textures/T_W01_Clearing_Ground.png"
    save_rgba(meadow, g_art)
    shutil.copy2(g_art, g_unity)
    print(f"[GROUND_V2] T_W01_Clearing_Ground.png 1024x1024 seamless -> {g_art.stat().st_size} B")

    dirt = build_dirt_path_disc(512)
    d_art = ART_SRC / "environments/w01_props/T_W01_Dirt_Path.png"
    d_res = UNITY_RES / "Textures/T_W01_Dirt_Path.png"
    save_rgba(dirt, d_art)
    d_res.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(d_art, d_res)
    print(f"[PATH_V2] T_W01_Dirt_Path.png 512x512 -> {d_art.stat().st_size} B")

    icons = {
        "OBJ_APPLE": make_icon_apple,
        "OBJ_BALL": make_icon_ball,
        "OBJ_CUP": make_icon_cup,
        "OBJ_LEAF": make_icon_leaf,
        "OBJ_BUCKET": make_icon_bucket,
        "OBJ_CAT": make_icon_cat,
        "OBJ_DUCK": make_icon_duck,
        "OBJ_EGG": make_icon_egg,
        "ICO_SPEAKER": make_icon_speaker,
        "ICO_PLAY": make_icon_play,
        "ICO_COMPASS": make_icon_compass,
    }
    ico_dir = UNITY_RES / "Icons"
    ico_dir.mkdir(parents=True, exist_ok=True)
    for k, fn in icons.items():
        p = ico_dir / f"{k}.png"
        save_rgba(fn(), p)
        print(f"[ICON_V2] {p.name} -> {p.stat().st_size} B")

    print("[PASS] upgrade_m4_textures_v2 complete.")


if __name__ == "__main__":
    main()
