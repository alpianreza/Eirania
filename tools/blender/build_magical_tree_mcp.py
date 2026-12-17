"""EIRANIA Phase 3 — PROP_W01_MAGICAL_TREE_TEST v3 Builder (Rust Blender MCP).

Drives rust-blender-mcp v0.5.7 over stdio JSON-RPC under the `guarded` execution policy
(no TCP ports, Windows named pipe only) to build, bake, LOD-generate, inspect, render,
and export the upgraded W01_LETTER_FOREST hero landmark prop:
  - LOD0 <= 4,000 tris (with 12 sculpted canopy puffs, 16 stylized leaf/moss tufts,
    curved trunk, 4 flared roots, 4 branches, 2 bark knots, 4 hanging golden lanterns)
  - LOD1 (~50% tris) & LOD2 (~25% tris) in the same Unity FBX for automatic LODGroup
  - Max 2 materials: M_W01_Tree_Atlas (512x512 baked gradient+AO albedo + 512x512 AO)
    and M_W01_Tree_Glow (#FFB703 emissive lantern bulbs)
  - Portable paths (no hardcoded developer user directories)

Usage:
  .venv/Scripts/python.exe tools/blender/build_magical_tree_mcp.py [--bench-dir path]
"""

import argparse
import base64
import json
import math
import os
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile
import time

REPO_ROOT = pathlib.Path(__file__).resolve().parents[2]
ART_OUT_DIR = REPO_ROOT / "art-source" / "environments" / "w01_test"
UNITY_PROP_DIR = (
    REPO_ROOT
    / "unity-project"
    / "Assets"
    / "_Eirania"
    / "Art"
    / "Environments"
    / "W01_Test"
)
UNITY_FBX_PATH = UNITY_PROP_DIR / "PROP_W01_MAGICAL_TREE_TEST.fbx"
UNITY_TEX_DIR = UNITY_PROP_DIR / "Textures"

BASE_NAME = "PROP_W01_MAGICAL_TREE_TEST"
LOD0_NAME = f"{BASE_NAME}_LOD0"
LOD1_NAME = f"{BASE_NAME}_LOD1"
LOD2_NAME = f"{BASE_NAME}_LOD2"


def resolve_mcp_bin() -> str:
    env_val = os.environ.get("EIRANIA_BLENDER_MCP_BIN")
    if env_val and pathlib.Path(env_val).is_file():
        return env_val
    which_val = shutil.which("rust-blender-mcp")
    if which_val:
        return which_val
    home = pathlib.Path.home()
    candidates = [
        home / "AppData" / "Local" / "rust-blender-mcp" / "bin" / "rust-blender-mcp.exe",
        home / ".local" / "bin" / "rust-blender-mcp",
        home / ".cargo" / "bin" / "rust-blender-mcp.exe",
    ]
    for cand in candidates:
        if cand.is_file():
            return str(cand)
    return str(candidates[0])


def resolve_blender_exe() -> str:
    env_val = os.environ.get("EIRANIA_BLENDER_EXE")
    if env_val and pathlib.Path(env_val).is_file():
        return env_val
    which_val = shutil.which("blender")
    if which_val:
        return which_val
    return str(pathlib.Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "Blender Foundation" / "Blender 4.5" / "blender.exe")


def srgb_hex_to_linear_rgba(hex_str: str, alpha: float = 1.0):
    h = hex_str.lstrip("#")
    vals = [int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4)]

    def to_lin(c: float) -> float:
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return [round(to_lin(v), 5) for v in vals] + [alpha]


class McpClient:
    def __init__(self, mcp_bin: str, blender_exe: str):
        self.t_spawn = time.perf_counter()
        self.proc = subprocess.Popen(
            [mcp_bin, "--exec", "guarded", "--blender", blender_exe],
            stdin=subprocess.PIPE,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            bufsize=0,
        )
        self.req_id = 0
        self.op_log = []
        self.batch_ok = 0
        self.batch_fail = 0

    def _send(self, obj):
        self.proc.stdin.write((json.dumps(obj) + "\n").encode("utf-8"))
        self.proc.stdin.flush()

    def _recv(self):
        while True:
            line = self.proc.stdout.readline()
            if not line:
                err = self.proc.stderr.read().decode("utf-8", errors="replace")
                raise RuntimeError(f"MCP EOF. stderr={err[:800]}")
            line = line.strip()
            if not line:
                continue
            msg = json.loads(line.decode("utf-8"))
            if "id" in msg:
                return msg

    def request(self, method: str, params=None):
        self.req_id += 1
        rid = self.req_id
        self._send({"jsonrpc": "2.0", "id": rid, "method": method, "params": params or {}})
        while True:
            msg = self._recv()
            if msg.get("id") == rid:
                return msg

    def initialize(self):
        res = self.request(
            "initialize",
            {
                "protocolVersion": "2024-11-05",
                "capabilities": {},
                "clientInfo": {"name": "eirania-tree-v3-builder", "version": "3.0"},
            },
        )
        ms = (time.perf_counter() - self.t_spawn) * 1000.0
        self._send({"jsonrpc": "2.0", "method": "notifications/initialized", "params": {}})
        return res, ms

    def call(self, name: str, args=None, label: str = "", count_in_build: bool = True):
        t0 = time.perf_counter()
        res = self.request("tools/call", {"name": name, "arguments": args or {}})
        ms = (time.perf_counter() - t0) * 1000.0
        result = res.get("result", {})
        is_err = bool(result.get("isError")) or ("error" in res)
        texts, images = [], []
        for item in result.get("content", []):
            if item.get("type") == "text":
                texts.append(item.get("text", ""))
            elif item.get("type") == "image":
                images.append((item.get("mimeType", "image/png"), item.get("data", "")))
        if "error" in res:
            texts.append(json.dumps(res["error"]))
        out = {"ok": not is_err, "ms": ms, "text": "\n".join(texts), "images": images}
        if count_in_build:
            self.op_log.append(
                {
                    "tool": name,
                    "label": label or name,
                    "ok": out["ok"],
                    "ms": round(ms, 2),
                }
            )
            if name == "batch":
                if out["ok"]:
                    self.batch_ok += 1
                else:
                    self.batch_fail += 1
        return out

    def must(self, name: str, args=None, label: str = "", count_in_build: bool = True):
        r = self.call(name, args, label=label, count_in_build=count_in_build)
        if not r["ok"]:
            raise RuntimeError(f"MCP call {name} ({label}) failed: {r['text'][:700]}")
        return r

    def close(self):
        try:
            self.proc.stdin.close()
        except Exception:
            pass
        try:
            self.proc.terminate()
            self.proc.wait(timeout=4)
        except Exception:
            try:
                self.proc.kill()
            except Exception:
                pass


# 12 asymmetric sculpted canopy puffs: (name, (x, y, z), (sx, sy, sz), rot_z_deg, segs, rings, tint_var)
CANOPY_PUFFS = [
    # 6 main core/crown puffs (14x8 = 196 tris each)
    ("Puff_Crown", (0.05, 0.02, 3.04), (0.94, 0.88, 0.70), 12, 14, 8, 0.82),
    ("Puff_TopLeft", (-0.64, 0.14, 2.74), (0.74, 0.68, 0.58), -18, 14, 8, 0.64),
    ("Puff_TopRight", (0.68, -0.08, 2.82), (0.72, 0.66, 0.56), 28, 14, 8, 0.90),
    ("Puff_FrontMid", (0.08, -0.68, 2.48), (0.70, 0.62, 0.52), 5, 14, 8, 0.48),
    ("Puff_BackMid", (-0.06, 0.68, 2.58), (0.76, 0.66, 0.56), -22, 14, 8, 0.36),
    ("Puff_LowLeft", (-0.98, -0.20, 2.18), (0.66, 0.62, 0.50), 34, 14, 8, 0.28),
    # 6 secondary silhouette-breaking puffs (10x7 = 120 tris each)
    ("Puff_LowRight", (0.98, 0.24, 2.24), (0.64, 0.58, 0.48), -30, 10, 7, 0.56),
    ("Puff_LowFrontR", (0.62, -0.64, 2.14), (0.56, 0.54, 0.44), 15, 10, 7, 0.32),
    ("Puff_LowBackL", (-0.60, 0.64, 2.20), (0.60, 0.56, 0.46), -12, 10, 7, 0.22),
    ("Puff_Caplet", (-0.20, -0.20, 3.42), (0.50, 0.46, 0.38), 40, 10, 7, 0.96),
    ("Puff_CrestR", (0.36, 0.26, 3.30), (0.42, 0.40, 0.34), -48, 10, 7, 0.88),
    ("Puff_FrontLip", (-0.54, -0.64, 2.24), (0.46, 0.44, 0.36), 24, 10, 7, 0.42),
]

# 12 plump rounded foliage-bud clusters (ico sub=1, 20 tris each) nestled softly on canopy rim/crown (zero pointy tips)
LEAF_TUFTS = [
    ("Leaf_00", (-0.22, -0.20, 3.68), (12, -16, 30), (0.20, 0.22, 0.14), 0.99),
    ("Leaf_01", (-0.02, -0.10, 3.64), (-10, 18, -35), (0.16, 0.18, 0.12), 0.95),
    ("Leaf_02", (0.48, 0.32, 3.48), (16, 14, 110), (0.22, 0.20, 0.14), 0.94),
    ("Leaf_03", (-1.12, 0.22, 2.94), (22, -18, 145), (0.24, 0.22, 0.16), 0.80),
    ("Leaf_04", (1.16, -0.10, 2.98), (-20, 16, -18), (0.24, 0.22, 0.16), 0.88),
    ("Leaf_05", (-1.42, -0.22, 2.34), (24, -14, 170), (0.24, 0.24, 0.17), 0.66),
    ("Leaf_06", (1.40, 0.28, 2.36), (-22, 16, -12), (0.23, 0.22, 0.16), 0.74),
    ("Leaf_07", (0.16, -1.16, 2.66), (26, 8, -80), (0.24, 0.22, 0.16), 0.78),
    ("Leaf_08", (-0.74, -0.88, 2.40), (24, -16, -120), (0.22, 0.20, 0.15), 0.68),
    ("Leaf_09", (0.90, -0.84, 2.32), (22, 16, -46), (0.22, 0.20, 0.15), 0.64),
    ("Leaf_10", (-0.12, 1.18, 2.74), (-24, -8, 92), (0.24, 0.22, 0.16), 0.62),
    ("Leaf_11", (-0.90, 0.84, 2.38), (-20, -18, 134), (0.22, 0.20, 0.15), 0.56),
]

# 4 cozy root-base moss cushions nestled flush at z=0 between flared roots (ico sub=1, 20 tris each)
MOSS_TUFTS = [
    ("Moss_0", (0.28, -0.44, 0.04), (0.24, 0.20, 0.11), 22),
    ("Moss_1", (-0.42, -0.26, 0.04), (0.22, 0.18, 0.10), -36),
    ("Moss_2", (0.44, 0.34, 0.04), (0.25, 0.20, 0.11), 58),
    ("Moss_3", (-0.26, 0.48, 0.04), (0.21, 0.19, 0.10), -18),
]

# 4 hanging golden berry-lantern buds tucked cleanly under outer puffs
LANTERNS = [
    ("Lantern_0", (-1.06, -0.44, 1.94, 0.28)),
    ("Lantern_1", (1.06, 0.36, 2.00, 0.30)),
    ("Lantern_2", (0.68, -0.80, 1.90, 0.26)),
    ("Lantern_3", (-0.62, 0.80, 1.96, 0.29)),
]

LANTERN_BULB_CENTERS = [
    [lx, ly, round(lz_top - drop - 0.08, 4)] for _, (lx, ly, lz_top, drop) in LANTERNS
]

PUFF_TINT_MAP = {p[0]: p[6] for p in CANOPY_PUFFS}
PUFF_TINT_MAP.update({lf[0]: lf[4] for lf in LEAF_TUFTS})

SCULPT_AND_TAG_CODE = f"""
import bpy, bmesh, math
from mathutils import Vector

PUFF_TINTS = {json.dumps(PUFF_TINT_MAP)}
LANTERN_POS = [Vector(p) for p in {json.dumps(LANTERN_BULB_CENTERS)}]

def make_tube_obj(name, points_radii, sides, flute_amp=0.0, round_end=True, clamp_z0=False, mat_name="TMP_Bark_Bake"):
    bm = bmesh.new()
    rings = []
    pts = [Vector(p) for p, _ in points_radii]
    rads = [r for _, r in points_radii]
    n = len(pts)
    for i, (p, r) in enumerate(zip(pts, rads)):
        if i == 0:
            t = (pts[1] - pts[0]).normalized()
        elif i == n - 1:
            t = (pts[-1] - pts[-2]).normalized()
        else:
            t = (pts[i + 1] - pts[i - 1]).normalized()
        ref = Vector((0.0, 0.0, 1.0)) if abs(t.z) < 0.92 else Vector((1.0, 0.0, 0.0))
        u = t.cross(ref).normalized()
        v = t.cross(u).normalized()
        ring = []
        frac = i / max(1, n - 1)
        for s in range(sides):
            ang = (2.0 * math.pi * s) / sides
            flute = 1.0 + flute_amp * (1.0 - frac * 0.65) * math.cos(ang * 4.0 + frac * 1.4)
            pos = p + (u * math.cos(ang) + v * math.sin(ang)) * (r * flute)
            if clamp_z0 and pos.z < 0.0:
                pos.z = 0.0
            ring.append(bm.verts.new(pos))
        rings.append(ring)
    for i in range(n - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(sides):
            sn = (s + 1) % sides
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
    c0 = bm.verts.new(pts[0] if not clamp_z0 else Vector((pts[0].x, pts[0].y, max(0.0, pts[0].z))))
    for s in range(sides):
        sn = (s + 1) % sides
        bm.faces.new((rings[0][sn], rings[0][s], c0))
    t_end = (pts[-1] - pts[-2]).normalized()
    tip_pos = pts[-1] + (t_end * (rads[-1] * 0.72) if round_end else Vector((0, 0, 0)))
    if clamp_z0 and tip_pos.z < 0.02:
        tip_pos.z = 0.02
    c1 = bm.verts.new(tip_pos)
    for s in range(sides):
        sn = (s + 1) % sides
        bm.faces.new((rings[-1][s], rings[-1][sn], c1))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    mat = bpy.data.materials.get(mat_name)
    if mat:
        obj.data.materials.append(mat)
    return obj

# 1. Gently curved stylized trunk with subtle organic root fluting (12 sides, 8 rings)
trunk_pts = [
    ((0.00, 0.00, 0.00), 0.56),
    ((0.02, -0.02, 0.24), 0.44),
    ((0.05, -0.03, 0.62), 0.34),
    ((0.03, -0.01, 1.06), 0.30),
    ((-0.02, 0.02, 1.50), 0.29),
    ((-0.01, 0.01, 1.96), 0.27),
    ((0.02, 0.00, 2.38), 0.22),
    ((0.03, 0.00, 2.66), 0.14),
]
make_tube_obj("Wood_Trunk", trunk_pts, sides=12, flute_amp=0.07)

# 2. Four plump flared curved roots flush at z=0
for idx, (deg, reach, r0) in enumerate([(28, 1.08, 0.28), (118, 0.98, 0.25), (206, 1.10, 0.27), (302, 1.00, 0.24)]):
    a = math.radians(deg)
    ca, sa = math.cos(a), math.sin(a)
    sway = math.radians(deg + (11 if idx % 2 == 0 else -11))
    cs, ss = math.cos(sway), math.sin(sway)
    pts = [
        ((ca * 0.20, sa * 0.20, 0.34), r0),
        ((ca * 0.44, sa * 0.44, 0.24), r0 * 0.88),
        ((ca * 0.66, sa * 0.66, 0.14), r0 * 0.72),
        ((cs * reach * 0.83, ss * reach * 0.83, 0.09), r0 * 0.54),
        ((cs * reach, ss * reach, 0.07), r0 * 0.35),
    ]
    make_tube_obj(f"Wood_Root_{{idx}}", pts, sides=8, clamp_z0=True)

# 3. Four chunky rounded branches tucked cleanly into trunk and outer puffs
for idx, (bpts, brads) in enumerate([
    ([(-0.02, 0.00, 1.48), (-0.34, -0.06, 1.72), (-0.64, -0.14, 1.98), (-0.90, -0.18, 2.20)], [0.19, 0.16, 0.13, 0.09]),
    ([(0.02, 0.02, 1.62), (0.36, 0.08, 1.84), (0.68, 0.16, 2.06), (0.90, 0.22, 2.26)], [0.18, 0.15, 0.12, 0.09]),
    ([(0.02, -0.04, 1.56), (0.24, -0.28, 1.78), (0.44, -0.48, 2.00), (0.56, -0.62, 2.18)], [0.16, 0.13, 0.11, 0.08]),
    ([(-0.03, 0.06, 1.68), (-0.22, 0.28, 1.90), (-0.42, 0.48, 2.10), (-0.54, 0.58, 2.24)], [0.16, 0.13, 0.11, 0.08]),
]):
    make_tube_obj(f"Wood_Branch_{{idx}}", list(zip(bpts, brads)), sides=8)

# 4. Sculpt canopy puffs with multi-frequency cloud/foliage wobble & pillowy cushion underside
for o in bpy.data.objects:
    if o.name.startswith("Puff_") and o.type == "MESH":
        bm = bmesh.new()
        bm.from_mesh(o.data)
        seed = sum(ord(ch) for ch in o.name) * 0.23
        for v in bm.verts:
            co = v.co
            w1 = 0.085 * math.sin(co.x * 3.8 + seed) * math.cos(co.y * 3.4 - seed)
            w2 = 0.055 * math.sin(co.z * 4.5 + seed * 1.4) * math.cos(co.x * 2.9 + co.y * 2.5)
            w3 = 0.030 * math.cos(co.y * 6.1 - co.z * 5.2 + seed)
            w = 1.0 + w1 + w2 + w3
            # Fuller billowing crown, softly flattened warm underside
            z_mul = 0.84 if co.z < 0.0 else 1.07
            v.co = Vector((co.x * w, co.y * w, co.z * w * z_mul))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()
    elif o.name.startswith("Leaf_") and o.type == "MESH":
        # Soft pillowy rounded mini-foliage cluster (zero sharp tips for kids 2-7)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        seed = sum(ord(ch) for ch in o.name) * 0.19
        for v in bm.verts:
            co = v.co
            w = 1.0 + 0.08 * math.sin(co.x * 3.4 + seed) * math.cos(co.y * 3.1 - seed)
            z_mul = 0.85 if co.z < 0.0 else 1.08
            v.co = Vector((co.x * w, co.y * w, co.z * w * z_mul))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()
    elif o.name.startswith("Moss_") and o.type == "MESH":
        # Flatten cushion underside flush so it sits softly at z=0
        bm = bmesh.new()
        bm.from_mesh(o.data)
        seed = sum(ord(ch) for ch in o.name) * 0.31
        for v in bm.verts:
            w = 1.0 + 0.12 * math.sin(v.co.x * 4.5 + seed) * math.cos(v.co.y * 4.2 - seed)
            v.co.x *= w
            v.co.y *= w
            if v.co.z < -0.25:
                v.co.z = -0.25
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()
    elif o.name.startswith("Lantern_Bulb_") and o.type == "MESH":
        bm = bmesh.new()
        bm.from_mesh(o.data)
        for v in bm.verts:
            t = max(-1.0, min(1.0, v.co.z / 0.12))
            rm = 1.08 - 0.18 * t
            v.co.x *= rm
            v.co.y *= rm
            v.co.z *= 1.18
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()

# 5. Store per-vertex color attribute `BakeData` (R=leaf_tint_var, G=lantern_bounce, B=local_up, A=1)
bpy.context.view_layer.update()
for o in bpy.data.objects:
    if o.type != "MESH":
        continue
    me = o.data
    ca = me.color_attributes.get("BakeData") or me.color_attributes.new(name="BakeData", type="FLOAT_COLOR", domain="POINT")
    tint = PUFF_TINTS.get(o.name, 0.5)
    mw = o.matrix_world
    for i, v in enumerate(me.vertices):
        wp = mw @ v.co
        bounce = 0.0
        for lp in LANTERN_POS:
            dist = (wp - lp).length
            if dist < 0.95:
                bounce = max(bounce, (1.0 - dist / 0.95) ** 1.7)
        # Soft local crown height fraction inside puff for extra rounded warmth
        local_up = max(0.0, min(1.0, (v.co.z + 1.0) * 0.5))
        ca.data[i].color = (tint, bounce, local_up, 1.0)

print("SCULPT_V3_OK")
"""

NORMALIZE_LOD0_CODE = f"""
import bpy
obj = bpy.data.objects["{LOD0_NAME}"]
bpy.context.view_layer.update()
wvs = [obj.matrix_world @ v.co for v in obj.data.vertices]
min_z, max_z = min(v.z for v in wvs), max(v.z for v in wvs)
sf = 3.75 / (max_z - min_z) if (max_z - min_z) > 1e-4 else 1.0
for v in obj.data.vertices:
    wv = obj.matrix_world @ v.co
    wv.z -= min_z
    if wv.z < 0.0:
        wv.z = 0.0
    wv *= sf
    v.co = wv
obj.location = (0.0, 0.0, 0.0)
obj.rotation_euler = (0.0, 0.0, 0.0)
obj.scale = (1.0, 1.0, 1.0)
obj.data.name = "MESH_{LOD0_NAME}"
obj.data.update()
bpy.context.view_layer.update()
tris = sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)
wvs2 = [obj.matrix_world @ v.co for v in obj.data.vertices]
print(f"NORM_V3_OK verts={{len(obj.data.vertices)}} polys={{len(obj.data.polygons)}} tris={{tris}} height={{max(v.z for v in wvs2)-min(v.z for v in wvs2):.4f}} min_z={{min(v.z for v in wvs2):.5f}} mats={{len(obj.data.materials)}}")
"""

SETUP_BAKE_SHADERS_CODE = f"""
import bpy

def hex_lin(h):
    h = h.lstrip("#")
    vals = [int(h[i:i+2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in vals) + (1.0,)

def build_emit_shader(mat_name, kind):
    mat = bpy.data.materials[mat_name]
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (900, 0)
    emit = nt.nodes.new("ShaderNodeEmission")
    emit.location = (660, 0)
    emit.inputs["Strength"].default_value = 1.0
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])

    if kind == "glow":
        emit.inputs["Color"].default_value = hex_lin("#FFB703")
        return

    geom = nt.nodes.new("ShaderNodeNewGeometry")
    geom.location = (-700, 120)
    sep_pos = nt.nodes.new("ShaderNodeSeparateXYZ")
    sep_pos.location = (-480, 200)
    nt.links.new(geom.outputs["Position"], sep_pos.inputs["Vector"])

    sep_nrm = nt.nodes.new("ShaderNodeSeparateXYZ")
    sep_nrm.location = (-480, 0)
    nt.links.new(geom.outputs["Normal"], sep_nrm.inputs["Vector"])

    attr = nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "BakeData"
    attr.location = (-700, -240)
    sep_attr = nt.nodes.new("ShaderNodeSeparateColor")
    sep_attr.location = (-480, -240)
    nt.links.new(attr.outputs["Color"], sep_attr.inputs["Color"])

    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 16
    ao.inside = False
    ao.only_local = True
    ao.inputs["Distance"].default_value = 0.72 if kind == "leaf" else 0.58
    ao.location = (-100, -280)

    ramp_ao = nt.nodes.new("ShaderNodeValToRGB")
    ramp_ao.location = (140, -280)
    ramp_ao.color_ramp.elements[0].position = 0.15
    ramp_ao.color_ramp.elements[1].position = 0.92
    nt.links.new(ao.outputs["AO"], ramp_ao.inputs["Fac"])

    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.location = (-480, 420)
    mapping = nt.nodes.new("ShaderNodeMapping")
    mapping.location = (-700, 420)
    texcoord = nt.nodes.new("ShaderNodeTexCoord")
    texcoord.location = (-900, 420)
    nt.links.new(texcoord.outputs["Object"], mapping.inputs["Vector"])
    nt.links.new(mapping.outputs["Vector"], noise.inputs["Vector"])

    ramp_col = nt.nodes.new("ShaderNodeValToRGB")
    ramp_col.location = (140, 120)

    if kind == "bark":
        # Stretched vertical grain for subtle stylized wood texture
        mapping.inputs["Scale"].default_value = (6.5, 6.5, 1.35)
        noise.inputs["Scale"].default_value = 3.6
        noise.inputs["Detail"].default_value = 4.0
        noise.inputs["Roughness"].default_value = 0.55

        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs["From Min"].default_value = 0.0
        mr.inputs["From Max"].default_value = 2.25
        nt.links.new(sep_pos.outputs["Z"], mr.inputs["Value"])

        n_shift = nt.nodes.new("ShaderNodeMapRange")
        n_shift.inputs["From Min"].default_value = 0.25
        n_shift.inputs["From Max"].default_value = 0.75
        n_shift.inputs["To Min"].default_value = -0.14
        n_shift.inputs["To Max"].default_value = 0.14
        nt.links.new(noise.outputs["Fac"], n_shift.inputs["Value"])

        add = nt.nodes.new("ShaderNodeMath")
        add.operation = "ADD"
        add.use_clamp = True
        nt.links.new(mr.outputs["Result"], add.inputs[0])
        nt.links.new(n_shift.outputs["Result"], add.inputs[1])
        nt.links.new(add.outputs["Value"], ramp_col.inputs["Fac"])

        els = ramp_col.color_ramp.elements
        els[0].position = 0.0
        els[0].color = hex_lin("#4F3026")
        els[1].position = 1.0
        els[1].color = hex_lin("#B57E67")
        e_mid = els.new(0.45)
        e_mid.color = hex_lin("#8D5B4C")

        ramp_ao.color_ramp.elements[0].color = hex_lin("#4A2B22")
        ramp_ao.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)

    elif kind == "leaf":
        mapping.inputs["Scale"].default_value = (2.4, 2.4, 2.4)
        noise.inputs["Scale"].default_value = 3.2
        noise.inputs["Detail"].default_value = 3.0
        noise.inputs["Roughness"].default_value = 0.45

        mr_z = nt.nodes.new("ShaderNodeMapRange")
        mr_z.inputs["From Min"].default_value = 1.75
        mr_z.inputs["From Max"].default_value = 3.70
        nt.links.new(sep_pos.outputs["Z"], mr_z.inputs["Value"])

        mr_n = nt.nodes.new("ShaderNodeMapRange")
        mr_n.inputs["From Min"].default_value = -0.85
        mr_n.inputs["From Max"].default_value = 0.90
        nt.links.new(sep_nrm.outputs["Z"], mr_n.inputs["Value"])

        mix_zn = nt.nodes.new("ShaderNodeMix")
        mix_zn.data_type = "FLOAT"
        mix_zn.inputs["Factor"].default_value = 0.48
        nt.links.new(mr_z.outputs["Result"], mix_zn.inputs["A"])
        nt.links.new(mr_n.outputs["Result"], mix_zn.inputs["B"])

        # Add per-puff tint variation (R) + subtle mottled leaf noise
        mr_t = nt.nodes.new("ShaderNodeMapRange")
        mr_t.inputs["From Min"].default_value = 0.0
        mr_t.inputs["From Max"].default_value = 1.0
        mr_t.inputs["To Min"].default_value = -0.18
        mr_t.inputs["To Max"].default_value = 0.18
        nt.links.new(sep_attr.outputs["Red"], mr_t.inputs["Value"])

        mr_ns = nt.nodes.new("ShaderNodeMapRange")
        mr_ns.inputs["From Min"].default_value = 0.25
        mr_ns.inputs["From Max"].default_value = 0.75
        mr_ns.inputs["To Min"].default_value = -0.09
        mr_ns.inputs["To Max"].default_value = 0.09
        nt.links.new(noise.outputs["Fac"], mr_ns.inputs["Value"])

        add1 = nt.nodes.new("ShaderNodeMath")
        add1.operation = "ADD"
        nt.links.new(mix_zn.outputs["Result"], add1.inputs[0])
        nt.links.new(mr_t.outputs["Result"], add1.inputs[1])

        add2 = nt.nodes.new("ShaderNodeMath")
        add2.operation = "ADD"
        add2.use_clamp = True
        nt.links.new(add1.outputs["Value"], add2.inputs[0])
        nt.links.new(mr_ns.outputs["Result"], add2.inputs[1])
        nt.links.new(add2.outputs["Value"], ramp_col.inputs["Fac"])

        els = ramp_col.color_ramp.elements
        els[0].position = 0.05
        els[0].color = hex_lin("#357D60")
        els[1].position = 0.95
        els[1].color = hex_lin("#B5E68B")
        e_mid1 = els.new(0.45)
        e_mid1.color = hex_lin("#5DAF7C")
        e_mid2 = els.new(0.72)
        e_mid2.color = hex_lin("#82CF89")

        # Tinted forest-teal AO (never muddy black)
        ramp_ao.color_ramp.elements[0].color = hex_lin("#2B5F4C")
        ramp_ao.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)

    elif kind == "moss":
        mr_n = nt.nodes.new("ShaderNodeMapRange")
        mr_n.inputs["From Min"].default_value = -0.2
        mr_n.inputs["From Max"].default_value = 1.0
        nt.links.new(sep_nrm.outputs["Z"], mr_n.inputs["Value"])
        nt.links.new(mr_n.outputs["Result"], ramp_col.inputs["Fac"])
        els = ramp_col.color_ramp.elements
        els[0].position = 0.0
        els[0].color = hex_lin("#357350")
        els[1].position = 1.0
        els[1].color = hex_lin("#86D082")
        ramp_ao.color_ramp.elements[0].color = hex_lin("#274C38")
        ramp_ao.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)

    # Multiply colored AO into albedo (strength 0.62 so shadows are rich yet playful for kids)
    mul_ao = nt.nodes.new("ShaderNodeMix")
    mul_ao.data_type = "RGBA"
    mul_ao.blend_type = "MULTIPLY"
    mul_ao.inputs["Factor"].default_value = 0.55
    mul_ao.location = (400, 60)
    nt.links.new(ramp_col.outputs["Color"], mul_ao.inputs["A"])
    nt.links.new(ramp_ao.outputs["Color"], mul_ao.inputs["B"])

    # Warm golden lantern bounce glow on nearby bark/canopy undersides
    mul_bounce = nt.nodes.new("ShaderNodeMath")
    mul_bounce.operation = "MULTIPLY"
    mul_bounce.inputs[1].default_value = 0.36
    mul_bounce.use_clamp = True
    nt.links.new(sep_attr.outputs["Green"], mul_bounce.inputs[0])

    mix_glow = nt.nodes.new("ShaderNodeMix")
    mix_glow.data_type = "RGBA"
    mix_glow.blend_type = "MIX"
    mix_glow.inputs["B"].default_value = hex_lin("#FFD166")
    mix_glow.location = (530, 60)
    nt.links.new(mul_bounce.outputs["Value"], mix_glow.inputs["Factor"])
    nt.links.new(mul_ao.outputs["Result"], mix_glow.inputs["A"])

    nt.links.new(mix_glow.outputs["Result"], emit.inputs["Color"])

build_emit_shader("TMP_Bark_Bake", "bark")
build_emit_shader("TMP_Leaf_Bake", "leaf")
build_emit_shader("TMP_Moss_Bake", "moss")
build_emit_shader("M_W01_Tree_Glow", "glow")
print("BAKE_SHADERS_OK")
"""


def make_collapse_materials_code(albedo_path: str, ao_path: str) -> str:
    return f"""
import bpy

def hex_lin(h):
    h = h.lstrip("#")
    vals = [int(h[i:i+2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in vals) + (1.0,)

obj = bpy.data.objects["{LOD0_NAME}"]
me = obj.data

img_alb = bpy.data.images.load(r"{albedo_path}", check_existing=True)
img_alb.colorspace_settings.name = "sRGB"
img_alb.name = "T_PROP_W01_Tree_Albedo"

img_ao = bpy.data.images.load(r"{ao_path}", check_existing=True)
img_ao.colorspace_settings.name = "Non-Color"
img_ao.name = "T_PROP_W01_Tree_AO"

m_atlas = bpy.data.materials.get("M_W01_Tree_Atlas") or bpy.data.materials.new("M_W01_Tree_Atlas")
m_atlas.use_nodes = True
nt = m_atlas.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial")
out.location = (520, 0)
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
bsdf.location = (220, 0)
bsdf.inputs["Roughness"].default_value = 0.72
bsdf.inputs["Metallic"].default_value = 0.0
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

tex_alb = nt.nodes.new("ShaderNodeTexImage")
tex_alb.image = img_alb
tex_alb.location = (-220, 120)
nt.links.new(tex_alb.outputs["Color"], bsdf.inputs["Base Color"])

tex_ao = nt.nodes.new("ShaderNodeTexImage")
tex_ao.image = img_ao
tex_ao.location = (-220, -180)
# Keep AO texture node referenced (and blended subtly via Principled in Blender? No, albedo already has tinted AO!)

m_glow = bpy.data.materials["M_W01_Tree_Glow"]
m_glow.use_nodes = True
ntg = m_glow.node_tree
ntg.nodes.clear()
outg = ntg.nodes.new("ShaderNodeOutputMaterial")
bsdfg = ntg.nodes.new("ShaderNodeBsdfPrincipled")
bsdfg.inputs["Base Color"].default_value = hex_lin("#FFB703")
bsdfg.inputs["Roughness"].default_value = 0.25
bsdfg.inputs["Metallic"].default_value = 0.0
bsdfg.inputs["Emission Color"].default_value = hex_lin("#FFB703")
bsdfg.inputs["Emission Strength"].default_value = 1.8
ntg.links.new(bsdfg.outputs["BSDF"], outg.inputs["Surface"])

# Record which polygons belonged to glow before rebuilding material slots
glow_idx = None
for i, m in enumerate(me.materials):
    if m and m.name == "M_W01_Tree_Glow":
        glow_idx = i
        break
glow_faces = [p.index for p in me.polygons if p.material_index == glow_idx]

me.materials.clear()
me.materials.append(m_atlas)
me.materials.append(m_glow)
for p in me.polygons:
    p.material_index = 0
for fi in glow_faces:
    me.polygons[fi].material_index = 1

# Remove temporary bake materials & bake-only vertex attribute
for tn in ("TMP_Bark_Bake", "TMP_Leaf_Bake", "TMP_Moss_Bake"):
    tm = bpy.data.materials.get(tn)
    if tm:
        bpy.data.materials.remove(tm)
if "BakeData" in me.color_attributes:
    me.color_attributes.remove(me.color_attributes["BakeData"])

me.update()
print(f"COLLAPSE_MATS_OK slots={{len(me.materials)}} glow_faces={{len(glow_faces)}} total_faces={{len(me.polygons)}}")
"""


def save_first_image(resp, target_path_no_ext: pathlib.Path) -> pathlib.Path:
    if not resp["images"]:
        raise RuntimeError(f"No image returned for {target_path_no_ext.name}: {resp['text'][:300]}")
    mime, b64 = resp["images"][0]
    ext = ".jpg" if "jpeg" in mime else ".png"
    out = target_path_no_ext.with_suffix(ext)
    out.write_bytes(base64.b64decode(b64))
    return out


def build_and_benchmark(bench_dir: pathlib.Path, mcp_bin: str, blender_exe: str):
    ART_OUT_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_TEX_DIR.mkdir(parents=True, exist_ok=True)
    bench_dir.mkdir(parents=True, exist_ok=True)

    albedo_art = ART_OUT_DIR / "T_PROP_W01_Tree_Albedo.png"
    ao_art = ART_OUT_DIR / "T_PROP_W01_Tree_AO.png"
    albedo_unity = UNITY_TEX_DIR / "T_PROP_W01_Tree_Albedo.png"
    ao_unity = UNITY_TEX_DIR / "T_PROP_W01_Tree_AO.png"

    client = McpClient(mcp_bin, blender_exe)
    blender_pid = None
    timings = {}
    t_total_start = time.perf_counter()

    try:
        _, init_ms = client.initialize()
        timings["mcp_init_ms"] = round(init_ms, 2)

        t_launch = time.perf_counter()
        client.must("session", {"action": "launch", "headless": True}, "session_launch", count_in_build=False)
        lst = client.must("session", {"action": "list"}, "session_list", count_in_build=False)
        m = re.search(r"pid\s+(\d+)", lst["text"])
        if not m:
            raise RuntimeError(f"Could not parse Blender PID from: {lst['text']}")
        blender_pid = int(m.group(1))
        timings["blender_launch_ms"] = round((time.perf_counter() - t_launch) * 1000.0, 2)
        timings["blender_pid"] = blender_pid

        # === BUILD LOD0 ===
        t_build_start = time.perf_counter()
        client.must("file", {"action": "new", "discard_changes": True}, "file_new")
        client.must(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)\n"
                    "for m in list(bpy.data.materials): bpy.data.materials.remove(m, do_unlink=True)\n"
                ),
                "label": "purge_startup",
            },
            "purge_startup",
        )

        # Batch 1: Temporary bake materials + final glow material
        mat_steps = [
            {"op": "material", "args": {"action": "set", "name": "TMP_Bark_Bake", "base_color": srgb_hex_to_linear_rgba("#8D5B4C"), "roughness": 0.78}},
            {"op": "material", "args": {"action": "set", "name": "TMP_Leaf_Bake", "base_color": srgb_hex_to_linear_rgba("#68B684"), "roughness": 0.68}},
            {"op": "material", "args": {"action": "set", "name": "TMP_Moss_Bake", "base_color": srgb_hex_to_linear_rgba("#52A673"), "roughness": 0.76}},
            {"op": "material", "args": {"action": "set", "name": "M_W01_Tree_Glow", "base_color": srgb_hex_to_linear_rgba("#FFB703"), "roughness": 0.25, "emission": srgb_hex_to_linear_rgba("#FFB703"), "emission_strength": 1.8}},
        ]
        client.must("batch", {"steps": mat_steps, "atomic": True, "label": "create_bake_materials"}, "batch_materials")

        # Batch 2: Primitives (12 canopy puffs, 12 leaf tufts, 4 moss tufts, 4 lanterns, 2 bark knots)
        prim_steps = []
        leaf_objs, moss_objs, bark_objs, glow_objs = [], [], [], []
        for pname, loc, scale, rot_z, segs, rings, _ in CANOPY_PUFFS:
            leaf_objs.append(pname)
            prim_steps.append({
                "op": "object",
                "args": {
                    "action": "create", "kind": "uv_sphere", "name": pname,
                    "location": list(loc), "rotation": [0.0, 0.0, round(math.radians(rot_z), 5)],
                    "scale": list(scale), "options": {"segments": segs, "ring_count": rings, "radius": 1.0},
                },
            })
        for lname, loc, rot_deg, scale, _ in LEAF_TUFTS:
            leaf_objs.append(lname)
            prim_steps.append({
                "op": "object",
                "args": {
                    "action": "create", "kind": "ico_sphere", "name": lname,
                    "location": list(loc), "rotation": [round(math.radians(a), 5) for a in rot_deg],
                    "scale": list(scale), "options": {"subdivisions": 1, "radius": 1.0},
                },
            })
        for mname, loc, scale, rot_z in MOSS_TUFTS:
            moss_objs.append(mname)
            prim_steps.append({
                "op": "object",
                "args": {
                    "action": "create", "kind": "ico_sphere", "name": mname,
                    "location": list(loc), "rotation": [0.0, 0.0, round(math.radians(rot_z), 5)],
                    "scale": list(scale), "options": {"subdivisions": 1, "radius": 1.0},
                },
            })
        for lname, (lx, ly, lz_top, drop) in LANTERNS:
            sname, cname, bname = f"Lantern_Stem_{lname}", f"Lantern_Cap_{lname}", f"Lantern_Bulb_{lname}"
            bark_objs.extend([sname, cname])
            glow_objs.append(bname)
            stem_len = drop + 0.14
            prim_steps.append({
                "op": "object",
                "args": {
                    "action": "create", "kind": "cylinder", "name": sname,
                    "location": [lx, ly, round(lz_top + 0.07 - stem_len / 2.0, 4)],
                    "options": {"vertices": 6, "radius": 0.022, "depth": round(stem_len, 4), "end_fill_type": "TRIFAN"},
                },
            })
            prim_steps.append({
                "op": "object",
                "args": {
                    "action": "create", "kind": "ico_sphere", "name": cname,
                    "location": [lx, ly, round(lz_top - drop + 0.03, 4)],
                    "scale": [0.095, 0.095, 0.055], "options": {"subdivisions": 1, "radius": 1.0},
                },
            })
            prim_steps.append({
                "op": "object",
                "args": {
                    "action": "create", "kind": "ico_sphere", "name": bname,
                    "location": [lx, ly, round(lz_top - drop - 0.08, 4)],
                    "options": {"subdivisions": 2, "radius": 0.12},
                },
            })
        for kname, kloc, kscale in [
            ("Knot_0", [0.06, -0.29, 0.88], [0.11, 0.075, 0.13]),
            ("Knot_1", [-0.26, 0.10, 1.24], [0.085, 0.095, 0.105]),
        ]:
            bark_objs.append(kname)
            prim_steps.append({
                "op": "object",
                "args": {
                    "action": "create", "kind": "ico_sphere", "name": kname,
                    "location": kloc, "scale": kscale, "options": {"subdivisions": 2, "radius": 1.0},
                },
            })
        client.must("batch", {"steps": prim_steps, "atomic": True, "label": "create_primitives_v3"}, "batch_primitives")

        # Batch 3: Assign bake materials
        assign_steps = [
            {"op": "material", "args": {"action": "assign", "name": "TMP_Leaf_Bake", "objects": leaf_objs}},
            {"op": "material", "args": {"action": "assign", "name": "TMP_Moss_Bake", "objects": moss_objs}},
            {"op": "material", "args": {"action": "assign", "name": "TMP_Bark_Bake", "objects": bark_objs}},
            {"op": "material", "args": {"action": "assign", "name": "M_W01_Tree_Glow", "objects": glow_objs}},
        ]
        client.must("batch", {"steps": assign_steps, "atomic": True, "label": "assign_bake_materials"}, "batch_assign_materials")

        # Sculpt wood tubes + multi-freq puff wobble + leaf/moss/bulb shaping + BakeData vertex attr
        client.must("exec", {"code": SCULPT_AND_TAG_CODE, "label": "sculpt_v3"}, "exec_sculpt")

        # Batch 4: Subtle SMOOTH modifier on trunk & branches
        wood_smooth = ["Wood_Trunk", "Wood_Branch_0", "Wood_Branch_1", "Wood_Branch_2", "Wood_Branch_3"]
        client.must(
            "batch",
            {
                "steps": [
                    {"op": "modifier", "args": {"action": "add", "objects": wood_smooth, "type": "SMOOTH", "name": "SoftOrganic", "props": {"factor": 0.42, "iterations": 1}}},
                    {"op": "modifier", "args": {"action": "apply", "objects": wood_smooth, "name": "SoftOrganic"}},
                ],
                "atomic": True,
                "label": "smooth_wood_modifier",
            },
            "batch_modifier",
        )

        # Join into LOD0
        all_parts = (
            ["Wood_Trunk"]
            + [f"Wood_Root_{i}" for i in range(4)]
            + [f"Wood_Branch_{i}" for i in range(4)]
            + leaf_objs + moss_objs + bark_objs + glow_objs
        )
        client.must("object", {"action": "apply", "objects": all_parts}, "apply_part_transforms")
        client.must("object", {"action": "join", "objects": all_parts}, "join_lod0")
        client.must("object", {"action": "rename", "objects": ["Wood_Trunk"], "name": LOD0_NAME}, "rename_lod0")
        norm_r = client.must("exec", {"code": NORMALIZE_LOD0_CODE, "label": "normalize_lod0"}, "exec_normalize")

        # Batch 5: Clean mesh, outward normals, smooth shading, smart UV unwrap
        client.must(
            "batch",
            {
                "steps": [
                    {"op": "mesh_edit", "args": {"op": "delete_loose", "objects": [LOD0_NAME]}},
                    {"op": "mesh_edit", "args": {"op": "degenerate", "objects": [LOD0_NAME]}},
                    {"op": "mesh_edit", "args": {"op": "normals", "objects": [LOD0_NAME]}},
                    {"op": "mesh_edit", "args": {"op": "shade_smooth", "objects": [LOD0_NAME]}},
                    {"op": "uv", "args": {"objects": [LOD0_NAME], "method": "smart", "angle_limit": 72.0, "margin": 0.008}},
                ],
                "atomic": True,
                "label": "finish_lod0_uv",
            },
            "batch_finish",
        )
        timings["build_lod0_ms"] = round((time.perf_counter() - t_build_start) * 1000.0, 2)

        # === BAKE 512x512 ALBEDO (gradient+tinted AO+bounce) & AO ===
        t_bake_start = time.perf_counter()
        client.must("exec", {"code": SETUP_BAKE_SHADERS_CODE, "label": "setup_bake_shaders"}, "exec_bake_shaders")
        # Ensure Cycles CPU for baking
        client.call("render", {"action": "configure", "engine": "CYCLES", "device": "CPU"}, "configure_cycles_bake")
        bake_alb = client.call(
            "bake",
            {"object": LOD0_NAME, "kind": "emit", "size": 512, "samples": 12, "margin": 6, "output": str(albedo_art), "connect": False, "preview_size": 0},
            "bake_albedo_512",
        )
        bake_ao = client.call(
            "bake",
            {"object": LOD0_NAME, "kind": "ao", "size": 512, "samples": 16, "margin": 6, "output": str(ao_art), "connect": False, "preview_size": 0},
            "bake_ao_512",
        )
        if not bake_alb["ok"] or not bake_ao["ok"]:
            raise RuntimeError(f"MCP bake failed. albedo={bake_alb['text'][:300]} | ao={bake_ao['text'][:300]}")
        # Copy baked textures to Unity Textures folder
        shutil.copy2(albedo_art, albedo_unity)
        shutil.copy2(ao_art, ao_unity)

        # Collapse temporary materials -> strictly 2 final materials (M_W01_Tree_Atlas, M_W01_Tree_Glow)
        col_r = client.must("exec", {"code": make_collapse_materials_code(str(albedo_art), str(ao_art)), "label": "collapse_to_2_mats"}, "exec_collapse_mats")
        timings["bake_and_collapse_ms"] = round((time.perf_counter() - t_bake_start) * 1000.0, 2)

        # === GENERATE LOD1 (~50%) & LOD2 (~26%) ===
        t_lod_start = time.perf_counter()
        client.must("object", {"action": "duplicate", "objects": [LOD0_NAME], "name": LOD1_NAME}, "dup_lod1")
        client.must("object", {"action": "duplicate", "objects": [LOD0_NAME], "name": LOD2_NAME}, "dup_lod2")
        lod_code = f"""
import bpy
def make_lod(src_name, dst_name, ratio):
    # Find duplicated object matching dst_name (duplicate may append .001 if name ignored)
    obj = bpy.data.objects.get(dst_name)
    if obj is None:
        cands = [o for o in bpy.data.objects if o.name.startswith(src_name + ".") and o.type == "MESH"]
        cands.sort(key=lambda o: o.name)
        obj = cands[0]
        obj.name = dst_name
    obj.data = obj.data.copy()
    obj.data.name = "MESH_" + dst_name
    mod = obj.modifiers.new("LodDecimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = ratio
    mod.delimit = {{"MATERIAL"}}
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier="LodDecimate")
    for v in obj.data.vertices:
        if v.co.z < 0.0:
            v.co.z = 0.0
    tris = sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)
    return tris, len(obj.data.vertices), len(obj.data.materials)

t1 = make_lod("{LOD0_NAME}", "{LOD1_NAME}", 0.50)
t2 = make_lod("{LOD0_NAME}", "{LOD2_NAME}", 0.25)
print(f"LODS_OK LOD1={{t1}} LOD2={{t2}}")
"""
        lod_r = client.must("exec", {"code": lod_code, "label": "decimate_lods"}, "exec_decimate_lods")
        client.must(
            "batch",
            {
                "steps": [
                    {"op": "mesh_edit", "args": {"op": "delete_loose", "objects": [LOD1_NAME, LOD2_NAME]}},
                    {"op": "mesh_edit", "args": {"op": "degenerate", "objects": [LOD1_NAME, LOD2_NAME]}},
                    {"op": "mesh_edit", "args": {"op": "normals", "objects": [LOD1_NAME, LOD2_NAME]}},
                    {"op": "mesh_edit", "args": {"op": "shade_smooth", "objects": [LOD1_NAME, LOD2_NAME]}},
                ],
                "atomic": True,
                "label": "clean_lod_normals",
            },
            "batch_clean_lods",
        )
        # Pack baked textures into .blend for portability
        client.call("exec", {"code": "import bpy; bpy.ops.file.pack_all()", "label": "pack_textures"}, "pack_textures")
        timings["lod_gen_ms"] = round((time.perf_counter() - t_lod_start) * 1000.0, 2)

        # === QA INSPECT & MEASURE ===
        t_qa = time.perf_counter()
        uv_audit = client.call("uv", {"objects": [LOD0_NAME], "method": "audit"}, "uv_audit")
        insp0 = client.must("inspect", {"action": "mesh", "object": LOD0_NAME}, "inspect_lod0")
        insp1 = client.must("inspect", {"action": "mesh", "object": LOD1_NAME}, "inspect_lod1")
        insp2 = client.must("inspect", {"action": "mesh", "object": LOD2_NAME}, "inspect_lod2")
        bounds0 = client.must("measure", {"action": "bounds", "objects": [LOD0_NAME]}, "measure_bounds_lod0")
        chk0 = client.must("measure", {"action": "check", "objects": [LOD0_NAME], "profile": "game", "max_tris": 4000}, "check_lod0_game")
        chk1 = client.must("measure", {"action": "check", "objects": [LOD1_NAME], "profile": "game", "max_tris": 2200}, "check_lod1_game")
        chk2 = client.must("measure", {"action": "check", "objects": [LOD2_NAME], "profile": "game", "max_tris": 1200}, "check_lod2_game")
        timings["qa_inspect_ms"] = round((time.perf_counter() - t_qa) * 1000.0, 2)

        # === SAVE .BLEND & EXPORT FBX (LOD0+LOD1+LOD2) + GLB ===
        t_exp = time.perf_counter()
        blend_path = ART_OUT_DIR / f"{BASE_NAME}.blend"
        client.must("file", {"action": "save_as", "path": str(blend_path), "compress": True}, "save_blend")
        fbx_res = client.must(
            "file",
            {
                "action": "export",
                "path": str(UNITY_FBX_PATH),
                "objects": [LOD0_NAME, LOD1_NAME, LOD2_NAME],
                "preset": "unity",
                "verify_reimport": True,
            },
            "export_fbx_unity",
        )
        glb_path = bench_dir / f"{BASE_NAME}_v3.glb"
        glb_res = client.must(
            "file",
            {
                "action": "export",
                "path": str(glb_path),
                "objects": [LOD0_NAME, LOD1_NAME, LOD2_NAME],
                "verify_reimport": True,
            },
            "export_glb",
        )
        timings["save_and_export_ms"] = round((time.perf_counter() - t_exp) * 1000.0, 2)

        # === VISUAL PREVIEWS (hide LOD1/LOD2 for clean LOD0 renders!) ===
        t_vis = time.perf_counter()
        client.must("object", {"action": "visibility", "objects": [LOD1_NAME, LOD2_NAME], "visible": False}, "hide_lod1_lod2")
        world_sky = srgb_hex_to_linear_rgba("#D8EFEA")[:3]
        client.must(
            "stage",
            {
                "targets": [LOD0_NAME],
                "camera": [1.25, -2.35, 0.36],
                "lens": 45.0,
                "lighting": "studio",
                "world": world_sky,
                "world_strength": 0.55,
                "exposure": -1.05,
                "ground": "plane",
                "engine": "CYCLES",
                "samples": 28,
                "resolution": [640, 640],
            },
            "stage_hero",
        )
        client.call(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "for o in bpy.data.objects:\n"
                    "  if o.type == 'LIGHT':\n"
                    "    o.data.energy *= 0.42\n"
                    "  elif o.type == 'MESH' and not o.name.startswith('PROP_W01_'):\n"
                    "    m = bpy.data.materials.new('M_StageGround')\n"
                    "    m.use_nodes = True\n"
                    "    b = m.node_tree.nodes.get('Principled BSDF')\n"
                    "    b.inputs['Base Color'].default_value = (0.86, 0.80, 0.66, 1.0)\n"
                    "    b.inputs['Roughness'].default_value = 0.94\n"
                    "    o.data.materials.clear(); o.data.materials.append(m)\n"
                    "bpy.context.scene.view_settings.look = 'AgX - Medium High Contrast'\n"
                    "bpy.data.objects['PROP_W01_MAGICAL_TREE_TEST_LOD1'].hide_render = True\n"
                    "bpy.data.objects['PROP_W01_MAGICAL_TREE_TEST_LOD2'].hide_render = True\n"
                ),
                "label": "tint_ground_and_hide_render_lods",
            },
            "tint_ground",
        )
        hero_path = ART_OUT_DIR / "prop_w01_tree_hero.png"
        client.call("render", {"action": "configure", "engine": "CYCLES", "samples": 28, "resolution": [640, 640], "denoise": True, "time_limit": 30.0}, "render_configure")
        ren_r = client.must("render", {"action": "run", "output": str(hero_path)}, "render_hero")

        look_8 = client.must(
            "look",
            {
                "view": "angles", "targets": [LOD0_NAME], "isolate": True,
                "angles": ["front", "back", "left", "right", "top", "bottom", "iso", "iso_back"],
                "shading": "material", "size": 320, "labels": False,
            },
            "look_8angles",
        )
        p_8 = save_first_image(look_8, ART_OUT_DIR / "prop_w01_tree_8angles")

        look_wire = client.must(
            "look",
            {"view": "angles", "targets": [LOD0_NAME], "isolate": True, "angles": ["front", "right", "iso", "top"], "shading": "wireframe", "size": 320},
            "look_wireframe",
        )
        p_wire = save_first_image(look_wire, ART_OUT_DIR / "prop_w01_tree_wireframe")

        look_face = client.must(
            "look",
            {"view": "angles", "targets": [LOD0_NAME], "isolate": True, "angles": ["front", "back", "iso", "bottom"], "shading": "face_orientation", "size": 320},
            "look_face_orientation",
        )
        p_face = save_first_image(look_face, ART_OUT_DIR / "prop_w01_tree_face_orientation")

        # Side-by-side LOD0 | LOD1 | LOD2 comparison sheet (move LOD1/LOD2 temporarily AFTER export/save!)
        client.must("object", {"action": "visibility", "objects": [LOD1_NAME, LOD2_NAME], "visible": True}, "show_lods_for_sheet")
        client.must("object", {"action": "transform", "objects": [LOD0_NAME], "location": [-3.7, 0.0, 0.0]}, "place_lod0_sheet")
        client.must("object", {"action": "transform", "objects": [LOD1_NAME], "location": [0.0, 0.0, 0.0]}, "place_lod1_sheet")
        client.must("object", {"action": "transform", "objects": [LOD2_NAME], "location": [3.7, 0.0, 0.0]}, "place_lod2_sheet")
        look_lod_mat = client.must(
            "look",
            {"view": "angles", "targets": [LOD0_NAME, LOD1_NAME, LOD2_NAME], "isolate": True, "angles": ["front"], "shading": "material", "size": 480, "labels": False},
            "look_lods_material",
        )
        p_lod_mat = save_first_image(look_lod_mat, ART_OUT_DIR / "prop_w01_tree_lods_mat")
        look_lod_wire = client.must(
            "look",
            {"view": "angles", "targets": [LOD0_NAME, LOD1_NAME, LOD2_NAME], "isolate": True, "angles": ["front"], "shading": "wireframe", "size": 480, "labels": False},
            "look_lods_wireframe",
        )
        p_lod_wire = save_first_image(look_lod_wire, ART_OUT_DIR / "prop_w01_tree_lods_wire")
        timings["visual_preview_ms"] = round((time.perf_counter() - t_vis) * 1000.0, 2)

        # Iterative workflow micro-benchmark (after exports)
        scene_ms = [client.must("scene", {}, count_in_build=False)["ms"] for _ in range(10)]
        bounds_ms = [client.must("measure", {"action": "bounds", "objects": [LOD0_NAME]}, count_in_build=False)["ms"] for _ in range(10)]
        inspect_ms = [client.must("inspect", {"action": "mesh", "object": LOD0_NAME}, count_in_build=False)["ms"] for _ in range(10)]
        b10_steps = [
            {"op": "object", "args": {"action": "create", "kind": "ico_sphere", "name": f"Bench_{i}", "location": [20 + i * 1.5, 0, 0.5]}}
            for i in range(10)
        ]
        b10 = client.must("batch", {"steps": b10_steps, "atomic": True, "label": "bench_10"}, count_in_build=False)
        u1 = client.must("undo", {"steps": 1}, count_in_build=False)

        timings["total_script_ms"] = round((time.perf_counter() - t_total_start) * 1000.0, 2)

        summary = {
            "version": "v3",
            "tool": "rust-blender-mcp v0.5.7 (guarded)",
            "blender_version": "4.5.10 LTS",
            "timings_ms": timings,
            "build_op_count": len(client.op_log),
            "build_batch_ok": client.batch_ok,
            "build_batch_fail": client.batch_fail,
            "build_ops": client.op_log,
            "normalize_output": norm_r["text"].strip(),
            "collapse_output": col_r["text"].strip(),
            "lods_output": lod_r["text"].strip(),
            "inspect_lod0": insp0["text"].strip(),
            "inspect_lod1": insp1["text"].strip(),
            "inspect_lod2": insp2["text"].strip(),
            "bounds_lod0": bounds0["text"].strip(),
            "check_lod0": chk0["text"].strip(),
            "check_lod1": chk1["text"].strip(),
            "check_lod2": chk2["text"].strip(),
            "uv_audit_text": uv_audit["text"].strip()[:600],
            "fbx_export_text": fbx_res["text"].strip()[:400],
            "glb_export_text": glb_res["text"].strip()[:400],
            "files": {
                "blend": {"path": str(blend_path), "bytes": blend_path.stat().st_size},
                "fbx": {"path": str(UNITY_FBX_PATH), "bytes": UNITY_FBX_PATH.stat().st_size},
                "glb": {"path": str(glb_path), "bytes": glb_path.stat().st_size},
                "albedo": {"path": str(albedo_art), "bytes": albedo_art.stat().st_size},
                "ao": {"path": str(ao_art), "bytes": ao_art.stat().st_size},
                "hero": {"path": str(hero_path), "bytes": hero_path.stat().st_size},
                "angles8": {"path": str(p_8), "bytes": p_8.stat().st_size},
                "wireframe": {"path": str(p_wire), "bytes": p_wire.stat().st_size},
                "face_orientation": {"path": str(p_face), "bytes": p_face.stat().st_size},
                "lods_mat": {"path": str(p_lod_mat), "bytes": p_lod_mat.stat().st_size},
                "lods_wire": {"path": str(p_lod_wire), "bytes": p_lod_wire.stat().st_size},
            },
            "micro_benchmark_ms": {
                "scene_10x_total": round(sum(scene_ms), 2),
                "scene_10x_avg": round(sum(scene_ms) / 10.0, 2),
                "bounds_10x_total": round(sum(bounds_ms), 2),
                "bounds_10x_avg": round(sum(bounds_ms) / 10.0, 2),
                "inspect_10x_total": round(sum(inspect_ms), 2),
                "inspect_10x_avg": round(sum(inspect_ms) / 10.0, 2),
                "batch_10_create": round(b10["ms"], 2),
                "undo_1_step": round(u1["ms"], 2),
            },
            "render_ms": round(ren_r["ms"], 2),
        }
        out_json = bench_dir / "mcp_v3_bench.json"
        out_json.write_text(json.dumps(summary, indent=2), encoding="utf-8")
        print(f"[PASS] {norm_r['text'].strip()}")
        print(f"[PASS] {col_r['text'].strip()}")
        print(f"[PASS] {lod_r['text'].strip()}")
        print(f"[PASS] ops={summary['build_op_count']} batch={summary['build_batch_ok']}/{summary['build_batch_ok']+summary['build_batch_fail']} build={timings['build_lod0_ms']}ms bake={timings['bake_and_collapse_ms']}ms lod={timings['lod_gen_ms']}ms exp={timings['save_and_export_ms']}ms vis={timings['visual_preview_ms']}ms")
        print(f"[PASS] fbx={UNITY_FBX_PATH.stat().st_size}B blend={blend_path.stat().st_size}B albedo={albedo_art.stat().st_size}B ao={ao_art.stat().st_size}B")
        print(f"[PASS] saved {out_json}")
        return 0
    finally:
        if blender_pid is not None:
            try:
                client.call("session", {"action": "close", "pid": blender_pid}, count_in_build=False)
            except Exception:
                pass
        client.close()
        if blender_pid is not None:
            time.sleep(0.8)
            subprocess.run(["taskkill", "/F", "/PID", str(blender_pid)], capture_output=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--bench-dir", default=str(pathlib.Path(tempfile.gettempdir()) / "eirania_tree_bench"))
    ap.add_argument("--mcp-bin", default=resolve_mcp_bin())
    ap.add_argument("--blender", default=resolve_blender_exe())
    args = ap.parse_args()
    raise SystemExit(build_and_benchmark(pathlib.Path(args.bench_dir), args.mcp_bin, args.blender))


if __name__ == "__main__":
    main()
