"""EIRANIA — 1024x1024 Dedicated-Tile Hand-Painted Albedo Atlas Generator for 4 V2 Main Characters.

Runs inside Blender 4.5.10 LTS bundled Python (`bpy` + `numpy`, zero `pip install`).
Every UV region has its own padded tile with crisp anti-aliased SDF art, fabric grain,
and character-specific Nusantara details (IB1 tenun vest + striped shirt + goggles lens,
IB3 golden-embroidered koko + navy peci, IG1 coral-berry jacket + polka-dot bow,
IG3 batik-hem teal tunic + mustard bergo drape).

Shared `TILES` dict is imported directly by `build_v2_main_characters.py` in Blender UV
coordinates (origin = bottom-left, [0, 1] x [0, 1]).
"""

import math
import pathlib

import bpy
import numpy as np

# Blender UV space: (u0, v0, u1, v1), v=0 bottom, v=1 top. Padded ~20px from neighbors.
TILES = {
    "skin":        (0.02, 0.52, 0.48, 0.98),
    "skin_plain":  (0.02, 0.36, 0.16, 0.48),
    "eyelid":      (0.02, 0.21, 0.16, 0.33),
    "eye":         (0.52, 0.77, 0.73, 0.98),
    "hair":        (0.77, 0.77, 0.98, 0.98),
    "shirt":       (0.52, 0.52, 0.73, 0.73),
    "outer":       (0.52, 0.27, 0.98, 0.48),
    "pants":       (0.19, 0.27, 0.48, 0.48),
    "pants2":      (0.19, 0.19, 0.48, 0.24),
    "shoe":        (0.02, 0.02, 0.23, 0.17),
    "shoe_accent": (0.26, 0.02, 0.39, 0.17),
    "brow":        (0.42, 0.02, 0.48, 0.17),
    "headwear":    (0.52, 0.02, 0.73, 0.23),
    "gold":        (0.77, 0.02, 0.86, 0.11),
    "leather":     (0.89, 0.02, 0.98, 0.11),
    "dial":        (0.77, 0.14, 0.86, 0.23),
    "lip":         (0.89, 0.14, 0.93, 0.23),
    "mouth_in":    (0.95, 0.14, 0.98, 0.23),
}


def hex_rgb(hx: str):
    hx = hx.lstrip("#")
    return np.array([int(hx[0:2], 16), int(hx[2:4], 16), int(hx[4:6], 16)], dtype=np.float32) / 255.0


def smoothstep(e0: float, e1: float, x: np.ndarray) -> np.ndarray:
    t = np.clip((x - e0) / max(e1 - e0, 1e-6), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def value_noise(h: int, w: int, gx: int, gy: int, seed: int) -> np.ndarray:
    rng = np.random.default_rng(seed)
    grid = rng.random((gy, gx), dtype=np.float32)
    ys = np.linspace(0.0, gy, h, endpoint=False, dtype=np.float32)
    xs = np.linspace(0.0, gx, w, endpoint=False, dtype=np.float32)
    y0 = np.floor(ys).astype(np.int32) % gy
    x0 = np.floor(xs).astype(np.int32) % gx
    y1 = (y0 + 1) % gy
    x1 = (x0 + 1) % gx
    fy = ys - np.floor(ys)
    fx = xs - np.floor(xs)
    wy = (fy * fy * (3.0 - 2.0 * fy))[:, None]
    wx = (fx * fx * (3.0 - 2.0 * fx))[None, :]
    n00 = grid[y0[:, None], x0[None, :]]
    n10 = grid[y0[:, None], x1[None, :]]
    n01 = grid[y1[:, None], x0[None, :]]
    n11 = grid[y1[:, None], x1[None, :]]
    return (n00 * (1.0 - wx) + n10 * wx) * (1.0 - wy) + (n01 * (1.0 - wx) + n11 * wx) * wy


def put_tile(atlas: np.ndarray, key: str, fn, pad_px: int = 12):
    """Paints a tile into `atlas` (row 0 = bottom = v=0, row S-1 = top = v=1) with clamped edge padding."""
    S = atlas.shape[0]
    u0, v0, u1, v1 = TILES[key]
    x0 = int(round(u0 * S))
    x1 = int(round(u1 * S))
    y0 = int(round(v0 * S))
    y1 = int(round(v1 * S))
    tw, th = max(1, x1 - x0), max(1, y1 - y0)
    us = np.linspace(0.0, 1.0, tw, dtype=np.float32)
    vs = np.linspace(0.0, 1.0, th, dtype=np.float32)
    U, V = np.meshgrid(us, vs)  # U: left->right, V: bottom->top
    rgb = np.clip(fn(U, V), 0.0, 1.0).astype(np.float32)

    px0 = max(0, x0 - pad_px)
    px1 = min(S, x1 + pad_px)
    py0 = max(0, y0 - pad_px)
    py1 = min(S, y1 + pad_px)
    sx = np.clip(np.arange(px0, px1) - x0, 0, tw - 1)
    sy = np.clip(np.arange(py0, py1) - y0, 0, th - 1)
    atlas[py0:py1, px0:px1] = rgb[sy[:, None], sx[None, :]]


def paint_skin_face(U, V, tone_mid, tone_hi, tone_lo, blush):
    h, w = U.shape
    n = value_noise(h, w, 12, 12, 11) - 0.5
    # Warm sunlit upper-center face, gentle shade toward jaw (v<0.28) & sides
    side = np.abs(U - 0.5) * 2.0
    grad = np.clip((V - 0.18) * 1.15 - side * 0.22, 0.0, 1.0)[:, :, None]
    rgb = tone_lo * (1.0 - grad) + tone_mid * grad
    forehead = np.exp(-(((U - 0.5) / 0.22) ** 2 + ((V - 0.62) / 0.22) ** 2))[:, :, None]
    nose_hi = np.exp(-(((U - 0.5) / 0.07) ** 2 + ((V - 0.42) / 0.07) ** 2))[:, :, None]
    rgb = rgb * (1.0 - forehead * 0.35) + tone_hi * (forehead * 0.35)
    rgb = rgb * (1.0 - nose_hi * 0.30) + tone_hi * (nose_hi * 0.30)
    # Soft rosy toddler blush on both cheeks (aligned with cylindrical atan2 front)
    bl = np.exp(-(((U - 0.425) / 0.042) ** 2 + ((V - 0.39) / 0.048) ** 2))
    br = np.exp(-(((U - 0.575) / 0.042) ** 2 + ((V - 0.39) / 0.048) ** 2))
    bmask = np.clip((bl + br) * 0.52, 0.0, 0.52)[:, :, None]
    rgb = rgb * (1.0 - bmask) + blush * bmask
    # Soft warm shadow right under chin & behind neck
    chin_sh = smoothstep(0.30, 0.05, V)[:, :, None] * 0.35
    rgb = rgb * (1.0 - chin_sh) + tone_lo * chin_sh
    return rgb + n[:, :, None] * 0.014


def paint_eye(U, V):
    dx = (U - 0.5) * 2.0
    dy = (V - 0.5) * 2.0
    r = np.sqrt(dx * dx + dy * dy)
    # Pure white glossy sclera with subtle warm-cool upper-lid shadow
    rgb = np.ones(U.shape + (3,), dtype=np.float32) * hex_rgb("#FCFBF8")
    top_sh = smoothstep(0.25, 0.85, dy)[:, :, None]
    rgb = rgb * (1.0 - top_sh * 0.16) + hex_rgb("#CBD2DE") * (top_sh * 0.16)

    # Dark outer iris limbal ring (huge bright adorable Pixar-style iris)
    iris_m = 1.0 - smoothstep(0.64, 0.69, r)
    iris_col = hex_rgb("#241008")
    # Rich warm dark-chocolate Indonesian iris body
    inner_m = 1.0 - smoothstep(0.54, 0.61, r)
    warm_cres = np.clip((-dy + 0.18) * 0.95, 0.0, 1.0)[:, :, None]
    choc = hex_rgb("#3F1E0E") * (1.0 - warm_cres) + hex_rgb("#824824") * warm_cres
    rgb = rgb * (1.0 - iris_m[:, :, None]) + iris_col * iris_m[:, :, None]
    rgb = rgb * (1.0 - inner_m[:, :, None]) + choc * inner_m[:, :, None]

    # Deep glossy black pupil
    pup_m = 1.0 - smoothstep(0.35, 0.39, r)
    rgb = rgb * (1.0 - pup_m[:, :, None]) + hex_rgb("#0D0806") * pup_m[:, :, None]

    # Two big sparkling white catchlights (upper-left + tiny lower-right)
    c1 = 1.0 - smoothstep(0.145, 0.175, np.sqrt((dx + 0.21) ** 2 + (dy - 0.23) ** 2))
    c2 = 1.0 - smoothstep(0.062, 0.082, np.sqrt((dx - 0.18) ** 2 + (dy + 0.16) ** 2))
    cm = np.clip(c1 + c2, 0.0, 1.0)[:, :, None]
    rgb = rgb * (1.0 - cm) + np.ones_like(rgb) * cm
    return rgb


def paint_hair(U, V):
    h, w = U.shape
    n1 = value_noise(h, w, 24, 6, 31)
    n2 = value_noise(h, w, 48, 10, 32)
    strand = 0.5 + 0.5 * np.sin(U * math.pi * 22.0 + n1 * 4.0)
    base = hex_rgb("#261D19")
    hi = hex_rgb("#4E3B32")
    lo = hex_rgb("#17110E")
    sheen = np.exp(-((V - 0.68) / 0.20) ** 2) * (0.45 + 0.55 * strand)
    rgb = base * (0.85 + 0.25 * n2[:, :, None])
    rgb = rgb * (1.0 - sheen[:, :, None] * 0.65) + hi * (sheen[:, :, None] * 0.65)
    root_sh = smoothstep(0.28, 0.0, V)[:, :, None] * 0.45
    rgb = rgb * (1.0 - root_sh) + lo * root_sh
    return rgb


def paint_fabric(U, V, base_hex: str, hi_hex: str, lo_hex: str, seed: int, grain: float = 0.025):
    h, w = U.shape
    n = value_noise(h, w, 18, 18, seed) - 0.5
    weave = (np.sin(U * math.pi * 80.0) * np.sin(V * math.pi * 80.0)) * 0.5
    g = np.clip(V * 0.85 + 0.1, 0.0, 1.0)[:, :, None]
    rgb = hex_rgb(lo_hex) * (1.0 - g) + hex_rgb(base_hex) * g
    top = smoothstep(0.55, 1.0, V)[:, :, None] * 0.25
    rgb = rgb * (1.0 - top) + hex_rgb(hi_hex) * top
    return rgb + (n[:, :, None] * grain + weave[:, :, None] * (grain * 0.35))


def paint_diamond_band(rgb, U, V, v_lo, v_hi, col, reps=14.0):
    in_band = (V >= v_lo) & (V <= v_hi)
    vm = 0.5 * (v_lo + v_hi)
    vh = max((v_hi - v_lo) * 0.5, 1e-4)
    vn = np.abs(V - vm) / vh
    un = np.abs(((U * reps) % 1.0) - 0.5) * 2.0
    dia = in_band & ((un + vn) < 0.72) & ((un + vn) > 0.36)
    border = (np.abs(V - v_lo) < 0.012) | (np.abs(V - v_hi) < 0.012)
    mask = (dia | border).astype(np.float32)[:, :, None] * 0.88
    return rgb * (1.0 - mask) + col * mask


def paint_character_atlas(cid: str, out_path: pathlib.Path) -> None:
    S = 1024
    # Warm mid-tone neutral fill (never pure black)
    atlas = np.ones((S, S, 3), dtype=np.float32) * hex_rgb("#D8A175")

    skin_mid = hex_rgb("#E2A87A")
    skin_hi = hex_rgb("#F2C29B")
    skin_lo = hex_rgb("#C48458")
    blush = hex_rgb("#EE7E76")

    put_tile(atlas, "skin", lambda U, V: paint_skin_face(U, V, skin_mid, skin_hi, skin_lo, blush))
    put_tile(atlas, "skin_plain", lambda U, V: paint_fabric(U, V, "#E2A87A", "#F0BE96", "#C8895D", 12, 0.015))
    put_tile(atlas, "eyelid", lambda U, V: paint_fabric(U, V, "#E2A87A", "#F0BE96", "#CC8F64", 13, 0.012))
    put_tile(atlas, "eye", paint_eye)
    put_tile(atlas, "hair", paint_hair)
    put_tile(atlas, "brow", lambda U, V: paint_fabric(U, V, "#281C17", "#3D2B24", "#18100D", 14, 0.02))
    put_tile(atlas, "gold", lambda U, V: paint_fabric(U, V, "#E6AA34", "#FFE07A", "#AD7418", 15, 0.03))
    put_tile(atlas, "leather", lambda U, V: paint_fabric(U, V, "#7F492A", "#A2643E", "#5A3018", 16, 0.04))
    put_tile(atlas, "lip", lambda U, V: np.ones(U.shape + (3,), dtype=np.float32) * hex_rgb("#A65445"))
    put_tile(atlas, "mouth_in", lambda U, V: np.ones(U.shape + (3,), dtype=np.float32) * hex_rgb("#542024"))

    def paint_dial(U, V):
        dx = (U - 0.5) * 2.0
        dy = (V - 0.5) * 2.0
        rgb = np.ones(U.shape + (3,), dtype=np.float32) * hex_rgb("#FFF6E0")
        ring = (np.abs(np.sqrt(dx * dx + dy * dy) - 0.78) < 0.08).astype(np.float32)[:, :, None]
        rgb = rgb * (1.0 - ring) + hex_rgb("#B67D24") * ring
        star_up = ((dy > 0) & (np.abs(dx) < (0.28 * (1.0 - dy / 0.72)))).astype(np.float32)[:, :, None]
        star_dn = ((dy < 0) & (np.abs(dx) < (0.28 * (1.0 + dy / 0.72)))).astype(np.float32)[:, :, None]
        rgb = rgb * (1.0 - star_up) + hex_rgb("#D9413A") * star_up
        rgb = rgb * (1.0 - star_dn) + hex_rgb("#24355B") * star_dn
        return rgb

    put_tile(atlas, "dial", paint_dial)

    if cid == "CHAR_MC_BOY_01":  # IB1 — Daru
        def ib1_shirt(U, V):
            stripe = ((np.sin(V * math.pi * 10.0) > 0.0).astype(np.float32))[:, :, None]
            return hex_rgb("#FFF6DF") * (1.0 - stripe) + hex_rgb("#F2C450") * stripe

        def ib1_vest(U, V):
            rgb = paint_fabric(U, V, "#5AAAE3", "#84C8F5", "#3C85BC", 21, 0.025)
            # Soft quilted horizontal puffer seams
            seam = np.exp(-(((V * 4.0) % 1.0 - 0.5) / 0.08) ** 2)
            # Actually seams at 0.25, 0.50, 0.75
            s2 = sum(np.exp(-((V - zv) / 0.022) ** 2) for zv in (0.26, 0.50, 0.74))
            rgb = rgb * (1.0 - np.clip(s2, 0.0, 1.0)[:, :, None] * 0.24)
            # Crisp white Nusantara diamond tenun trim along hem
            rgb = paint_diamond_band(rgb, U, V, 0.06, 0.19, hex_rgb("#EEF6FC"), reps=14.0)
            return rgb

        def ib1_lens(U, V):
            dx, dy = (U - 0.5) * 2.0, (V - 0.5) * 2.0
            rgb = paint_fabric(U, V, "#35B3AD", "#7CEAE2", "#1B6F6B", 22, 0.015)
            spec = np.exp(-(((dx + 0.30) / 0.34) ** 2 + ((dy - 0.32) / 0.24) ** 2))[:, :, None]
            return rgb * (1.0 - spec * 0.72) + hex_rgb("#E8FFFD") * (spec * 0.72)

        put_tile(atlas, "shirt", ib1_shirt)
        put_tile(atlas, "outer", ib1_vest)
        put_tile(atlas, "pants", lambda U, V: paint_fabric(U, V, "#7A8948", "#96A85E", "#5A6633", 23, 0.03))
        put_tile(atlas, "pants2", lambda U, V: paint_fabric(U, V, "#5D6936", "#748246", "#465028", 24, 0.02))
        put_tile(atlas, "shoe", lambda U, V: paint_fabric(U, V, "#8A5638", "#A9714E", "#623A22", 25, 0.035))
        put_tile(atlas, "shoe_accent", lambda U, V: paint_fabric(U, V, "#4D2E1C", "#653E28", "#341E11", 26, 0.02))
        put_tile(atlas, "headwear", ib1_lens)

    elif cid == "CHAR_MC_BOY_02":  # IB3 — Danis
        def ib3_koko(U, V):
            rgb = paint_fabric(U, V, "#52B788", "#76D1A5", "#388E66", 31, 0.026)
            # Golden embroidered center placket at front (u ≈ 0.5, v > 0.45)
            in_p = (np.abs(U - 0.5) < 0.055) & (V > 0.42) & (V < 0.96)
            edge_p = (np.abs(np.abs(U - 0.5) - 0.052) < 0.010) & (V > 0.42) & (V < 0.96)
            collar = (V > 0.92).astype(np.float32)[:, :, None] * 0.85
            rgb = rgb * (1.0 - in_p.astype(np.float32)[:, :, None] * 0.14) + hex_rgb("#68C99B") * (in_p.astype(np.float32)[:, :, None] * 0.14)
            rgb = rgb * (1.0 - edge_p.astype(np.float32)[:, :, None] * 0.92) + hex_rgb("#F4C652") * (edge_p.astype(np.float32)[:, :, None] * 0.92)
            rgb = rgb * (1.0 - collar) + hex_rgb("#F4C652") * collar
            return rgb

        put_tile(atlas, "shirt", lambda U, V: paint_fabric(U, V, "#52B788", "#76D1A5", "#388E66", 32, 0.025))
        put_tile(atlas, "outer", ib3_koko)
        put_tile(atlas, "pants", lambda U, V: paint_fabric(U, V, "#E8DEC4", "#F6EFE0", "#C8BCA0", 33, 0.026))
        put_tile(atlas, "pants2", lambda U, V: paint_fabric(U, V, "#D5C9AC", "#E6DCC2", "#B5A88B", 34, 0.02))
        put_tile(atlas, "shoe", lambda U, V: paint_fabric(U, V, "#FAF7F0", "#FFFFFF", "#DDD7C9", 35, 0.02))
        put_tile(atlas, "shoe_accent", lambda U, V: paint_fabric(U, V, "#25365A", "#384F7D", "#17233D", 36, 0.02))
        put_tile(atlas, "headwear", lambda U, V: paint_fabric(U, V, "#24355B", "#394F80", "#16223C", 37, 0.028))

    elif cid == "CHAR_MC_GIRL_01":  # IG1 — Kinasih
        def ig1_jacket(U, V):
            rgb = paint_fabric(U, V, "#E87878", "#F79B9B", "#C45757", 41, 0.025)
            # Stitched horizontal hem line
            hem = (np.abs(V - 0.12) < 0.015).astype(np.float32)[:, :, None] * 0.25
            return rgb * (1.0 - hem)

        def ig1_bow(U, V):
            rgb = paint_fabric(U, V, "#F5C752", "#FFE28A", "#D4A02C", 42, 0.022)
            # Cute tiny cream Nusantara polka dots
            gu = ((U * 6.0) % 1.0) - 0.5
            gv = ((V * 6.0) % 1.0) - 0.5
            dot = (1.0 - smoothstep(0.14, 0.22, np.sqrt(gu * gu + gv * gv)))[:, :, None] * 0.78
            return rgb * (1.0 - dot) + hex_rgb("#FFF8E0") * dot

        put_tile(atlas, "shirt", lambda U, V: paint_fabric(U, V, "#FFF6E5", "#FFFFFF", "#E6DAC2", 43, 0.02))
        put_tile(atlas, "outer", ig1_jacket)
        put_tile(atlas, "pants", lambda U, V: paint_fabric(U, V, "#2F989B", "#4FB8BB", "#1E7275", 44, 0.028))
        put_tile(atlas, "pants2", lambda U, V: paint_fabric(U, V, "#4A4F55", "#646B73", "#32363B", 45, 0.022))
        put_tile(atlas, "shoe", lambda U, V: paint_fabric(U, V, "#FAF7F2", "#FFFFFF", "#DDD7CC", 46, 0.02))
        put_tile(atlas, "shoe_accent", lambda U, V: paint_fabric(U, V, "#8ED6C5", "#B3E8DB", "#66B3A1", 47, 0.02))
        put_tile(atlas, "headwear", ig1_bow)

    else:  # CHAR_MC_GIRL_02 — IG3 — Shafia
        def ig3_tunic(U, V):
            rgb = paint_fabric(U, V, "#2F989B", "#4EB7BA", "#1E7073", 51, 0.025)
            # Crisp Nusantara geometric batik border along bottom hem
            rgb = paint_diamond_band(rgb, U, V, 0.04, 0.16, hex_rgb("#A6E4E2"), reps=16.0)
            return rgb

        def ig3_bergo(U, V):
            rgb = paint_fabric(U, V, "#E8B83F", "#FAD36B", "#C79220", 52, 0.022)
            # Soft subtle draped fabric fold wave near bottom of bergo
            fold = np.exp(-((V - 0.22) / 0.16) ** 2) * (0.5 + 0.5 * np.sin(U * math.pi * 10.0))
            return rgb * (1.0 - fold[:, :, None] * 0.14)

        put_tile(atlas, "shirt", lambda U, V: paint_fabric(U, V, "#FFF6E2", "#FFFFFF", "#E6DAC0", 53, 0.015))
        put_tile(atlas, "outer", ig3_tunic)
        put_tile(atlas, "pants", lambda U, V: paint_fabric(U, V, "#EFE6D2", "#FAF4E6", "#CFC4AC", 54, 0.024))
        put_tile(atlas, "pants2", lambda U, V: paint_fabric(U, V, "#DDD3BC", "#EDE5D2", "#BDB198", 55, 0.02))
        put_tile(atlas, "shoe", lambda U, V: paint_fabric(U, V, "#FAF8F2", "#FFFFFF", "#DDD8CC", 56, 0.02))
        put_tile(atlas, "shoe_accent", lambda U, V: paint_fabric(U, V, "#2F989B", "#4EB7BA", "#1E7073", 57, 0.02))
        put_tile(atlas, "headwear", ig3_bergo)

    # Save sRGB PNG via bpy (atlas row 0 is already bottom = v=0, matching Blender's pixel buffer!)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    rgba = np.ones((S, S, 4), dtype=np.float32)
    rgba[:, :, :3] = np.clip(atlas, 0.0, 1.0)
    img = bpy.data.images.new(name=out_path.name, width=S, height=S, alpha=False, float_buffer=False)
    img.colorspace_settings.name = "sRGB"
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = str(out_path)
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
