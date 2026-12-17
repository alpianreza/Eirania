"""EIRANIA Phase 3 — SUP_W01_A (Burung Hantu Kayu-Lentera) Final 3D Production Builder.

Primary path: Rust Blender MCP v0.5.7 (`guarded` execution policy, 0 TCP ports, named pipe)
driving Blender 4.5.10 LTS. Also supports pure `bpy` fallback via `build_sup_w01_a_bpy.py`
which runs the exact same shared guarded code blocks without MCP.

Target specs (approved v1 concept):
  - Internal ID: SUP_W01_A (unchanged; suggested display name: Lenteru — pending sign-off)
  - Height: 0.500 m (pivot (0,0,0), feet flush at z=0, facing -Y Blender -> +Z Unity)
  - LOD0 <= 2,400 tris (plus skinned LOD1 ~50% & LOD2 ~25%)
  - Rig: 14 deform bones (Root, Pelvis, Spine, Chest, Neck, Head, Ear_L, Ear_R,
    Leaf_Stem, Wing_L, Wing_R, Tail, Foot_L, Foot_R), max 4 weights/vertex
  - Blendshapes (9 on LOD0): BS_Blink_L, BS_Blink_R, BS_Smile, BS_Surprised, BS_Sad,
    BS_Happy_Squint, jawOpen, mouthEE, mouthO (3 visemes compatible with LipSyncDriver!)
  - Materials (<= 2): M_SUP_W01_A_Body (512x512 Albedo + AO), M_SUP_W01_A_Lantern (256x256 emissive)
  - Animations (9 @ 30 fps): Idle, Blink, Fly, Land, Walk, Talk, Happy, Sad, Explain
    exported as SK_SUP_W01_A.fbx + 9 Animations/ANIM_SUP_W01_A_<Name>.fbx

Usage:
  .venv/Scripts/python.exe tools/blender/build_sup_w01_a_mcp.py [--out-json path.json]
"""

import argparse
import base64
import json
import os
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile
import time

REPO_ROOT = pathlib.Path(__file__).resolve().parents[2]
ART_DIR = REPO_ROOT / "art-source" / "supporting" / "sup_w01"
RENDER_DIR = ART_DIR / "renders_3d"
UNITY_DIR = REPO_ROOT / "unity-project" / "Assets" / "_Eirania" / "Art" / "Supporting" / "SUP_W01_A"
UNITY_TEX_DIR = UNITY_DIR / "Textures"
UNITY_ANIM_DIR = UNITY_DIR / "Animations"

BONE_NAMES = [
    "Root", "Pelvis", "Spine", "Chest", "Neck", "Head",
    "Ear_L", "Ear_R", "Leaf_Stem", "Wing_L", "Wing_R", "Tail", "Foot_L", "Foot_R",
]

BLENDSHAPE_NAMES = [
    "BS_Blink_L", "BS_Blink_R", "BS_Smile", "BS_Surprised", "BS_Sad",
    "BS_Happy_Squint", "jawOpen", "mouthEE", "mouthO",
]

# (clip_name, frame_count, loop, preview_frame)
ANIM_SPECS = [
    ("Idle", 60, True, 15),
    ("Blink", 12, False, 6),
    ("Fly", 20, True, 6),
    ("Land", 24, False, 10),
    ("Walk", 24, True, 7),
    ("Talk", 36, True, 10),
    ("Happy", 36, False, 14),
    ("Sad", 48, False, 24),
    ("Explain", 48, True, 20),
]

# (expr_label, shape_weights_dict, head_rot_deg_xyz, wing_l_z_deg, wing_r_z_deg, ear_z_deg)
# Note: on Wing_L (-Z = raise outward/up), on Wing_R (+Z = raise outward/up).
EXPR_SPECS = [
    ("Neutral", {}, (0, 0, 0), 0, 0, 0),
    ("Happy", {"BS_Smile": 1.0, "jawOpen": 0.45}, (-4, 0, 0), -26, 26, 10),
    ("Surprised", {"BS_Surprised": 1.0, "mouthO": 0.85}, (-6, 0, 0), -22, 22, 16),
    ("Curious", {"mouthEE": 0.15}, (2, 14, -6), -14, 6, 10),
    ("Sad", {"BS_Sad": 1.0}, (10, -5, 0), 8, -8, -22),
    ("Celebrating", {"BS_Happy_Squint": 1.0, "jawOpen": 0.85}, (-8, 0, 0), -96, 96, 14),
]


def resolve_mcp_bin() -> str:
    ev = os.environ.get("EIRANIA_BLENDER_MCP_BIN")
    if ev and pathlib.Path(ev).is_file():
        return ev
    wv = shutil.which("rust-blender-mcp")
    if wv:
        return wv
    home = pathlib.Path.home()
    for c in (
        home / "AppData" / "Local" / "rust-blender-mcp" / "bin" / "rust-blender-mcp.exe",
        home / ".local" / "bin" / "rust-blender-mcp",
        home / ".cargo" / "bin" / "rust-blender-mcp.exe",
    ):
        if c.is_file():
            return str(c)
    return "rust-blender-mcp"


def resolve_blender_exe() -> str:
    ev = os.environ.get("EIRANIA_BLENDER_EXE")
    if ev and pathlib.Path(ev).is_file():
        return ev
    wv = shutil.which("blender")
    if wv:
        return wv
    return str(pathlib.Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "Blender Foundation" / "Blender 4.5" / "blender.exe")


class McpClient:
    def __init__(self, mcp_bin: str, blender_exe: str):
        self.t_spawn = time.perf_counter()
        self.proc = subprocess.Popen(
            [mcp_bin, "--exec", "guarded", "--blender", blender_exe],
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, bufsize=0,
        )
        self.req_id = 0
        self.op_log = []
        self.batch_ok = 0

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
        res = self.request("initialize", {
            "protocolVersion": "2024-11-05", "capabilities": {},
            "clientInfo": {"name": "eirania-sup-w01-a", "version": "1.0"},
        })
        ms = (time.perf_counter() - self.t_spawn) * 1000.0
        self._send({"jsonrpc": "2.0", "method": "notifications/initialized", "params": {}})
        return res, ms

    def call(self, name: str, args=None, label: str = ""):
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
        self.op_log.append({"tool": name, "label": label or name, "ok": not is_err, "ms": round(ms, 2)})
        if name == "batch" and not is_err:
            self.batch_ok += 1
        return {"ok": not is_err, "ms": ms, "text": "\n".join(texts), "images": images}

    def must(self, name: str, args=None, label: str = ""):
        r = self.call(name, args, label=label)
        if not r["ok"]:
            raise RuntimeError(f"MCP {name} ({label}) failed: {r['text'][:900]}")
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


# ==============================================================================
# GUARDED BLENDER PYTHON BLOCK 1: SCULPT COMPLETE OWLET GEOMETRY (<= 2,400 tris)
# Pure bpy / bmesh / mathutils / math — zero file I/O, zero OS calls.
# ==============================================================================
CODE_BUILD_GEOMETRY = r'''
import bpy, bmesh, math
from mathutils import Vector, Matrix, Euler

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
for m in list(bpy.data.meshes):
    bpy.data.meshes.remove(m, do_unlink=True)
for a in list(bpy.data.armatures):
    bpy.data.armatures.remove(a, do_unlink=True)
for act in list(bpy.data.actions):
    bpy.data.actions.remove(act, do_unlink=True)

# Material IDs baked in BakeMeta (R = region_id/10, G = u_local, B = v_local, A = 1)
# Regions: 0=body_wood, 1=leaf_cap, 2=twig, 3=eye, 4=eyelid, 5=beak_outer, 6=beak_inner, 7=foot, 8=wing, 9=tail
# Heart lantern gets separate material slot `M_SUP_W01_A_Lantern`.

def ensure_mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)

m_body = ensure_mat("TMP_SUP_Body_Bake")
m_lantern = ensure_mat("M_SUP_W01_A_Lantern")

def new_mesh_obj(name, bm, mat, meta_fn=None):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.verts.ensure_lookup_table()
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ca = me.color_attributes.new(name="BakeMeta", type="FLOAT_COLOR", domain="POINT")
    if meta_fn is not None:
        for i, v in enumerate(me.vertices):
            ca.data[i].color = meta_fn(v.co)
    else:
        for i in range(len(me.vertices)):
            ca.data[i].color = (0.0, 0.5, 0.5, 1.0)
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = True
    return obj

def loft_rings(bm, rings, cap_bot=True, cap_top=True, bot_pt=None, top_pt=None):
    sides = len(rings[0])
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(sides):
            sn = (s + 1) % sides
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
    if cap_bot:
        if bot_pt is None:
            bot_pt = sum((v.co for v in rings[0]), Vector()) / sides
        cb = bm.verts.new(bot_pt)
        for s in range(sides):
            sn = (s + 1) % sides
            bm.faces.new((rings[0][sn], rings[0][s], cb))
    if cap_top:
        if top_pt is None:
            top_pt = sum((v.co for v in rings[-1]), Vector()) / sides
        ct = bm.verts.new(top_pt)
        for s in range(sides):
            sn = (s + 1) % sides
            bm.faces.new((rings[-1][s], rings[-1][sn], ct))

# 1. Unified Chibi Body + Head (24 sides x 15 rings = 720 tris)
# Profile matching sup_w01_a_turnaround_v1.jpg (0.030m bottom -> 0.432m crown dome)
profile = [
    # (z, rx, ry, y_shift, front_flat)
    (0.036, 0.056, 0.050, 0.002, 0.00),
    (0.054, 0.088, 0.080, 0.000, 0.00),
    (0.082, 0.112, 0.104, -0.003, 0.02),
    (0.118, 0.125, 0.116, -0.005, 0.03),
    (0.158, 0.128, 0.119, -0.006, 0.03),
    (0.198, 0.122, 0.113, -0.004, 0.02),
    (0.232, 0.111, 0.103, -0.002, 0.01),
    (0.256, 0.104, 0.097, 0.000, 0.00),  # cozy soft neck pinch
    (0.278, 0.121, 0.112, -0.002, 0.02),
    (0.308, 0.136, 0.125, -0.003, 0.06), # plump cheeks
    (0.340, 0.141, 0.129, -0.002, 0.08), # wide face/eye band (slightly flattened front)
    (0.372, 0.137, 0.126, 0.000, 0.06),
    (0.400, 0.121, 0.112, 0.002, 0.02),
    (0.420, 0.092, 0.086, 0.003, 0.00),
    (0.431, 0.048, 0.044, 0.003, 0.00),
]
bm = bmesh.new()
sides = 22
rings = []
for z, rx, ry, ysh, fflat in profile:
    ring = []
    for s in range(sides):
        ang = (2.0 * math.pi * s) / sides
        cx, sy = math.cos(ang), math.sin(ang)
        x = cx * rx
        y = sy * ry + ysh
        # Gentle flattening on front face (-Y) + subtle brow bulge above eyes
        if sy < 0.0:
            front_w = (-sy) ** 1.6
            y += front_w * ry * fflat
        ring.append(bm.verts.new(Vector((x, y, z))))
    rings.append(ring)
loft_rings(bm, rings, bot_pt=Vector((0.0, 0.002, 0.028)), top_pt=Vector((0.0, 0.003, 0.436)))
new_mesh_obj("Part_Body", bm, m_body, lambda p: (0.0, 0.5, 0.5, 1.0))

# 2. Cute Rounded Ear Tufts (Ear_L +X, Ear_R -X) — 8 sides x 4 rings = 64 tris each (128 total)
for side_name, sx in (("Ear_L", 1.0), ("Ear_R", -1.0)):
    bm = bmesh.new()
    pts = [
        (Vector((sx * 0.096, 0.004, 0.394)), 0.032, 0.024),
        (Vector((sx * 0.116, 0.005, 0.412)), 0.026, 0.020),
        (Vector((sx * 0.132, 0.006, 0.429)), 0.018, 0.014),
        (Vector((sx * 0.143, 0.006, 0.443)), 0.009, 0.008),
    ]
    er = []
    for p, r1, r2 in pts:
        ring = []
        for s in range(8):
            a = 2.0 * math.pi * s / 8
            # Cross-section strictly perpendicular to outward/upward tuft tangent (sx, 0, 1)
            ring.append(bm.verts.new(p + Vector((-sx * math.cos(a) * r1 * 0.72, math.sin(a) * r2, math.cos(a) * r1 * 0.72))))
        er.append(ring)
    loft_rings(bm, er, top_pt=Vector((sx * 0.147, 0.006, 0.448)))
    new_mesh_obj(f"Part_{side_name}", bm, m_body, lambda p: (0.0, 0.5, 0.5, 1.0))

# 3. Sage-Green Leaf Beret Cap (12 sides x 3 rings, thickened plump cushion) + Curved Twig Stem
# Cap: top + rim + bottom = ~120 tris
bm = bmesh.new()
cap_sides = 12
cap_radii = [(0.040, 0.034, 0.013), (0.078, 0.064, 0.006), (0.104, 0.084, -0.006)]
top_rings, bot_rings = [], []
for r_x, r_y, dz in cap_radii:
    tr, br = [], []
    for s in range(cap_sides):
        a = 2.0 * math.pi * s / cap_sides
        cx, sy = math.cos(a), math.sin(a)
        # Charming organic leaf wave & slight curled upturned left edge (+X) matching turnaround
        wave = 0.010 * math.sin(a * 2.0 + 0.4) + (0.018 * max(0.0, cx) ** 1.6) * (r_x / 0.104)
        # Hug the rounded crown dome cleanly ON TOP without dipping inside head (no dark AO poke-through)
        dome = -0.022 * ((r_x / 0.104) ** 2)
        # Gentle pointed leaf tip toward -X (viewer's left in front view)
        tip_stretch = 1.14 if cx < -0.5 else 1.0
        x = cx * r_x * tip_stretch
        y = sy * r_y
        z_mid = 0.450 + dome + wave
        thick = 0.011 * (1.0 - 0.42 * (r_x / 0.104))
        tr.append(bm.verts.new(Vector((x, y, z_mid + thick))))
        br.append(bm.verts.new(Vector((x, y, z_mid - thick))))
    top_rings.append(tr)
    bot_rings.append(br)
# Connect top center -> outer -> bottom center
ct = bm.verts.new(Vector((0.0, 0.0, 0.464)))
cb = bm.verts.new(Vector((0.0, 0.0, 0.438)))
for s in range(cap_sides):
    sn = (s + 1) % cap_sides
    bm.faces.new((ct, top_rings[0][s], top_rings[0][sn]))
    bm.faces.new((cb, bot_rings[0][sn], bot_rings[0][s]))
for i in range(len(cap_radii) - 1):
    for s in range(cap_sides):
        sn = (s + 1) % cap_sides
        bm.faces.new((top_rings[i][s], top_rings[i + 1][s], top_rings[i + 1][sn], top_rings[i][sn]))
        bm.faces.new((bot_rings[i][sn], bot_rings[i + 1][sn], bot_rings[i + 1][s], bot_rings[i][s]))
for s in range(cap_sides):
    sn = (s + 1) % cap_sides
    bm.faces.new((top_rings[-1][s], bot_rings[-1][s], bot_rings[-1][sn], top_rings[-1][sn]))
new_mesh_obj("Part_LeafCap", bm, m_body, lambda p: (0.1, (p.x / 0.12) * 0.5 + 0.5, (p.y / 0.09) * 0.5 + 0.5, 1.0))

# Curved brown twig stem reaching exact top z = 0.500 m (6 sides x 4 rings = 48 tris)
bm = bmesh.new()
twig_pts = [
    (Vector((-0.016, 0.002, 0.442)), 0.011),
    (Vector((-0.022, 0.002, 0.460)), 0.009),
    (Vector((-0.032, 0.001, 0.478)), 0.008),
    (Vector((-0.044, 0.000, 0.495)), 0.009),
]
tw_rings = []
for p, r in twig_pts:
    ring = [bm.verts.new(p + Vector((math.cos(2*math.pi*s/6)*r, math.sin(2*math.pi*s/6)*r, 0.0))) for s in range(6)]
    tw_rings.append(ring)
loft_rings(bm, tw_rings, top_pt=Vector((-0.048, 0.000, 0.500)))
new_mesh_obj("Part_Twig", bm, m_body, lambda p: (0.2, 0.5, 0.5, 1.0))

# 4. Big Glossy Expressive Eyes (12 sides x 7 rings = 144 tris each, 288 total)
# + Upper & Lower Eyelid Hoods (7 arcs x 2 rings = 28 tris each -> 112 total)
EYE_SPECS = [
    ("L", Vector((0.056, -0.106, 0.340)), math.radians(15.0)),
    ("R", Vector((-0.056, -0.106, 0.340)), math.radians(-15.0)),
]
for sfx, ec, yaw in EYE_SPECS:
    rot = Matrix.Rotation(yaw, 4, "Z")
    # Eye dome facing -Y in local space (rx=0.036, ry=0.024, rz=0.038), 14x7 = 168 tris each
    rx, ry, rz = 0.036, 0.024, 0.038
    bm = bmesh.new()
    segs, rcnt = 14, 7
    er = []
    for ri in range(1, rcnt):
        phi = math.pi * ri / rcnt  # 0 at front pole (-Y), pi at back (+Y)
        sp, cp = math.sin(phi), math.cos(phi)
        ring = []
        for s in range(segs):
            th = 2.0 * math.pi * s / segs
            lp = Vector((math.cos(th) * sp * rx, -cp * ry, math.sin(th) * sp * rz))
            ring.append(bm.verts.new(ec + (rot @ lp)))
        er.append(ring)
    loft_rings(
        bm, er,
        bot_pt=ec + (rot @ Vector((0, -ry, 0))),
        top_pt=ec + (rot @ Vector((0, ry, 0))),
    )
    inv_rot = rot.inverted()
    def make_eye_meta(center=ec, ir=inv_rot):
        def fn(p):
            lp = ir @ (p - center)
            u = max(0.0, min(1.0, (lp.x / 0.036) * 0.5 + 0.5))
            v = max(0.0, min(1.0, (lp.z / 0.038) * 0.5 + 0.5))
            return (0.3, u, v, 1.0)
        return fn
    new_mesh_obj(f"Part_Eye_{sfx}", bm, m_body, make_eye_meta())

    # Upper & Lower Eyelid curved shell hoods (tucked neatly inside brow in Basis,
    # sweeping forward cleanly over the eyeball when blendshapes activate).
    # j=0..nv maps cleanly to lash edge (Up: j=0 is bottom lash edge; Lo: j=nv is top lash edge).
    for lid_kind, v0, v1 in (("Up", 0.78, 0.94), ("Lo", -0.94, -0.78)):
        bm = bmesh.new()
        lrx, lry, lrz = rx + 0.0022, ry - 0.0030, rz + 0.0022
        nu, nv = 7, 4
        grid = []
        v_uv_meta = {}
        v_lid_uv = {}
        for j in range(nv + 1):
            tv = j / nv
            ang_v = (v0 + (v1 - v0) * tv) * (math.pi * 0.5)
            row = []
            for i in range(nu + 1):
                tu = (i / nu) * 2.0 - 1.0  # -1..+1 across eye width
                ang_u = tu * (math.pi * 0.48)
                lp = Vector((
                    math.sin(ang_u) * math.cos(ang_v) * lrx,
                    -math.cos(ang_u) * math.cos(ang_v) * lry,
                    math.sin(ang_v) * lrz,
                ))
                bv = bm.verts.new(ec + (rot @ lp))
                # Store lash-rim distance in G (0 = lash rim, 1 = outer skin) & exact tv in B
                is_lash = (j == 0) if lid_kind == "Up" else (j == nv)
                v_uv_meta[bv] = (0.4, 0.0 if is_lash else 1.0, tv, 1.0)
                v_lid_uv[bv] = (i / nu, tv, 1.0 if lid_kind == "Up" else 0.0, 1.0)
                row.append(bv)
            grid.append(row)
        for j in range(nv):
            for i in range(nu):
                f = bm.faces.new((grid[j][i], grid[j][i+1], grid[j+1][i+1], grid[j+1][i]))
                f.normal_update()
                if f.normal.dot(f.calc_center_median() - ec) < 0.0:
                    f.normal_flip()
        bm.verts.ensure_lookup_table()
        me_l = bpy.data.meshes.new(f"Part_Lid{lid_kind}_{sfx}")
        bm.to_mesh(me_l)
        ca_l = me_l.color_attributes.new(name="BakeMeta", type="FLOAT_COLOR", domain="POINT")
        ca_u = me_l.color_attributes.new(name="LidUV", type="FLOAT_COLOR", domain="POINT")
        for idx_v, bv in enumerate(bm.verts):
            ca_l.data[idx_v].color = v_uv_meta[bv]
            ca_u.data[idx_v].color = v_lid_uv[bv]
        bm.free()
        ob_l = bpy.data.objects.new(f"Part_Lid{lid_kind}_{sfx}", me_l)
        bpy.context.collection.objects.link(ob_l)
        ob_l.data.materials.append(m_body)
        for p in me_l.polygons:
            p.use_smooth = True

# 5. Split Rounded Beak (Upper + Lower) — 8 sides x 3 rings each = 96 tris total
# Upper beak (cute plump rounded diamond pointing gently down-forward)
bm = bmesh.new()
ub_pts = [
    (Vector((0.0, -0.116, 0.315)), 0.022, 0.015),
    (Vector((0.0, -0.136, 0.312)), 0.018, 0.013),
    (Vector((0.0, -0.151, 0.305)), 0.010, 0.008),
]
ur = []
for p, rx, rz in ub_pts:
    ring = []
    for s in range(8):
        a = 2.0 * math.pi * s / 8
        cx, sz = math.cos(a), math.sin(a)
        # Flatten underside slightly for crisp beak line
        zz = sz * rz * (0.55 if sz < 0 else 1.05)
        ring.append(bm.verts.new(p + Vector((cx * rx, 0.0, zz))))
    ur.append(ring)
loft_rings(bm, ur, top_pt=Vector((0.0, -0.158, 0.299)))
new_mesh_obj("Part_BeakUp", bm, m_body, lambda p: (0.5, 0.5, 1.0 if p.z > 0.308 else 0.0, 1.0))

# Lower beak (tucked neatly underneath, hinged at (0, -0.120, 0.306))
bm = bmesh.new()
lb_pts = [
    (Vector((0.0, -0.118, 0.306)), 0.018, 0.010),
    (Vector((0.0, -0.134, 0.303)), 0.014, 0.008),
    (Vector((0.0, -0.146, 0.300)), 0.008, 0.005),
]
lr = []
for p, rx, rz in lb_pts:
    ring = []
    for s in range(8):
        a = 2.0 * math.pi * s / 8
        cx, sz = math.cos(a), math.sin(a)
        zz = sz * rz * (0.45 if sz > 0 else 1.0)
        ring.append(bm.verts.new(p + Vector((cx * rx, 0.0, zz))))
    lr.append(ring)
loft_rings(bm, lr, top_pt=Vector((0.0, -0.151, 0.298)))
new_mesh_obj("Part_BeakLo", bm, m_body, lambda p: (0.6 if p.z > 0.304 else 0.5, 0.5, 0.0, 1.0))

# 6. Quilted Glowing Heart-Shaped Lantern (24 segs x 3 rings = 144 tris) -> M_SUP_W01_A_Lantern
bm = bmesh.new()
h_segs = 24
h_center = Vector((0.0, -0.114, 0.166))
h_scale_x, h_scale_z = 0.0036, 0.0037
h_rings = []
for rf, dy in ((0.36, -0.015), (0.72, -0.011), (1.00, 0.002)):
    ring = []
    for s in range(h_segs):
        t = (2.0 * math.pi * s) / h_segs
        hx = 16.0 * (math.sin(t) ** 3) * h_scale_x * rf
        hz = (13.0 * math.cos(t) - 5.0 * math.cos(2*t) - 2.0 * math.cos(3*t) - math.cos(4*t)) * h_scale_z * rf
        # Follow gentle torso cylinder curvature
        curve_y = (hx * hx) * 2.8 + (hz * hz) * 1.4
        ring.append(bm.verts.new(h_center + Vector((hx, dy + curve_y, hz))))
    h_rings.append(ring)
loft_rings(bm, h_rings, bot_pt=h_center + Vector((0.0, -0.017, 0.0)), top_pt=h_center + Vector((0.0, 0.012, 0.0)))
new_mesh_obj("Part_HeartLantern", bm, m_lantern, lambda p: (0.99, (p.x / 0.062) * 0.5 + 0.5, ((p.z - 0.166) / 0.058) * 0.5 + 0.5, 1.0))

# 7. Sculpted Rounded Scalloped Wings (10 sides x 5 rings = 100 tris each, 200 total)
for sfx, sx in (("Wing_L", 1.0), ("Wing_R", -1.0)):
    bm = bmesh.new()
    # Slight relaxed A-pose (~22 deg outward droop) for clean rigging & flapping
    w_pts = [
        (Vector((sx * 0.106, 0.004, 0.224)), 0.022, 0.044),
        (Vector((sx * 0.130, 0.008, 0.194)), 0.026, 0.054),
        (Vector((sx * 0.150, 0.012, 0.160)), 0.023, 0.050),
        (Vector((sx * 0.164, 0.015, 0.128)), 0.017, 0.038),
        (Vector((sx * 0.173, 0.018, 0.104)), 0.010, 0.022),
    ]
    wr = []
    for idx, (p, rx_thick, ry_chord) in enumerate(w_pts):
        ring = []
        for s in range(10):
            a = 2.0 * math.pi * s / 10
            cx, sy = math.cos(a), math.sin(a)
            # Subtle rounded feather-scallop bump along trailing/back edge (+Y)
            scallop = 1.0 + (0.08 * math.sin(a * 3.0) if (sy > 0.2 and idx >= 2) else 0.0)
            # Gentle concave cup hugging the torso
            cup_x = -sx * (sy * sy) * 0.008
            ring.append(bm.verts.new(p + Vector((cx * rx_thick + cup_x, sy * ry_chord * scallop, 0.0))))
        wr.append(ring)
    loft_rings(bm, wr, top_pt=Vector((sx * 0.178, 0.020, 0.092)))
    new_mesh_obj(f"Part_{sfx}", bm, m_body, lambda p: (0.8, 0.5, 0.5, 1.0))

# 8. Fanned Rounded 3-Feather Tail (3 tiny plump paddles, 6 sides x 3 rings = 36 tris each -> 108 total)
bm = bmesh.new()
for yaw_deg, length, wid in ((-26, 0.068, 0.022), (0, 0.078, 0.025), (26, 0.068, 0.022)):
    rm = Matrix.Rotation(math.radians(yaw_deg), 4, "Z")
    base = Vector((0.0, 0.096, 0.074))
    tr = []
    for frac, r_w, r_z in ((0.0, wid * 0.72, 0.010), (0.55, wid, 0.011), (0.90, wid * 0.72, 0.008)):
        c = base + (rm @ Vector((0.0, frac * length, -frac * 0.024)))
        ring = [bm.verts.new(c + (rm @ Vector((math.cos(2*math.pi*s/6)*r_w, 0.0, math.sin(2*math.pi*s/6)*r_z)))) for s in range(6)]
        tr.append(ring)
    loft_rings(bm, tr, top_pt=base + (rm @ Vector((0.0, length * 1.06, -0.028))))
new_mesh_obj("Part_Tail", bm, m_body, lambda p: (0.9, 0.5, 0.5, 1.0))

# 9. Stubby Rounded Golden-Orange Feet (Foot_L +X, Foot_R -X)
# Each foot: ankle pad (20 tris) + 3 splayed plump toes (6 sides x 3 rings = 36 tris each) = 128 tris x 2 = 256
for sfx, sx in (("Foot_L", 1.0), ("Foot_R", -1.0)):
    bm = bmesh.new()
    fc = Vector((sx * 0.062, -0.004, 0.022))
    # Ankle pad
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.024, matrix=Matrix.Translation(fc + Vector((0, 0, 0.008))) @ Matrix.Diagonal((1.05, 1.15, 0.85, 1.0)))
    for yaw_deg, tlen in ((-30, 0.044), (0, 0.052), (30, 0.044)):
        rm = Matrix.Rotation(math.radians(yaw_deg + sx * 8), 4, "Z")
        tr = []
        for frac, rad in ((0.12, 0.0125), (0.55, 0.0135), (0.88, 0.011)):
            c = fc + (rm @ Vector((0.0, -frac * tlen, -0.010)))
            ring = []
            for s in range(6):
                a = 2.0 * math.pi * s / 6
                pos = c + (rm @ Vector((math.cos(a) * rad, 0.0, math.sin(a) * rad * 0.82)))
                if pos.z < 0.0:
                    pos.z = 0.0
                ring.append(bm.verts.new(pos))
            tr.append(ring)
        tip = fc + (rm @ Vector((0.0, -tlen * 1.08, -0.011)))
        tip.z = max(0.002, tip.z)
        loft_rings(bm, tr, top_pt=tip)
    new_mesh_obj(f"Part_{sfx}", bm, m_body, lambda p: (0.7, 0.5, 0.5, 1.0))

# Create bone-part vertex groups BEFORE joining so weight painting is 100% deterministic & clean!
def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / max(1e-5, e1 - e0)))
    return t * t * (3.0 - 2.0 * t)

def set_w(obj, v_idx, bone, w):
    if w <= 1e-4:
        return
    vg = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
    vg.add([v_idx], w, "REPLACE")

# Tag facial parts for clean blendshape lookup via vertex groups (`_SEL_*` removed before final export? Keep tiny or use names!)
part_report = {}
for o in list(bpy.data.objects):
    if o.type != "MESH":
        continue
    me = o.data
    part_report[o.name] = sum(max(0, len(p.vertices) - 2) for p in me.polygons)
    if o.name in ("Part_Eye_L","Part_Eye_R","Part_LidUp_L","Part_LidUp_R","Part_LidLo_L","Part_LidLo_R","Part_BeakUp","Part_BeakLo"):
        sg = o.vertex_groups.new(name="_" + o.name)
        sg.add(list(range(len(me.vertices))), 1.0, "REPLACE")

    if o.name == "Part_Body":
        for i, v in enumerate(me.vertices):
            z = v.co.z
            # Smooth vertical spine chain weights (Pelvis -> Spine -> Chest -> Neck -> Head)
            w_pel = 1.0 - smoothstep(0.09, 0.17, z)
            w_spi = smoothstep(0.09, 0.17, z) * (1.0 - smoothstep(0.16, 0.22, z))
            w_chs = smoothstep(0.16, 0.22, z) * (1.0 - smoothstep(0.22, 0.27, z))
            w_nck = smoothstep(0.22, 0.27, z) * (1.0 - smoothstep(0.26, 0.30, z))
            w_hd = smoothstep(0.26, 0.30, z)
            tot = w_pel + w_spi + w_chs + w_nck + w_hd
            if tot > 0:
                set_w(o, i, "Pelvis", w_pel / tot)
                set_w(o, i, "Spine", w_spi / tot)
                set_w(o, i, "Chest", w_chs / tot)
                set_w(o, i, "Neck", w_nck / tot)
                set_w(o, i, "Head", w_hd / tot)
            # Subtle cheek zone tag for smile/squint lift
            if z > 0.285 and z < 0.335 and v.co.y < -0.075 and abs(v.co.x) > 0.045:
                set_w(o, i, "_Cheek", 1.0)
    elif o.name in ("Part_Ear_L", "Part_Ear_R"):
        bn = o.name.replace("Part_", "")
        for i, v in enumerate(me.vertices):
            t = smoothstep(0.394, 0.422, v.co.z)
            set_w(o, i, bn, t)
            set_w(o, i, "Head", 1.0 - t)
    elif o.name == "Part_LeafCap":
        for i, v in enumerate(me.vertices):
            r = math.hypot(v.co.x, v.co.y)
            t = 0.55 + 0.45 * smoothstep(0.02, 0.09, r)
            set_w(o, i, "Leaf_Stem", t)
            set_w(o, i, "Head", 1.0 - t)
    elif o.name == "Part_Twig":
        for i in range(len(me.vertices)):
            set_w(o, i, "Leaf_Stem", 1.0)
    elif o.name in ("Part_Eye_L","Part_Eye_R","Part_LidUp_L","Part_LidUp_R","Part_LidLo_L","Part_LidLo_R","Part_BeakUp","Part_BeakLo"):
        for i in range(len(me.vertices)):
            set_w(o, i, "Head", 1.0)
    elif o.name == "Part_HeartLantern":
        for i in range(len(me.vertices)):
            set_w(o, i, "Chest", 1.0)
    elif o.name in ("Part_Wing_L", "Part_Wing_R"):
        bn = o.name.replace("Part_", "")
        for i, v in enumerate(me.vertices):
            t = smoothstep(0.104, 0.132, abs(v.co.x))
            set_w(o, i, bn, max(0.30, t))
            set_w(o, i, "Chest", min(0.70, 1.0 - t))
    elif o.name == "Part_Tail":
        for i, v in enumerate(me.vertices):
            t = smoothstep(0.094, 0.125, v.co.y)
            set_w(o, i, "Tail", max(0.45, t))
            set_w(o, i, "Pelvis", min(0.55, 1.0 - t))
    elif o.name in ("Part_Foot_L", "Part_Foot_R"):
        bn = o.name.replace("Part_", "")
        for i, v in enumerate(me.vertices):
            t = 1.0 - 0.18 * smoothstep(0.028, 0.044, v.co.z)
            set_w(o, i, bn, t)
            set_w(o, i, "Pelvis", 1.0 - t)

# Join all parts into SK_SUP_W01_A_LOD0
body_obj = bpy.data.objects["Part_Body"]
bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects:
    if o.type == "MESH":
        o.select_set(True)
bpy.context.view_layer.objects.active = body_obj
bpy.ops.object.join()
lod0 = bpy.context.active_object
lod0.name = "SK_SUP_W01_A_LOD0"
lod0.data.name = "MESH_SK_SUP_W01_A_LOD0"

# Enforce exact height = 0.500 m, min_z = 0.000 m, pivot = (0,0,0)
wvs = [v.co.copy() for v in lod0.data.vertices]
min_z, max_z = min(v.z for v in wvs), max(v.z for v in wvs)
sf = 0.500 / (max_z - min_z)
for v in lod0.data.vertices:
    v.co.z = max(0.0, v.co.z - min_z)
    v.co *= sf
lod0.location = lod0.rotation_euler = (0, 0, 0)
lod0.scale = (1, 1, 1)
lod0.data.update()

total_tris = sum(max(0, len(p.vertices) - 2) for p in lod0.data.polygons)
assert total_tris <= 2400, f"LOD0 tris {total_tris} exceeds 2400! parts={part_report}"
print(f"GEOM_OK verts={len(lod0.data.vertices)} polys={len(lod0.data.polygons)} tris={total_tris} scale_factor={sf:.4f} parts={part_report}")
'''

# ==============================================================================
# GUARDED BLOCK 2: PROCEDURAL PAINTERLY SHADERS (Body 512x512 + Lantern 256x256)
# ==============================================================================
CODE_SETUP_SHADERS = r'''
import bpy, math

def hex_lin(h):
    h = h.lstrip("#")
    vals = [int(h[i:i+2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in vals) + (1.0,)

# Bake procedural painterly colors directly into a UV-mapped 512x512 shader using Blender nodes
# (Zero direct-lighting noise, exact turnaround palette & crisp glossy eyes!)
mat = bpy.data.materials["TMP_SUP_Body_Bake"]
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial")
emit = nt.nodes.new("ShaderNodeEmission")
emit.inputs["Strength"].default_value = 1.0
nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])

# Wait: for ultra-crisp facial heart mask, rosy cheeks, glossy eyes with 2 catchlights, leaf veins,
# and eyelid lash rims without 100 fragile shader nodes, we paint `T_SUP_W01_A_Albedo` cleanly in
# a node tree combining: (1) wood grain + AO node + height gradient, and (2) exact rasterized
# per-region UV pixel map via Blender `bpy.data.images` pixels? Wait: `pixels` in Blender Python
# writes an image in RAM with ZERO file I/O (100% guarded-safe!), AND for the body UV islands
# Cycles `EMIT` bake gives smooth hardware-anti-aliased sampling of object-space coordinates!
# So let's use clean compact shader math helpers for object-space masks + Cycles AO!

geom = nt.nodes.new("ShaderNodeNewGeometry")
sep_p = nt.nodes.new("ShaderNodeSeparateXYZ")
nt.links.new(geom.outputs["Position"], sep_p.inputs["Vector"])

attr = nt.nodes.new("ShaderNodeAttribute")
attr.attribute_name = "BakeMeta"
sep_m = nt.nodes.new("ShaderNodeSeparateColor")
nt.links.new(attr.outputs["Color"], sep_m.inputs["Color"])

ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
ao.samples = 16
ao.only_local = True
ao.inputs["Distance"].default_value = 0.095
ramp_ao = nt.nodes.new("ShaderNodeValToRGB")
ramp_ao.color_ramp.elements[0].position = 0.18
ramp_ao.color_ramp.elements[0].color = hex_lin("#4D2E22")
ramp_ao.color_ramp.elements[1].position = 0.90
ramp_ao.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)
nt.links.new(ao.outputs["AO"], ramp_ao.inputs["Fac"])

def math_op(op, a, b=None, clamp=False):
    n = nt.nodes.new("ShaderNodeMath")
    n.operation = op
    n.use_clamp = clamp
    if isinstance(a, (int, float)): n.inputs[0].default_value = a
    else: nt.links.new(a, n.inputs[0])
    if b is not None:
        if isinstance(b, (int, float)): n.inputs[1].default_value = b
        else: nt.links.new(b, n.inputs[1])
    return n.outputs["Value"]

def map_r(val, f0, f1, t0=0.0, t1=1.0, clamp=True):
    n = nt.nodes.new("ShaderNodeMapRange")
    n.clamp = clamp
    n.interpolation_type = "SMOOTHSTEP"
    n.inputs["From Min"].default_value = f0
    n.inputs["From Max"].default_value = f1
    n.inputs["To Min"].default_value = t0
    n.inputs["To Max"].default_value = t1
    if isinstance(val, (int, float)): n.inputs["Value"].default_value = val
    else: nt.links.new(val, n.inputs["Value"])
    return n.outputs["Result"]

def mix_col(fac, ca, cb, blend="MIX"):
    n = nt.nodes.new("ShaderNodeMix")
    n.data_type = "RGBA"
    n.blend_type = blend
    n.clamp_factor = True
    if isinstance(fac, (int, float)): n.inputs["Factor"].default_value = fac
    else: nt.links.new(fac, n.inputs["Factor"])
    if isinstance(ca, tuple): n.inputs["A"].default_value = ca
    else: nt.links.new(ca, n.inputs["A"])
    if isinstance(cb, tuple): n.inputs["B"].default_value = cb
    else: nt.links.new(cb, n.inputs["B"])
    return n.outputs["Result"]

def is_region(code_val):
    diff = math_op("ABSOLUTE", math_op("SUBTRACT", sep_m.outputs["Red"], code_val))
    return math_op("LESS_THAN", diff, 0.04)

# --- Wood grain base (#5E3A2E -> #8D5B4C -> #B07960) ---
tc = nt.nodes.new("ShaderNodeTexCoord")
mp = nt.nodes.new("ShaderNodeMapping")
mp.inputs["Scale"].default_value = (18.0, 18.0, 4.2)
nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
ns = nt.nodes.new("ShaderNodeTexNoise")
ns.inputs["Scale"].default_value = 3.2
ns.inputs["Detail"].default_value = 4.0
ns.inputs["Roughness"].default_value = 0.55
nt.links.new(mp.outputs["Vector"], ns.inputs["Vector"])

wood_h = map_r(sep_p.outputs["Z"], 0.03, 0.43, 0.15, 0.88)
wood_n = map_r(ns.outputs["Fac"], 0.25, 0.75, -0.18, 0.18)
wood_fac = math_op("ADD", wood_h, wood_n, clamp=True)
ramp_w = nt.nodes.new("ShaderNodeValToRGB")
ramp_w.color_ramp.elements[0].color = hex_lin("#603B2F")
ramp_w.color_ramp.elements[1].color = hex_lin("#B47D64")
ramp_w.color_ramp.elements.new(0.48).color = hex_lin("#8D5B4C")
nt.links.new(wood_fac, ramp_w.inputs["Fac"])
col_wood = ramp_w.outputs["Color"]

# Subtle darker feather-ridge lines on wings (region 0.8) & tail (0.9)
wing_wave = nt.nodes.new("ShaderNodeTexWave")
wing_wave.wave_type = "BANDS"
wing_wave.bands_direction = "Z"
wing_wave.inputs["Scale"].default_value = 11.0
wing_wave.inputs["Distortion"].default_value = 2.6
nt.links.new(tc.outputs["Object"], wing_wave.inputs["Vector"])
col_wing = mix_col(map_r(wing_wave.outputs["Fac"], 0.15, 0.85, 0.0, 0.28), col_wood, hex_lin("#633C2E"))

# --- Front cream heart-shaped facial disc + plush cream belly (on body region 0.0, y < -0.025) ---
px, py, pz = sep_p.outputs["X"], sep_p.outputs["Y"], sep_p.outputs["Z"]
ax = math_op("ABSOLUTE", px)
front_mask = map_r(py, -0.015, -0.075, 0.0, 1.0)

# Two soft circular lobes over each eye creating owl heart-mask with V dip at x=0!
dx_lobe = math_op("SUBTRACT", ax, 0.052)
dz_lobe = math_op("SUBTRACT", pz, 0.340)
d_lobe = math_op("SQRT", math_op("ADD", math_op("POWER", math_op("DIVIDE", dx_lobe, 0.068), 2.0), math_op("POWER", math_op("DIVIDE", dz_lobe, 0.056), 2.0)))
# Lower cheek/chin join around beak
dx_chin = math_op("DIVIDE", ax, 0.088)
dz_chin = math_op("DIVIDE", math_op("SUBTRACT", pz, 0.304), 0.044)
d_chin = math_op("SQRT", math_op("ADD", math_op("POWER", dx_chin, 2.0), math_op("POWER", dz_chin, 2.0)))
d_face = math_op("MINIMUM", d_lobe, d_chin)
# Crisp cozy fuzzy edge
face_mask = math_op("MULTIPLY", front_mask, map_r(d_face, 1.02, 0.88, 0.0, 1.0), clamp=True)
# Subtle darker tan outline rim right outside facial disc (like carved wood inlay!)
face_rim = math_op("MULTIPLY", front_mask, math_op("MULTIPLY", map_r(d_face, 1.12, 0.98, 0.0, 1.0), map_r(d_face, 0.90, 1.02, 0.0, 1.0)), clamp=True)

# Rosy peach cheeks at (x=+-0.078, z=0.304)
dx_chk = math_op("DIVIDE", math_op("SUBTRACT", ax, 0.078), 0.030)
dz_chk = math_op("DIVIDE", math_op("SUBTRACT", pz, 0.304), 0.018)
d_chk = math_op("SQRT", math_op("ADD", math_op("POWER", dx_chk, 2.0), math_op("POWER", dz_chk, 2.0)))
cheek_mask = math_op("MULTIPLY", face_mask, map_r(d_chk, 1.0, 0.25, 0.0, 0.42), clamp=True)

# Plush cream oval belly patch (z = 0.068..0.244)
dx_bel = math_op("DIVIDE", ax, 0.096)
dz_bel = math_op("DIVIDE", math_op("SUBTRACT", pz, 0.156), 0.092)
d_bel = math_op("SQRT", math_op("ADD", math_op("POWER", dx_bel, 2.0), math_op("POWER", dz_bel, 2.0)))
belly_mask = math_op("MULTIPLY", front_mask, map_r(d_bel, 1.04, 0.88, 0.0, 1.0), clamp=True)

# Warm honey lantern bounce glow on cream belly around (0, -0.114, 0.166)
d_lan = math_op("SQRT", math_op("ADD", math_op("POWER", px, 2.0), math_op("POWER", math_op("SUBTRACT", pz, 0.166), 2.0)))
lan_glow = math_op("MULTIPLY", belly_mask, map_r(d_lan, 0.095, 0.045, 0.0, 0.48), clamp=True)

cream_base = mix_col(map_r(ns.outputs["Fac"], 0.2, 0.8, 0.0, 0.18), hex_lin("#ECD5B0"), hex_lin("#D9B382"))
col_body = mix_col(face_rim, col_wood, hex_lin("#6A4030"))
col_body = mix_col(face_mask, col_body, cream_base)
col_body = mix_col(cheek_mask, col_body, hex_lin("#E8927C"))
col_body = mix_col(belly_mask, col_body, cream_base)
col_body = mix_col(lan_glow, col_body, hex_lin("#FFD166"))

# --- Leaf Cap (region 0.1): #468A62 -> #68B684 -> #90D69A + crisp veins ---
lu = math_op("SUBTRACT", sep_m.outputs["Green"], 0.5)
lv = math_op("SUBTRACT", sep_m.outputs["Blue"], 0.5)
midrib = map_r(math_op("ABSOLUTE", lv), 0.032, 0.008, 0.0, 0.55)
diag_v = math_op("SINE", math_op("MULTIPLY", math_op("ADD", lu, math_op("MULTIPLY", math_op("ABSOLUTE", lv), 0.85)), 48.0))
side_vein = map_r(diag_v, 0.82, 0.98, 0.0, 0.30)
vein_m = math_op("MAXIMUM", midrib, side_vein)
leaf_grad = mix_col(map_r(math_op("ADD", math_op("ABSOLUTE", lu), math_op("ABSOLUTE", lv)), 0.0, 0.65, 0.0, 1.0), hex_lin("#58A674"), hex_lin("#8ED696"))
col_leaf = mix_col(vein_m, leaf_grad, hex_lin("#3D7A55"))

# --- Twig (region 0.2) ---
col_twig = hex_lin("#6B4230")

# --- Glossy Expressive Eye (region 0.3): G=u [0..1], B=v [0..1] ---
eu = math_op("MULTIPLY", math_op("SUBTRACT", sep_m.outputs["Green"], 0.5), 2.0)  # -1..1
ev = math_op("MULTIPLY", math_op("SUBTRACT", sep_m.outputs["Blue"], 0.5), 2.0)   # -1..1
er = math_op("SQRT", math_op("ADD", math_op("POWER", eu, 2.0), math_op("POWER", ev, 2.0)))
# Outer warm dark-brown rim (er > 0.78)
# Golden-amber crescent ring (0.58 < er <= 0.80)
# Rich espresso iris (er <= 0.62) with warm honey lower bounce
# Deep black pupil (er <= 0.42)
# 2 bright white catchlights: big at (-0.24, +0.26), tiny at (+0.24, -0.22)
c_eye = mix_col(map_r(er, 0.90, 0.83, 0.0, 1.0), hex_lin("#3B2113"), hex_lin("#E8A838"))
c_iris = mix_col(map_r(ev, -0.6, 0.3, 1.0, 0.0), hex_lin("#241108"), hex_lin("#854416"))
c_eye = mix_col(map_r(er, 0.72, 0.62, 0.0, 1.0), c_eye, c_iris)
c_eye = mix_col(map_r(er, 0.48, 0.38, 0.0, 1.0), c_eye, hex_lin("#0A0503"))
d_hl1 = math_op("SQRT", math_op("ADD", math_op("POWER", math_op("ADD", eu, 0.24), 2.0), math_op("POWER", math_op("SUBTRACT", ev, 0.28), 2.0)))
d_hl2 = math_op("SQRT", math_op("ADD", math_op("POWER", math_op("SUBTRACT", eu, 0.24), 2.0), math_op("POWER", math_op("ADD", ev, 0.22), 2.0)))
hl = math_op("MAXIMUM", map_r(d_hl1, 0.17, 0.10, 0.0, 1.0), map_r(d_hl2, 0.08, 0.04, 0.0, 0.90))
col_eye = mix_col(hl, c_eye, (1.0, 1.0, 1.0, 1.0))

# --- Eyelid (region 0.4): bright seamless cream skin + crisp cute dark lash edge ---
col_lid = mix_col(map_r(sep_m.outputs["Green"], 0.14, 0.34, 0.0, 1.0), hex_lin("#351C10"), hex_lin("#EAD2AC"))

# --- Beak outer (0.5), inner mouth (0.6), feet (0.7) ---
col_beak = mix_col(sep_m.outputs["Blue"], hex_lin("#D47E16"), hex_lin("#F8B42D"))
col_mouth = hex_lin("#C85A4B")
col_foot = mix_col(map_r(pz, 0.0, 0.035, 0.0, 1.0), hex_lin("#C97414"), hex_lin("#F2A629"))

# Combine all regions
c = col_body
c = mix_col(is_region(0.8), c, col_wing)
c = mix_col(is_region(0.9), c, col_wing)
c = mix_col(is_region(0.1), c, col_leaf)
c = mix_col(is_region(0.2), c, col_twig)
c = mix_col(is_region(0.4), c, col_lid)
c = mix_col(is_region(0.3), c, col_eye)
c = mix_col(is_region(0.5), c, col_beak)
c = mix_col(is_region(0.6), c, col_mouth)
c = mix_col(is_region(0.7), c, col_foot)

# Multiply tinted AO gently (0.48) on non-eye/non-eyelid surfaces so eyes & eyelids stay bright (no dark bags!)
c_ao = mix_col(0.48, c, ramp_ao.outputs["Color"], blend="MULTIPLY")
no_ao_mask = math_op("MAXIMUM", is_region(0.3), is_region(0.4))
c_final = mix_col(no_ao_mask, c_ao, c)
nt.links.new(c_final, emit.inputs["Color"])

# --- Lantern shader (M_SUP_W01_A_Lantern) -> quilted honey-gold grid ---
ml = bpy.data.materials["M_SUP_W01_A_Lantern"]
ml.use_nodes = True
ntl = ml.node_tree
ntl.nodes.clear()
outl = ntl.nodes.new("ShaderNodeOutputMaterial")
emitl = ntl.nodes.new("ShaderNodeEmission")
emitl.inputs["Strength"].default_value = 1.0
ntl.links.new(emitl.outputs["Emission"], outl.inputs["Surface"])

al = ntl.nodes.new("ShaderNodeAttribute")
al.attribute_name = "BakeMeta"
sl = ntl.nodes.new("ShaderNodeSeparateColor")
ntl.links.new(al.outputs["Color"], sl.inputs["Color"])

def mop(op, a, b=None):
    n = ntl.nodes.new("ShaderNodeMath")
    n.operation = op
    if isinstance(a, (int, float)): n.inputs[0].default_value = a
    else: ntl.links.new(a, n.inputs[0])
    if b is not None:
        if isinstance(b, (int, float)): n.inputs[1].default_value = b
        else: ntl.links.new(b, n.inputs[1])
    return n.outputs["Value"]

def mr2(val, f0, f1, t0=0.0, t1=1.0):
    n = ntl.nodes.new("ShaderNodeMapRange")
    n.interpolation_type = "SMOOTHSTEP"
    n.inputs["From Min"].default_value, n.inputs["From Max"].default_value = f0, f1
    n.inputs["To Min"].default_value, n.inputs["To Max"].default_value = t0, t1
    ntl.links.new(val, n.inputs["Value"])
    return n.outputs["Result"]

hu = mop("SUBTRACT", sl.outputs["Green"], 0.5)
hv = mop("SUBTRACT", sl.outputs["Blue"], 0.5)
hr = mop("SQRT", mop("ADD", mop("POWER", hu, 2.0), mop("POWER", hv, 2.0)))
gx = mr2(mop("ABSOLUTE", mop("SINE", mop("MULTIPLY", hu, 22.0))), 0.18, 0.04, 0.0, 1.0)
gy = mr2(mop("ABSOLUTE", mop("SINE", mop("MULTIPLY", hv, 24.0))), 0.18, 0.04, 0.0, 1.0)
gline = mop("MAXIMUM", gx, gy)

mc1 = ntl.nodes.new("ShaderNodeMix")
mc1.data_type = "RGBA"
ntl.links.new(mr2(hr, 0.04, 0.50, 0.0, 1.0), mc1.inputs["Factor"])
mc1.inputs["A"].default_value = hex_lin("#FFE47A")
mc1.inputs["B"].default_value = hex_lin("#E07A00")

mc2 = ntl.nodes.new("ShaderNodeMix")
mc2.data_type = "RGBA"
ntl.links.new(mop("MULTIPLY", gline, 0.72), mc2.inputs["Factor"])
ntl.links.new(mc1.outputs["Result"], mc2.inputs["A"])
mc2.inputs["B"].default_value = hex_lin("#8F4200")
ntl.links.new(mc2.outputs["Result"], emitl.inputs["Color"])
print("SHADERS_OK")
'''

# ==============================================================================
# GUARDED BLOCK 3: RIG (14 BONES), BLENDSHAPES (9), LOD1/LOD2, & 9 ANIMATIONS
# ==============================================================================
def make_finalize_rig_and_anims_code(albedo_path: str, ao_path: str, lantern_path: str) -> str:
    return f'''
import bpy, math
from mathutils import Vector, Matrix, Euler

def hex_lin(h):
    h = h.lstrip("#")
    vals = [int(h[i:i+2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in vals) + (1.0,)

lod0 = bpy.data.objects["SK_SUP_W01_A_LOD0"]
me = lod0.data

# 1. Wire final 2 PBR materials
img_alb = bpy.data.images.load(r"{albedo_path}", check_existing=True)
img_alb.colorspace_settings.name = "sRGB"
img_alb.name = "T_SUP_W01_A_Albedo"

img_ao = bpy.data.images.load(r"{ao_path}", check_existing=True)
img_ao.colorspace_settings.name = "Non-Color"
img_ao.name = "T_SUP_W01_A_AO"

img_lan = bpy.data.images.load(r"{lantern_path}", check_existing=True)
img_lan.colorspace_settings.name = "sRGB"
img_lan.name = "T_SUP_W01_A_Lantern"

m_body = bpy.data.materials.new("M_SUP_W01_A_Body")
m_body.use_nodes = True
nt = m_body.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial")
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
bsdf.inputs["Roughness"].default_value = 0.66
bsdf.inputs["Metallic"].default_value = 0.0
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
ta = nt.nodes.new("ShaderNodeTexImage")
ta.image = img_alb
nt.links.new(ta.outputs["Color"], bsdf.inputs["Base Color"])
tao = nt.nodes.new("ShaderNodeTexImage")
tao.image = img_ao

m_lan = bpy.data.materials["M_SUP_W01_A_Lantern"]
m_lan.use_nodes = True
ntl = m_lan.node_tree
ntl.nodes.clear()
outl = ntl.nodes.new("ShaderNodeOutputMaterial")
bsdfl = ntl.nodes.new("ShaderNodeBsdfPrincipled")
bsdfl.inputs["Roughness"].default_value = 0.25
bsdfl.inputs["Metallic"].default_value = 0.0
bsdfl.inputs["Emission Strength"].default_value = 0.88
ntl.links.new(bsdfl.outputs["BSDF"], outl.inputs["Surface"])
tl = ntl.nodes.new("ShaderNodeTexImage")
tl.image = img_lan
ntl.links.new(tl.outputs["Color"], bsdfl.inputs["Base Color"])
ntl.links.new(tl.outputs["Color"], bsdfl.inputs["Emission Color"])

for i, m in enumerate(me.materials):
    if m and m.name == "TMP_SUP_Body_Bake":
        me.materials[i] = m_body
tm = bpy.data.materials.get("TMP_SUP_Body_Bake")
if tm:
    bpy.data.materials.remove(tm)
if "BakeMeta" in me.color_attributes:
    me.color_attributes.remove(me.color_attributes["BakeMeta"])
assert len(me.materials) == 2

# 2. Build 14-bone Armature
arm_data = bpy.data.armatures.new("ARM_SUP_W01_A")
arm_obj = bpy.data.objects.new("Armature", arm_data)
bpy.context.collection.objects.link(arm_obj)
bpy.ops.object.select_all(action="DESELECT")
arm_obj.select_set(True)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode="EDIT")

eb = arm_data.edit_bones
def add_bone(name, head, tail, parent=None):
    b = eb.new(name)
    b.head = Vector(head)
    b.tail = Vector(tail)
    b.use_deform = True
    b.use_connect = False
    if parent:
        b.parent = eb[parent]
    return b

add_bone("Root",      (0.000, 0.000, 0.000), (0.000, 0.000, 0.060))
add_bone("Pelvis",    (0.000, 0.000, 0.085), (0.000, 0.000, 0.150), "Root")
add_bone("Spine",     (0.000, 0.000, 0.150), (0.000, 0.000, 0.205), "Pelvis")
add_bone("Chest",     (0.000, 0.000, 0.205), (0.000, 0.000, 0.258), "Spine")
add_bone("Neck",      (0.000, 0.000, 0.258), (0.000, 0.000, 0.288), "Chest")
add_bone("Head",      (0.000, 0.000, 0.288), (0.000, 0.000, 0.425), "Neck")
add_bone("Ear_L",     (0.098, 0.004, 0.398), (0.148, 0.006, 0.450), "Head")
add_bone("Ear_R",     (-0.098, 0.004, 0.398), (-0.148, 0.006, 0.450), "Head")
add_bone("Leaf_Stem", (0.000, 0.001, 0.436), (-0.046, 0.000, 0.500), "Head")
add_bone("Wing_L",    (0.114, 0.005, 0.220), (0.178, 0.020, 0.094), "Chest")
add_bone("Wing_R",    (-0.114, 0.005, 0.220), (-0.178, 0.020, 0.094), "Chest")
add_bone("Tail",      (0.000, 0.098, 0.074), (0.000, 0.176, 0.048), "Pelvis")
add_bone("Foot_L",    (0.062, -0.004, 0.028), (0.066, -0.056, 0.008), "Pelvis")
add_bone("Foot_R",    (-0.062, -0.004, 0.028), (-0.066, -0.056, 0.008), "Pelvis")
bpy.ops.object.mode_set(mode="OBJECT")
assert len(arm_data.bones) == 14

# Use XYZ Euler on pose bones for intuitive, predictable keyframing
for pb in arm_obj.pose.bones:
    pb.rotation_mode = "XYZ"

# 3. Capture vertex-group index sets for shape keys BEFORE removing helper groups
def vg_verts(obj, gname):
    vg = obj.vertex_groups.get(gname)
    if not vg:
        return set()
    gi = vg.index
    return {{v.index for v in obj.data.vertices if any(g.group == gi and g.weight > 0.5 for g in v.groups)}}

sel_map = {{n: vg_verts(lod0, "_" + n) for n in (
    "Part_Eye_L","Part_Eye_R","Part_LidUp_L","Part_LidUp_R","Part_LidLo_L","Part_LidLo_R",
    "Part_BeakUp","Part_BeakLo","Cheek"
)}}

# Remove helper `_` vertex groups so ONLY the 14 deform bone vertex groups remain, then limit to 4 & normalize
for vg in list(lod0.vertex_groups):
    if vg.name.startswith("_"):
        lod0.vertex_groups.remove(vg)

bpy.ops.object.select_all(action="DESELECT")
lod0.select_set(True)
bpy.context.view_layer.objects.active = lod0
bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)

# 4. Create LOD1 (~50%) & LOD2 (~25%) BEFORE adding shape keys (so DECIMATE can apply cleanly!)
lods = [lod0]
for dst_name, ratio in (("SK_SUP_W01_A_LOD1", 0.50), ("SK_SUP_W01_A_LOD2", 0.25)):
    dup = lod0.copy()
    dup.data = lod0.data.copy()
    dup.name, dup.data.name = dst_name, "MESH_" + dst_name
    bpy.context.collection.objects.link(dup)
    bpy.ops.object.select_all(action="DESELECT")
    dup.select_set(True)
    bpy.context.view_layer.objects.active = dup
    mod = dup.modifiers.new("LodDec", "DECIMATE")
    mod.decimate_type, mod.ratio, mod.delimit = "COLLAPSE", ratio, {{"MATERIAL"}}
    bpy.ops.object.modifier_apply(modifier="LodDec")
    for v in dup.data.vertices:
        if v.co.z < 0.0:
            v.co.z = 0.0
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    for p in dup.data.polygons:
        p.use_smooth = True
    lods.append(dup)

# Parent all 3 LODs to Armature with Armature modifier
for o in lods:
    o.parent = arm_obj
    am = o.modifiers.new("Armature", "ARMATURE")
    am.object = arm_obj
    am.use_vertex_groups = True

# 5. Build 9 expressive BlendShapes (Shape Keys) on LOD0!
# Ensure open eyelid shells always face strictly outward from each eye center after mesh clean/normals.
import bmesh as _bm_lid
def _part_center(pname):
    vs = [lod0.data.vertices[vi].co for vi in sel_map[pname]]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return (mn + mx) * 0.5, (mx - mn) * 0.5

EYE_C = {{}}
EYE_H = {{}}
for _sfx in ("L", "R"):
    EYE_C[_sfx], EYE_H[_sfx] = _part_center(f"Part_Eye_{{_sfx}}")
_bup_c, _ = _part_center("Part_BeakUp")
_blo_c, _ = _part_center("Part_BeakLo")
BEAK_HINGE = Vector((0.0, max(_bup_c.y, _blo_c.y) + 0.012, (_bup_c.z + _blo_c.z) * 0.5))

_lid_vsets = set().union(*(sel_map[f"Part_Lid{{k}}_{{s}}"] for k in ("Up", "Lo") for s in ("L", "R")))
_bml = _bm_lid.new()
_bml.from_mesh(lod0.data)
_bml.verts.ensure_lookup_table()
for _f in _bml.faces:
    if all(v.index in _lid_vsets for v in _f.verts):
        _fc = _f.calc_center_median()
        _ec = EYE_C["L"] if _fc.x >= 0.0 else EYE_C["R"]
        _f.normal_update()
        if _f.normal.dot(_fc - _ec) < 0.0:
            _f.normal_flip()
_bml.to_mesh(lod0.data)
_bml.free()
lod0.data.update()

basis = lod0.shape_key_add(name="Basis", from_mix=False)
_lid_uv_attr = lod0.data.color_attributes["LidUV"]
_lid_uv = {{vi: (_lid_uv_attr.data[vi].color[0], _lid_uv_attr.data[vi].color[1]) for vi in _lid_vsets}}

EYE_YAW = {{"L": math.radians(15.0), "R": math.radians(-15.0)}}
def move_lid(sk, sfx, is_up, edge_inner_deg, edge_mid_deg, edge_outer_deg):
    vset = sel_map[f"Part_Lid{{'Up' if is_up else 'Lo'}}_{{sfx}}"]
    ec = EYE_C[sfx]
    sign = 1.0 if sfx == "L" else -1.0
    rot = Matrix.Rotation(EYE_YAW[sfx], 4, "Z")
    sf_eye = EYE_H[sfx].z / 0.038
    lrx, lry, lrz = 0.0432 * sf_eye, 0.0368 * sf_eye, 0.0452 * sf_eye
    anchor_rad = math.radians(82.0) if is_up else math.radians(-82.0)
    for vi in vset:
        tu_raw, tv = _lid_uv[vi]
        tu = tu_raw * 2.0 - 1.0  # -1..+1 in eye-local X
        ang_u = tu * (math.pi * 0.48)
        u_io = tu * sign  # <0 toward nose/inner, >0 toward outer temple
        t = abs(u_io)
        edge_deg = edge_mid_deg * (1.0 - t) + (edge_inner_deg if u_io < 0 else edge_outer_deg) * t
        edge_rad = math.radians(edge_deg)
        new_v = (edge_rad * (1.0 - tv) + anchor_rad * tv) if is_up else (anchor_rad * (1.0 - tv) + edge_rad * tv)
        new_lp = Vector((
            math.sin(ang_u) * math.cos(new_v) * lrx,
            -math.cos(ang_u) * math.cos(new_v) * lry,
            math.sin(new_v) * lrz,
        ))
        sk.data[vi].co = ec + (rot @ new_lp)

def add_sk(name):
    return lod0.shape_key_add(name=name, from_mix=False)

# BS_Blink_L / BS_Blink_R (crisp closed lash line slightly below midline)
for sfx in ("L", "R"):
    sk = add_sk(f"BS_Blink_{{sfx}}")
    move_lid(sk, sfx, True,  -8, -11, -8)
    move_lid(sk, sfx, False, -11, -9, -11)

# BS_Smile (joyful upturned ^^ crescent eyelids + lifted cheeks)
sk = add_sk("BS_Smile")
for sfx in ("L", "R"):
    move_lid(sk, sfx, True,  -10, 22, -10)
    move_lid(sk, sfx, False, -12, 18, -12)
for vi in sel_map["Cheek"]:
    sk.data[vi].co = basis.data[vi].co + Vector((0.0, -0.004, 0.006))

# BS_Surprised (wide sparkling popped eyes)
sk = add_sk("BS_Surprised")
for sfx in ("L", "R"):
    ec = EYE_C[sfx]
    for vi in sel_map[f"Part_Eye_{{sfx}}"]:
        sk.data[vi].co = ec + (basis.data[vi].co - ec) * Vector((1.09, 1.05, 1.12))

# BS_Sad (sweet empathetic outer upper-eyelid droop; lower lid stays tucked, NEVER scary!)
sk = add_sk("BS_Sad")
for sfx in ("L", "R"):
    move_lid(sk, sfx, True,   54, 26, -2)

# BS_Happy_Squint (celebrating bright squint — lower lids pushed high, upper lids soft!)
sk = add_sk("BS_Happy_Squint")
for sfx in ("L", "R"):
    move_lid(sk, sfx, True,   30, 44, 30)
    move_lid(sk, sfx, False, -14, 14, -14)
for vi in sel_map["Cheek"]:
    sk.data[vi].co = basis.data[vi].co + Vector((0.0, -0.005, 0.008))

# Viseme beak blendshapes (matching LipSyncDriver ChannelNames!)
def rotate_beak(sk, deg_lo, deg_up, x_scale=1.0, y_shift=0.0):
    rm_lo = Matrix.Rotation(math.radians(-deg_lo), 4, "X")  # +deg rotates front (-Y) downward (-Z)
    rm_up = Matrix.Rotation(math.radians(deg_up), 4, "X")
    for vi in sel_map["Part_BeakLo"]:
        p = basis.data[vi].co - BEAK_HINGE
        p.x *= x_scale
        sk.data[vi].co = BEAK_HINGE + (rm_lo @ p) + Vector((0, y_shift, 0))
    for vi in sel_map["Part_BeakUp"]:
        p = basis.data[vi].co - BEAK_HINGE
        p.x *= x_scale
        sk.data[vi].co = BEAK_HINGE + (rm_up @ p) + Vector((0, y_shift, 0))

rotate_beak(add_sk("jawOpen"), 40.0, 10.0, 1.00, 0.0)
rotate_beak(add_sk("mouthEE"), 18.0,  5.0, 1.14, 0.0)
rotate_beak(add_sk("mouthO"),  26.0,  8.0, 0.78, -0.004)

assert len(lod0.data.shape_keys.key_blocks) == 10  # Basis + 9

# 6. Author all 9 Animations @ 30 fps (saved as fake-user Actions on Armature & ShapeKeys)
scene = bpy.context.scene
scene.render.fps = 30
arm_obj.animation_data_create()
lod0.data.shape_keys.animation_data_create()

def deg3(x, y, z):
    return (math.radians(x), math.radians(y), math.radians(z))

def reset_pose():
    for pb in arm_obj.pose.bones:
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)
    for kb in lod0.data.shape_keys.key_blocks[1:]:
        kb.value = 0.0

def make_action_pair(name, n_frames, key_fn):
    a_arm = bpy.data.actions.new(f"ACT_ARM_{{name}}")
    a_arm.use_fake_user = True
    a_sk = bpy.data.actions.new(f"ACT_SK_{{name}}")
    a_sk.use_fake_user = True
    arm_obj.animation_data.action = a_arm
    lod0.data.shape_keys.animation_data.action = a_sk
    # Blender 4.4+ slotted actions compatibility: ensure slot created on assignment
    if hasattr(a_arm, "slots") and len(a_arm.slots) == 0:
        slot = a_arm.slots.new(id_type="OBJECT", name="Armature")
        arm_obj.animation_data.action_slot = slot
    if hasattr(a_sk, "slots") and len(a_sk.slots) == 0:
        slot = a_sk.slots.new(id_type="KEY", name="Key")
        lod0.data.shape_keys.animation_data.action_slot = slot

    reset_pose()
    def kf(frame, bones_rot=None, bones_loc=None, shapes=None):
        scene.frame_set(frame)
        if bones_rot:
            for bn, d in bones_rot.items():
                pb = arm_obj.pose.bones[bn]
                pb.rotation_euler = deg3(*d)
                pb.keyframe_insert("rotation_euler", frame=frame)
        if bones_loc:
            for bn, lv in bones_loc.items():
                pb = arm_obj.pose.bones[bn]
                pb.location = lv
                pb.keyframe_insert("location", frame=frame)
        if shapes:
            for sn, val in shapes.items():
                kb = lod0.data.shape_keys.key_blocks[sn]
                kb.value = val
                kb.keyframe_insert("value", frame=frame)

    # Always key neutral baseline on frame 1 and n_frames for clean looping/blending
    zero_rot = {{bn: (0, 0, 0) for bn in {json.dumps(BONE_NAMES)}}}
    zero_sk = {{sn: 0.0 for sn in {json.dumps(BLENDSHAPE_NAMES)}}}
    kf(1, bones_rot=zero_rot, bones_loc={{"Pelvis": (0,0,0), "Foot_L": (0,0,0), "Foot_R": (0,0,0)}}, shapes=zero_sk)
    kf(n_frames, bones_rot=zero_rot, bones_loc={{"Pelvis": (0,0,0), "Foot_L": (0,0,0), "Foot_R": (0,0,0)}}, shapes=zero_sk)
    key_fn(kf)

    # Smooth Bezier interpolation on all fcurves
    def smooth_act(act):
        fcs = getattr(act, "fcurves", None)
        if fcs:
            for fc in fcs:
                for kp in fc.keyframe_points:
                    kp.interpolation = "BEZIER"
                    kp.handle_left_type = "AUTO_CLAMPED"
                    kp.handle_right_type = "AUTO_CLAMPED"
        for layer in getattr(act, "layers", []):
            for strip in getattr(layer, "strips", []):
                for bag in getattr(strip, "channelbags", []):
                    for fc in bag.fcurves:
                        for kp in fc.keyframe_points:
                            kp.interpolation = "BEZIER"
                            kp.handle_left_type = "AUTO_CLAMPED"
                            kp.handle_right_type = "AUTO_CLAMPED"
    smooth_act(a_arm)
    smooth_act(a_sk)

# 1. Idle (60f loop): soft breathing, gentle sway, leaf bob (Wing_L -Z = outward/up, Wing_R +Z = outward/up)
def anim_idle(kf):
    kf(15, bones_rot={{"Spine": (2, 1.5, 0), "Chest": (-3, 1.0, 0), "Head": (1, -2.0, 2), "Wing_L": (0, 0, -5), "Wing_R": (0, 0, 5), "Leaf_Stem": (4, 3, 0), "Tail": (4, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.004, 0)}})
    kf(30, bones_rot={{"Spine": (0, 0, 0), "Chest": (1, 0, 0), "Head": (-1, 0, 0), "Leaf_Stem": (-2, 0, 0)}}, bones_loc={{"Pelvis": (0, 0, 0)}})
    kf(45, bones_rot={{"Spine": (2, -1.5, 0), "Chest": (-3, -1.0, 0), "Head": (1, 2.0, -2), "Wing_L": (0, 0, -4), "Wing_R": (0, 0, 4), "Leaf_Stem": (3, -3, 0), "Tail": (3, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.004, 0)}})

# 2. Blink (12f one-shot): snappy cozy blink
def anim_blink(kf):
    kf(3, shapes={{"BS_Blink_L": 0.0, "BS_Blink_R": 0.0}})
    kf(6, bones_rot={{"Leaf_Stem": (5, 0, 0)}}, shapes={{"BS_Blink_L": 1.0, "BS_Blink_R": 1.0}})
    kf(9, bones_rot={{"Leaf_Stem": (-2, 0, 0)}}, shapes={{"BS_Blink_L": 0.0, "BS_Blink_R": 0.0}})

# 3. Fly (20f loop): energetic joyful flapping! (Wing_L -Z = up, +Z = down; Wing_R +Z = up, -Z = down)
def anim_fly(kf):
    kf(1,  bones_rot={{"Spine": (12, 0, 0), "Head": (-10, 0, 0), "Wing_L": (0, 0, -108), "Wing_R": (0, 0, 108), "Foot_L": (26, 0, 0), "Foot_R": (26, 0, 0), "Tail": (-14, 0, 0), "Leaf_Stem": (-12, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.025, 0)}})
    kf(6,  bones_rot={{"Spine": (16, 0, 0), "Head": (-12, 0, 0), "Wing_L": (0, 0, -68), "Wing_R": (0, 0, 68), "Foot_L": (32, 0, 0), "Foot_R": (32, 0, 0), "Tail": (16, 0, 0), "Leaf_Stem": (14, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.072, 0)}})
    kf(11, bones_rot={{"Spine": (14, 0, 0), "Head": (-11, 0, 0), "Wing_L": (0, 0, -8), "Wing_R": (0, 0, 8), "Foot_L": (28, 0, 0), "Foot_R": (28, 0, 0), "Tail": (4, 0, 0), "Leaf_Stem": (4, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.055, 0)}})
    kf(16, bones_rot={{"Spine": (10, 0, 0), "Head": (-8, 0, 0), "Wing_L": (0, 0, -114), "Wing_R": (0, 0, 114), "Foot_L": (24, 0, 0), "Foot_R": (24, 0, 0), "Tail": (-16, 0, 0), "Leaf_Stem": (-14, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.022, 0)}})
    kf(20, bones_rot={{"Spine": (12, 0, 0), "Head": (-10, 0, 0), "Wing_L": (0, 0, -108), "Wing_R": (0, 0, 108), "Foot_L": (26, 0, 0), "Foot_R": (26, 0, 0), "Tail": (-14, 0, 0), "Leaf_Stem": (-12, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.025, 0)}})

# 4. Land (24f one-shot): flared braking wings -> soft squash -> bouncy settle
def anim_land(kf):
    kf(1,  bones_rot={{"Spine": (-12, 0, 0), "Wing_L": (0, 0, -96), "Wing_R": (0, 0, 96), "Foot_L": (-20, 0, 0), "Foot_R": (-20, 0, 0), "Tail": (-22, 0, 0), "Leaf_Stem": (-14, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.095, 0)}})
    kf(10, bones_rot={{"Spine": (10, 0, 0), "Head": (-6, 0, 0), "Wing_L": (0, 0, -52), "Wing_R": (0, 0, 52), "Tail": (12, 0, 0), "Leaf_Stem": (16, 0, 0)}}, bones_loc={{"Pelvis": (0, -0.018, 0)}})
    kf(17, bones_rot={{"Spine": (-2, 0, 0), "Wing_L": (0, 0, -12), "Wing_R": (0, 0, 12), "Leaf_Stem": (-6, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.008, 0)}})

# 5. Walk (24f loop): adorable plump waddle
def anim_walk(kf):
    kf(6,  bones_rot={{"Pelvis": (4, 8, -4), "Head": (-2, -6, 3), "Wing_L": (0, 0, -24), "Wing_R": (0, 0, 8), "Foot_L": (-24, 0, 0), "Foot_R": (12, 0, 0), "Leaf_Stem": (4, -8, 0), "Tail": (0, -8, 0)}}, bones_loc={{"Pelvis": (0, 0.012, 0), "Foot_L": (0, 0.012, 0.016)}})
    kf(12, bones_rot={{"Pelvis": (2, 0, 0), "Head": (0, 0, 0), "Wing_L": (0, 0, -6), "Wing_R": (0, 0, 6)}}, bones_loc={{"Pelvis": (0, 0, 0), "Foot_L": (0, 0, 0), "Foot_R": (0, 0, 0)}})
    kf(18, bones_rot={{"Pelvis": (4, -8, 4), "Head": (-2, 6, -3), "Wing_L": (0, 0, -8), "Wing_R": (0, 0, 24), "Foot_L": (12, 0, 0), "Foot_R": (-24, 0, 0), "Leaf_Stem": (4, 8, 0), "Tail": (0, 8, 0)}}, bones_loc={{"Pelvis": (0, 0.012, 0), "Foot_R": (0, 0.012, 0.016)}})

# 6. Talk (36f loop): natural rhythmic beak visemes + friendly nods
def anim_talk(kf):
    kf(6,  bones_rot={{"Head": (-5, 4, 2), "Wing_L": (0, 0, -22), "Wing_R": (0, 0, 14)}}, shapes={{"mouthEE": 0.75, "jawOpen": 0.25}})
    kf(11, bones_rot={{"Head": (4, 2, 0), "Leaf_Stem": (5, 0, 0)}}, shapes={{"jawOpen": 0.90, "mouthEE": 0.0}})
    kf(16, bones_rot={{"Head": (-3, -4, -2), "Wing_L": (0, 0, -12), "Wing_R": (0, 0, 24)}}, shapes={{"jawOpen": 0.10, "mouthO": 0.75}})
    kf(22, bones_rot={{"Head": (3, -2, 1)}}, shapes={{"mouthEE": 0.80, "mouthO": 0.0}})
    kf(28, bones_rot={{"Head": (-4, 3, -1), "Wing_L": (0, 0, -18), "Leaf_Stem": (-4, 2, 0)}}, shapes={{"jawOpen": 0.75}})
    kf(33, shapes={{"jawOpen": 0.0, "mouthEE": 0.0, "mouthO": 0.0}})

# 7. Happy (36f): joyful little hop + crescent smile + flapping wings high!
def anim_happy(kf):
    kf(6,  bones_rot={{"Spine": (8, 0, 0), "Wing_L": (0, 0, -14), "Wing_R": (0, 0, 14)}}, bones_loc={{"Pelvis": (0, -0.012, 0)}}, shapes={{"BS_Smile": 0.5}})
    kf(14, bones_rot={{"Spine": (-6, 0, 0), "Head": (-8, 0, 0), "Wing_L": (0, 0, -108), "Wing_R": (0, 0, 108), "Ear_L": (0, 0, 14), "Ear_R": (0, 0, -14), "Leaf_Stem": (-12, 0, 0), "Tail": (-18, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.068, 0)}}, shapes={{"BS_Smile": 1.0, "jawOpen": 0.75}})
    kf(22, bones_rot={{"Spine": (6, 0, 0), "Head": (-2, 4, 0), "Wing_L": (0, 0, -34), "Wing_R": (0, 0, 34), "Leaf_Stem": (10, 4, 0)}}, bones_loc={{"Pelvis": (0, -0.008, 0)}}, shapes={{"BS_Smile": 1.0, "jawOpen": 0.35}})
    kf(29, bones_rot={{"Wing_L": (0, 0, -76), "Wing_R": (0, 0, 76), "Tail": (10, 0, 0)}}, bones_loc={{"Pelvis": (0, 0.022, 0)}}, shapes={{"BS_Happy_Squint": 0.85}})

# 8. Sad (48f): soft empathetic bow + drooping ear tufts (warm, never scary)
def anim_sad(kf):
    kf(12, bones_rot={{"Spine": (8, 0, 0), "Head": (12, -6, 0), "Ear_L": (0, 0, -22), "Ear_R": (0, 0, 22), "Wing_L": (0, 0, 10), "Wing_R": (0, 0, -10), "Leaf_Stem": (10, -4, 0), "Tail": (10, 0, 0)}}, bones_loc={{"Pelvis": (0, -0.010, 0)}}, shapes={{"BS_Sad": 1.0}})
    kf(28, bones_rot={{"Spine": (10, 0, 0), "Head": (14, 5, 0), "Ear_L": (0, 0, -24), "Ear_R": (0, 0, 24), "Wing_L": (0, 0, 12), "Wing_R": (0, 0, -12), "Leaf_Stem": (12, 4, 0)}}, bones_loc={{"Pelvis": (0, -0.012, 0)}}, shapes={{"BS_Sad": 1.0}})
    kf(38, bones_rot={{"Spine": (5, 0, 0), "Head": (6, 0, 0), "Ear_L": (0, 0, -10), "Ear_R": (0, 0, 10)}}, shapes={{"BS_Sad": 0.6}})

# 9. Explain (48f loop): friendly guide pose raising left wing high toward letter card!
def anim_explain(kf):
    kf(10, bones_rot={{"Spine": (3, -4, 6), "Head": (-3, 12, -8), "Wing_L": (-14, 0, -96), "Wing_R": (0, 0, -4), "Ear_L": (0, 0, 10), "Leaf_Stem": (-4, 8, 0)}}, shapes={{"mouthEE": 0.55, "jawOpen": 0.25, "BS_Blink_L": 0.0, "BS_Blink_R": 0.0}})
    kf(20, bones_rot={{"Spine": (4, -5, 8), "Head": (-4, 14, -10), "Wing_L": (-16, 0, -108), "Wing_R": (0, 0, -4), "Leaf_Stem": (2, 10, 0)}}, shapes={{"jawOpen": 0.72, "mouthEE": 0.0, "BS_Blink_L": 0.0, "BS_Blink_R": 0.0}})
    kf(27, shapes={{"BS_Blink_L": 0.0, "BS_Blink_R": 0.0}})
    kf(30, bones_rot={{"Spine": (3, -4, 6), "Head": (0, 10, -6), "Wing_L": (-12, 0, -88), "Wing_R": (0, 0, -6)}}, shapes={{"mouthO": 0.45, "jawOpen": 0.15, "BS_Blink_L": 1.0, "BS_Blink_R": 1.0}})
    kf(33, shapes={{"BS_Blink_L": 0.0, "BS_Blink_R": 0.0, "mouthEE": 0.50}})
    kf(40, bones_rot={{"Spine": (3, -3, 5), "Head": (-2, 11, -7), "Wing_L": (-14, 0, -102)}}, shapes={{"jawOpen": 0.45}})

for nm, nf, fn in [
    ("Idle", 60, anim_idle), ("Blink", 12, anim_blink), ("Fly", 20, anim_fly),
    ("Land", 24, anim_land), ("Walk", 24, anim_walk), ("Talk", 36, anim_talk),
    ("Happy", 36, anim_happy), ("Sad", 48, anim_sad), ("Explain", 48, anim_explain),
]:
    make_action_pair(nm, nf, fn)

# Leave in clean neutral rest pose before saving/exporting SK_
arm_obj.animation_data.action = None
lod0.data.shape_keys.animation_data.action = None
reset_pose()
bpy.ops.file.pack_all()

def tc(o):
    return sum(max(0, len(p.vertices) - 2) for p in o.data.polygons)
print(f"RIG_ANIM_OK bones={{len(arm_data.bones)}} shapes={{len(lod0.data.shape_keys.key_blocks)-1}} mats={{len(me.materials)}} lod0={{tc(lods[0])}} lod1={{tc(lods[1])}} lod2={{tc(lods[2])}} actions=9")
'''


def save_first_image(resp, target_no_ext: pathlib.Path) -> pathlib.Path:
    if not resp["images"]:
        raise RuntimeError(f"No image returned for {target_no_ext.name}: {resp['text'][:300]}")
    mime, b64 = resp["images"][0]
    ext = ".jpg" if "jpeg" in mime else ".png"
    out = target_no_ext.with_suffix(ext)
    out.write_bytes(base64.b64decode(b64))
    return out


def run_build(out_json: pathlib.Path, mcp_bin: str, blender_exe: str):
    RENDER_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_TEX_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_ANIM_DIR.mkdir(parents=True, exist_ok=True)
    out_json.parent.mkdir(parents=True, exist_ok=True)

    alb_art = ART_DIR / "T_SUP_W01_A_Albedo.png"
    ao_art = ART_DIR / "T_SUP_W01_A_AO.png"
    lan_art = ART_DIR / "T_SUP_W01_A_Lantern.png"
    blend_path = ART_DIR / "SUP_W01_A.blend"
    sk_fbx = UNITY_DIR / "SK_SUP_W01_A.fbx"

    c = McpClient(mcp_bin, blender_exe)
    blender_pid = None
    timings = {}
    t0 = time.perf_counter()

    try:
        _, init_ms = c.initialize()
        timings["mcp_init_ms"] = round(init_ms, 2)

        tl = time.perf_counter()
        c.must("session", {"action": "launch", "headless": True}, "session_launch")
        lst = c.must("session", {"action": "list"}, "session_list")
        m = re.search(r"pid\s+(\d+)", lst["text"])
        blender_pid = int(m.group(1))
        timings["blender_launch_ms"] = round((time.perf_counter() - tl) * 1000.0, 2)

        # 1. Geometry + UV + Clean
        tb = time.perf_counter()
        c.must("file", {"action": "new", "discard_changes": True}, "file_new")
        gr = c.must("exec", {"code": CODE_BUILD_GEOMETRY, "label": "build_geometry"}, "exec_geometry")
        c.must(
            "batch",
            {
                "steps": [
                    {"op": "mesh_edit", "args": {"op": "merge", "objects": ["SK_SUP_W01_A_LOD0"], "distance": 0.0001}},
                    {"op": "mesh_edit", "args": {"op": "delete_loose", "objects": ["SK_SUP_W01_A_LOD0"]}},
                    {"op": "mesh_edit", "args": {"op": "normals", "objects": ["SK_SUP_W01_A_LOD0"]}},
                    {"op": "mesh_edit", "args": {"op": "shade_smooth", "objects": ["SK_SUP_W01_A_LOD0"]}},
                    {"op": "uv", "args": {"objects": ["SK_SUP_W01_A_LOD0"], "method": "smart", "angle_limit": 66.0, "margin": 0.012}},
                ],
                "atomic": True,
                "label": "clean_and_uv_lod0",
            },
            "batch_clean_uv",
        )
        timings["geometry_uv_ms"] = round((time.perf_counter() - tb) * 1000.0, 2)

        # 2. Bake 512x512 Albedo, 512x512 AO, & 256x256 Lantern (via native MCP bake tool)
        tbk = time.perf_counter()
        c.must("exec", {"code": CODE_SETUP_SHADERS, "label": "setup_shaders"}, "exec_shaders")
        c.call("render", {"action": "configure", "engine": "CYCLES", "device": "CPU"}, "cfg_cycles_bake")
        c.must("bake", {"object": "SK_SUP_W01_A_LOD0", "kind": "emit", "size": 512, "samples": 12, "margin": 6, "output": str(alb_art), "connect": False, "preview_size": 0}, "bake_albedo")
        # Pop tucked eyelid strips forward during AO bake so their AO texels stay spotless white (no dark bags!)
        c.must(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "o = bpy.data.objects['SK_SUP_W01_A_LOD0']\n"
                    "ca = o.data.color_attributes['BakeMeta']\n"
                    "for i, v in enumerate(o.data.vertices):\n"
                    "  if abs(ca.data[i].color[0] - 0.4) < 0.05:\n"
                    "    v.co.y -= 0.045\n"
                    "o.data.update()\n"
                ),
                "label": "pop_lids_for_ao",
            },
            "pop_lids_for_ao",
        )
        c.must("bake", {"object": "SK_SUP_W01_A_LOD0", "kind": "ao", "size": 512, "samples": 16, "margin": 6, "output": str(ao_art), "connect": False, "preview_size": 0}, "bake_ao")
        c.must(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "o = bpy.data.objects['SK_SUP_W01_A_LOD0']\n"
                    "ca = o.data.color_attributes['BakeMeta']\n"
                    "for i, v in enumerate(o.data.vertices):\n"
                    "  if abs(ca.data[i].color[0] - 0.4) < 0.05:\n"
                    "    v.co.y += 0.045\n"
                    "o.data.update()\n"
                ),
                "label": "restore_lids_after_ao",
            },
            "restore_lids_after_ao",
        )
        c.must("bake", {"object": "SK_SUP_W01_A_LOD0", "kind": "emit", "size": 256, "samples": 8, "margin": 4, "output": str(lan_art), "connect": False, "preview_size": 0}, "bake_lantern")
        shutil.copy2(alb_art, UNITY_TEX_DIR / alb_art.name)
        shutil.copy2(ao_art, UNITY_TEX_DIR / ao_art.name)
        shutil.copy2(lan_art, UNITY_TEX_DIR / lan_art.name)
        timings["bake_ms"] = round((time.perf_counter() - tbk) * 1000.0, 2)

        # 3. Rig (14 bones), BlendShapes (9), LOD1/LOD2, & 9 Animations
        tr = time.perf_counter()
        rr = c.must("exec", {"code": make_finalize_rig_and_anims_code(str(alb_art), str(ao_art), str(lan_art)), "label": "rig_and_anims"}, "exec_rig_anims")
        c.must(
            "batch",
            {
                "steps": [
                    {"op": "mesh_edit", "args": {"op": "delete_loose", "objects": ["SK_SUP_W01_A_LOD1", "SK_SUP_W01_A_LOD2"]}},
                    {"op": "mesh_edit", "args": {"op": "normals", "objects": ["SK_SUP_W01_A_LOD1", "SK_SUP_W01_A_LOD2"]}},
                    {"op": "mesh_edit", "args": {"op": "shade_smooth", "objects": ["SK_SUP_W01_A_LOD1", "SK_SUP_W01_A_LOD2"]}},
                ],
                "atomic": True,
                "label": "clean_lods",
            },
            "batch_clean_lods",
        )
        timings["rig_anim_ms"] = round((time.perf_counter() - tr) * 1000.0, 2)

        # 4. Inspect & Measure
        chk0 = c.must("measure", {"action": "check", "objects": ["SK_SUP_W01_A_LOD0"], "profile": "game", "max_tris": 2400}, "check_lod0")
        chk1 = c.must("measure", {"action": "check", "objects": ["SK_SUP_W01_A_LOD1"], "profile": "game", "max_tris": 1400}, "check_lod1")
        chk2 = c.must("measure", {"action": "check", "objects": ["SK_SUP_W01_A_LOD2"], "profile": "game", "max_tris": 800}, "check_lod2")
        uv_aud = c.call("uv", {"objects": ["SK_SUP_W01_A_LOD0"], "method": "audit"}, "uv_audit")
        bnds = c.must("measure", {"action": "bounds", "objects": ["SK_SUP_W01_A_LOD0"]}, "bounds_lod0")

        # 5. Save master .blend & Export SK_SUP_W01_A.fbx (mesh + 14-bone rig + 9 blendshapes + LOD0/1/2)
        te = time.perf_counter()
        c.must("file", {"action": "save_as", "path": str(blend_path), "compress": True}, "save_blend")
        sk_exp = c.must(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "bpy.ops.object.select_all(action='DESELECT')\n"
                    "for nm in ('Armature','SK_SUP_W01_A_LOD0','SK_SUP_W01_A_LOD1','SK_SUP_W01_A_LOD2'):\n"
                    "  bpy.data.objects[nm].select_set(True)\n"
                    "bpy.ops.export_scene.fbx(\n"
                    f"  filepath=r'{sk_fbx}', use_selection=True, object_types={{'ARMATURE','MESH'}},\n"
                    "  global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',\n"
                    "  use_space_transform=True, bake_space_transform=False, axis_forward='-Z', axis_up='Y',\n"
                    "  mesh_smooth_type='FACE', use_mesh_modifiers=False, use_tspace=False,\n"
                    "  add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',\n"
                    "  use_armature_deform_only=True, armature_nodetype='NULL', bake_anim=False,\n"
                    "  path_mode='AUTO', embed_textures=False)\n"
                    "print('SK_FBX_OK')\n"
                ),
                "label": "export_sk_fbx",
            },
            "export_sk_fbx",
        )

        # Export 9 separate ANIM_SUP_W01_A_<Name>.fbx clips (bones + shape keys baked per clip!)
        anim_files = {}
        for nm, nf, is_loop, _ in ANIM_SPECS:
            af = UNITY_ANIM_DIR / f"ANIM_SUP_W01_A_{nm}.fbx"
            c.must(
                "exec",
                {
                    "code": (
                        "import bpy\n"
                        "sc = bpy.context.scene\n"
                        "arm = bpy.data.objects['Armature']\n"
                        "lod0 = bpy.data.objects['SK_SUP_W01_A_LOD0']\n"
                        f"a_arm = bpy.data.actions['ACT_ARM_{nm}']\n"
                        f"a_sk = bpy.data.actions['ACT_SK_{nm}']\n"
                        "arm.animation_data.action = a_arm\n"
                        "if hasattr(a_arm, 'slots') and len(a_arm.slots): arm.animation_data.action_slot = a_arm.slots[0]\n"
                        "lod0.data.shape_keys.animation_data.action = a_sk\n"
                        "if hasattr(a_sk, 'slots') and len(a_sk.slots): lod0.data.shape_keys.animation_data.action_slot = a_sk.slots[0]\n"
                        f"sc.frame_start = 1; sc.frame_end = {nf}; sc.frame_set(1)\n"
                        "bpy.ops.object.select_all(action='DESELECT')\n"
                        "arm.select_set(True); lod0.select_set(True)\n"
                        "bpy.ops.export_scene.fbx(\n"
                        f"  filepath=r'{af}', use_selection=True, object_types={{'ARMATURE','MESH'}},\n"
                        "  global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',\n"
                        "  use_space_transform=True, bake_space_transform=False, axis_forward='-Z', axis_up='Y',\n"
                        "  mesh_smooth_type='FACE', use_mesh_modifiers=False, use_tspace=False,\n"
                        "  add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',\n"
                        "  use_armature_deform_only=True, armature_nodetype='NULL',\n"
                        "  bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,\n"
                        "  bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,\n"
                        "  bake_anim_step=1.0, bake_anim_simplify_factor=0.2,\n"
                        "  path_mode='AUTO', embed_textures=False)\n"
                        f"print('ANIM_OK {nm}')\n"
                    ),
                    "label": f"export_anim_{nm}",
                },
                f"export_anim_{nm}",
            )
            anim_files[nm] = {"path": str(af), "bytes": af.stat().st_size, "frames": nf, "loop": is_loop}
        timings["export_ms"] = round((time.perf_counter() - te) * 1000.0, 2)

        # Reset pose & hide LOD1/LOD2 for clean LOD0 renders
        tv = time.perf_counter()
        c.must(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "arm = bpy.data.objects['Armature']\n"
                    "lod0 = bpy.data.objects['SK_SUP_W01_A_LOD0']\n"
                    "arm.animation_data.action = None\n"
                    "lod0.data.shape_keys.animation_data.action = None\n"
                    "for pb in arm.pose.bones: pb.location=(0,0,0); pb.rotation_euler=(0,0,0); pb.scale=(1,1,1)\n"
                    "for kb in lod0.data.shape_keys.key_blocks[1:]: kb.value=0.0\n"
                    "for nm in ('SK_SUP_W01_A_LOD1','SK_SUP_W01_A_LOD2'):\n"
                    "  bpy.data.objects[nm].hide_viewport=True; bpy.data.objects[nm].hide_render=True\n"
                    "arm.hide_viewport=True; arm.hide_render=True\n"
                ),
                "label": "prep_renders",
            },
            "prep_renders",
        )

        # Hero Cycles render (charming waving 3/4 pose!)
        c.must(
            "exec",
            {
                "code": (
                    "import bpy, math\n"
                    "arm = bpy.data.objects['Armature']\n"
                    "arm.pose.bones['Head'].rotation_euler = (math.radians(-4), math.radians(10), math.radians(-8))\n"
                    "arm.pose.bones['Wing_L'].rotation_euler = (math.radians(-12), 0, math.radians(-104))\n"
                    "arm.pose.bones['Wing_R'].rotation_euler = (0, 0, math.radians(8))\n"
                    "arm.pose.bones['Ear_L'].rotation_euler = (0, 0, math.radians(-8))\n"
                    "arm.pose.bones['Ear_R'].rotation_euler = (0, 0, math.radians(8))\n"
                    "bpy.data.objects['SK_SUP_W01_A_LOD0'].data.shape_keys.key_blocks['jawOpen'].value = 0.35\n"
                    "bpy.context.view_layer.update()\n"
                ),
                "label": "pose_hero",
            },
            "pose_hero",
        )
        c.must(
            "stage",
            {
                "targets": ["SK_SUP_W01_A_LOD0"],
                "camera": [0.36, -1.08, 0.14],
                "lens": 55.0,
                "lighting": "studio",
                "world": [1.0, 0.96, 0.88],
                "world_strength": 1.05,
                "exposure": -0.70,
                "ground": "plane",
                "engine": "CYCLES",
                "samples": 28,
                "resolution": [640, 640],
            },
            "stage_hero",
        )
        c.call(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "for o in bpy.data.objects:\n"
                    "  if o.type == 'LIGHT': o.data.energy *= 0.40\n"
                    "  elif o.type == 'MESH' and not o.name.startswith('SK_SUP_'):\n"
                    "    m = bpy.data.materials.new('M_StageFloor'); m.use_nodes=True\n"
                    "    b = m.node_tree.nodes.get('Principled BSDF')\n"
                    "    b.inputs['Base Color'].default_value = (0.94, 0.88, 0.78, 1.0)\n"
                    "    b.inputs['Roughness'].default_value = 0.92\n"
                    "    o.data.materials.clear(); o.data.materials.append(m)\n"
                    "bpy.context.scene.view_settings.look = 'AgX - Medium High Contrast'\n"
                ),
                "label": "tune_hero_stage",
            },
            "tune_hero_stage",
        )
        c.call("render", {"action": "configure", "engine": "CYCLES", "samples": 28, "resolution": [640, 640], "denoise": True, "time_limit": 25.0}, "cfg_hero_render")
        hero_png = RENDER_DIR / "sup_w01_a_3d_hero.png"
        c.must("render", {"action": "run", "output": str(hero_png)}, "render_hero")

        # Reset to neutral for turnaround, wireframe, face orientation, & LOD shots
        c.must(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "arm = bpy.data.objects['Armature']\n"
                    "for pb in arm.pose.bones: pb.location=(0,0,0); pb.rotation_euler=(0,0,0)\n"
                    "for kb in bpy.data.objects['SK_SUP_W01_A_LOD0'].data.shape_keys.key_blocks[1:]: kb.value=0.0\n"
                    "bpy.context.view_layer.update()\n"
                ),
                "label": "reset_neutral",
            },
            "reset_neutral",
        )
        p_turn = save_first_image(
            c.must("look", {"view": "angles", "targets": ["SK_SUP_W01_A_LOD0"], "isolate": True, "angles": ["front", "left", "back", "iso"], "shading": "material", "size": 384, "labels": False}, "look_turnaround"),
            RENDER_DIR / "sup_w01_a_3d_turnaround",
        )
        p_wire = save_first_image(
            c.must("look", {"view": "angles", "targets": ["SK_SUP_W01_A_LOD0"], "isolate": True, "angles": ["front", "left", "back", "iso"], "shading": "wireframe", "size": 320, "labels": False}, "look_wireframe"),
            RENDER_DIR / "sup_w01_a_3d_wireframe",
        )
        p_face = save_first_image(
            c.must("look", {"view": "angles", "targets": ["SK_SUP_W01_A_LOD0"], "isolate": True, "angles": ["front", "back", "iso", "bottom"], "shading": "face_orientation", "size": 320, "labels": False}, "look_face_orient"),
            RENDER_DIR / "sup_w01_a_3d_face_orientation",
        )

        # 6 Expression frames (front-3/4 look material)
        for enm, shapes, hrot, wlz, wrz, ez in EXPR_SPECS:
            c.must(
                "exec",
                {
                    "code": (
                        "import bpy, math\n"
                        "arm = bpy.data.objects['Armature']\n"
                        "for pb in arm.pose.bones: pb.location=(0,0,0); pb.rotation_euler=(0,0,0)\n"
                        "kbs = bpy.data.objects['SK_SUP_W01_A_LOD0'].data.shape_keys.key_blocks\n"
                        "for kb in kbs[1:]: kb.value=0.0\n"
                        f"for k, v in {json.dumps(shapes)}.items(): kbs[k].value = v\n"
                        f"arm.pose.bones['Head'].rotation_euler = tuple(math.radians(a) for a in {list(hrot)})\n"
                        f"arm.pose.bones['Wing_L'].rotation_euler = (0, 0, math.radians({wlz}))\n"
                        f"arm.pose.bones['Wing_R'].rotation_euler = (0, 0, math.radians({wrz}))\n"
                        f"arm.pose.bones['Ear_L'].rotation_euler = (0, 0, math.radians({ez}))\n"
                        f"arm.pose.bones['Ear_R'].rotation_euler = (0, 0, math.radians({-ez}))\n"
                        "bpy.context.view_layer.update()\n"
                    ),
                    "label": f"pose_expr_{enm}",
                },
                f"pose_expr_{enm}",
            )
            save_first_image(
                c.must("look", {"view": "angles", "targets": ["SK_SUP_W01_A_LOD0"], "isolate": True, "angles": ["front"], "shading": "material", "size": 320, "labels": False}, f"look_expr_{enm}"),
                RENDER_DIR / f"_tmp_expr_{enm}",
            )

        # 9 Animation key-pose frames
        for nm, nf, _, pframe in ANIM_SPECS:
            c.must(
                "exec",
                {
                    "code": (
                        "import bpy\n"
                        "arm = bpy.data.objects['Armature']\n"
                        "lod0 = bpy.data.objects['SK_SUP_W01_A_LOD0']\n"
                        f"a_arm = bpy.data.actions['ACT_ARM_{nm}']\n"
                        f"a_sk = bpy.data.actions['ACT_SK_{nm}']\n"
                        "arm.animation_data.action = a_arm\n"
                        "if hasattr(a_arm, 'slots') and len(a_arm.slots): arm.animation_data.action_slot = a_arm.slots[0]\n"
                        "lod0.data.shape_keys.animation_data.action = a_sk\n"
                        "if hasattr(a_sk, 'slots') and len(a_sk.slots): lod0.data.shape_keys.animation_data.action_slot = a_sk.slots[0]\n"
                        f"bpy.context.scene.frame_set({pframe})\n"
                        "bpy.context.view_layer.update()\n"
                    ),
                    "label": f"pose_anim_{nm}",
                },
                f"pose_anim_{nm}",
            )
            ang = "front" if nm in ("Blink", "Talk", "Happy", "Sad", "Explain") else "iso"
            save_first_image(
                c.must("look", {"view": "angles", "targets": ["SK_SUP_W01_A_LOD0"], "isolate": True, "angles": [ang], "shading": "material", "size": 320, "labels": False}, f"look_anim_{nm}"),
                RENDER_DIR / f"_tmp_anim_{nm}",
            )

        # Side-by-side LOD0 / LOD1 / LOD2 shot (AFTER saving/exporting!)
        c.must(
            "exec",
            {
                "code": (
                    "import bpy\n"
                    "arm = bpy.data.objects['Armature']\n"
                    "arm.animation_data.action = None\n"
                    "bpy.data.objects['SK_SUP_W01_A_LOD0'].data.shape_keys.animation_data.action = None\n"
                    "for pb in arm.pose.bones: pb.location=(0,0,0); pb.rotation_euler=(0,0,0)\n"
                    "for kb in bpy.data.objects['SK_SUP_W01_A_LOD0'].data.shape_keys.key_blocks[1:]: kb.value=0.0\n"
                    "for nm, x in (('SK_SUP_W01_A_LOD0', -0.50), ('SK_SUP_W01_A_LOD1', 0.0), ('SK_SUP_W01_A_LOD2', 0.50)):\n"
                    "  o = bpy.data.objects[nm]; o.hide_viewport=False; o.hide_render=False; o.location=(x, 0, 0)\n"
                    "bpy.context.view_layer.update()\n"
                ),
                "label": "place_lods",
            },
            "place_lods",
        )
        p_lod_m = save_first_image(
            c.must("look", {"view": "angles", "targets": ["SK_SUP_W01_A_LOD0", "SK_SUP_W01_A_LOD1", "SK_SUP_W01_A_LOD2"], "isolate": True, "angles": ["front"], "shading": "material", "size": 768, "labels": False}, "look_lods_mat"),
            RENDER_DIR / "_tmp_lods_mat",
        )
        p_lod_w = save_first_image(
            c.must("look", {"view": "angles", "targets": ["SK_SUP_W01_A_LOD0", "SK_SUP_W01_A_LOD1", "SK_SUP_W01_A_LOD2"], "isolate": True, "angles": ["front"], "shading": "wireframe", "size": 768, "labels": False}, "look_lods_wire"),
            RENDER_DIR / "_tmp_lods_wire",
        )
        timings["renders_ms"] = round((time.perf_counter() - tv) * 1000.0, 2)
        timings["total_ms"] = round((time.perf_counter() - t0) * 1000.0, 2)

        report = {
            "character_id": "SUP_W01_A",
            "suggested_name": "Lenteru",
            "tool": "rust-blender-mcp v0.5.7 (guarded)",
            "blender": "4.5.10 LTS",
            "ops": len(c.op_log),
            "batch_ok": c.batch_ok,
            "timings_ms": timings,
            "geom_output": gr["text"].strip(),
            "rig_anim_output": rr["text"].strip(),
            "bounds_lod0": bnds["text"].strip(),
            "check_lod0": chk0["text"].strip(),
            "check_lod1": chk1["text"].strip(),
            "check_lod2": chk2["text"].strip(),
            "uv_audit": uv_aud["text"].strip()[:500],
            "files": {
                "blend": {"path": str(blend_path), "bytes": blend_path.stat().st_size},
                "sk_fbx": {"path": str(sk_fbx), "bytes": sk_fbx.stat().st_size},
                "albedo": {"path": str(alb_art), "bytes": alb_art.stat().st_size},
                "ao": {"path": str(ao_art), "bytes": ao_art.stat().st_size},
                "lantern": {"path": str(lan_art), "bytes": lan_art.stat().st_size},
                "hero": {"path": str(hero_png), "bytes": hero_png.stat().st_size},
                "turnaround": {"path": str(p_turn), "bytes": p_turn.stat().st_size},
                "wireframe": {"path": str(p_wire), "bytes": p_wire.stat().st_size},
                "face_orientation": {"path": str(p_face), "bytes": p_face.stat().st_size},
            },
            "animations": anim_files,
        }
        out_json.write_text(json.dumps(report, indent=2), encoding="utf-8")
        print(f"[PASS] {gr['text'].splitlines()[0]}")
        print(f"[PASS] {rr['text'].splitlines()[0]}")
        print(f"[PASS] ops={report['ops']} batch_ok={report['batch_ok']} total_ms={timings['total_ms']} sk_fbx={sk_fbx.stat().st_size}B blend={blend_path.stat().st_size}B anims={len(anim_files)}")
        return 0
    finally:
        if blender_pid is not None:
            try:
                c.call("session", {"action": "close", "pid": blender_pid})
            except Exception:
                    pass
        c.close()
        if blender_pid is not None:
            time.sleep(0.8)
            subprocess.run(["taskkill", "/F", "/PID", str(blender_pid)], capture_output=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out-json", default=str(pathlib.Path(tempfile.gettempdir()) / "sup_w01_a_build.json"))
    ap.add_argument("--mcp-bin", default=resolve_mcp_bin())
    ap.add_argument("--blender", default=resolve_blender_exe())
    args = ap.parse_args()
    raise SystemExit(run_build(pathlib.Path(args.out_json), args.mcp_bin, args.blender))


if __name__ == "__main__":
    main()
