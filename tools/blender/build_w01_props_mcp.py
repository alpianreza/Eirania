"""EIRANIA Phase 3 (M3) — W01_LETTER_FOREST Environment Props Builder (Rust Blender MCP).

Drives rust-blender-mcp v0.5.7 over stdio JSON-RPC under `guarded` execution policy
(no TCP ports, Windows named pipe only) on Blender 4.5.10 LTS to produce 4 stylized,
kid-friendly, low-poly environment props sharing 1 unified 512x512 painterly atlas
(plus 1 warm-gold emissive inlay material matching Magical Tree v3 & Lenteru) and 1
painterly 512x512 clearing ground texture:
  1. PROP_W01_LETTER_STUMP (exact top perch y = 0.500 m, flared roots, moss, toadstools, glow rim)
  2. PROP_W01_GRASS_TUFT   (5 plump rounded leaf blades, zero sharp tips)
  3. PROP_W01_LOW_ROCK_A   (pillowy rounded mossy boulder)
  4. PROP_W01_LOW_ROCK_B   (twin smooth mossy pebble cluster)
  5. T_W01_Clearing_Ground.png (512x512 sunlit painterly radial meadow floor)

Usage:
  .venv/Scripts/python.exe tools/blender/build_w01_props_mcp.py [--out-json path] [--preview-out path]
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

SCRIPT_DIR = pathlib.Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from build_magical_tree_mcp import McpClient, resolve_blender_exe, resolve_mcp_bin

REPO_ROOT = SCRIPT_DIR.parents[1]
ART_DIR = REPO_ROOT / "art-source" / "environments" / "w01_props"
UNITY_DIR = REPO_ROOT / "unity-project" / "Assets" / "_Eirania" / "Art" / "Environments" / "W01_Props"
UNITY_TEX_DIR = UNITY_DIR / "Textures"

PROP_NAMES = (
    "PROP_W01_LETTER_STUMP",
    "PROP_W01_GRASS_TUFT",
    "PROP_W01_LOW_ROCK_A",
    "PROP_W01_LOW_ROCK_B",
)


def call_must(client: McpClient, tool: str, args: dict, label: str):
    t0 = time.perf_counter()
    client.req_id += 1
    client._send({"jsonrpc": "2.0", "id": client.req_id, "method": "tools/call", "params": {"name": tool, "arguments": args}})
    msg = client._recv()
    ms = (time.perf_counter() - t0) * 1000.0
    client.op_log.append({"label": label, "tool": tool, "ms": round(ms, 2)})
    if "error" in msg:
        raise RuntimeError(f"MCP error on {label}: {msg['error']}")
    res = msg.get("result", {})
    texts = [c.get("text", "") for c in res.get("content", []) if c.get("type") == "text"]
    imgs = [c for c in res.get("content", []) if c.get("type") == "image"]
    if res.get("isError"):
        raise RuntimeError(f"MCP tool isError on {label}: {' | '.join(texts)[:1000]}")
    if tool == "batch":
        client.batch_ok += 1
    return {"text": "\n".join(texts), "images": imgs}


def save_first_image(resp: dict, path_no_ext: pathlib.Path) -> pathlib.Path:
    if not resp["images"]:
        raise RuntimeError(f"No image returned for {path_no_ext}")
    im = resp["images"][0]
    mime = im.get("mimeType", "image/jpeg")
    ext = ".png" if "png" in mime else ".jpg"
    out = path_no_ext.with_suffix(ext)
    out.write_bytes(base64.b64decode(im["data"]))
    return out


CODE_BUILD_ALL_PROPS = r'''
import bpy, bmesh, math
from mathutils import Vector, Matrix

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
for m in list(bpy.data.meshes):
    bpy.data.meshes.remove(m, do_unlink=True)
for mt in list(bpy.data.materials):
    bpy.data.materials.remove(mt, do_unlink=True)

m_bake = bpy.data.materials.new("TMP_W01_Props_Bake")
m_bake.use_nodes = True
m_glow = bpy.data.materials.new("M_W01_Props_Glow")
m_glow.use_nodes = True

def loft_rings(bm, rings, cap_bot=True, cap_top=True, bot_pt=None, top_pt=None):
    sides = len(rings[0])
    for r in range(len(rings) - 1):
        a, b = rings[r], rings[r + 1]
        for s in range(sides):
            sn = (s + 1) % sides
            bm.faces.new((a[s], a[sn], b[sn], b[s]))
    if cap_bot:
        bp = bot_pt if bot_pt is not None else sum((v.co for v in rings[0]), Vector()) / sides
        bv = bm.verts.new(bp)
        for s in range(sides):
            sn = (s + 1) % sides
            bm.faces.new((bv, rings[0][sn], rings[0][s]))
    if cap_top:
        tp = top_pt if top_pt is not None else sum((v.co for v in rings[-1]), Vector()) / sides
        tv = bm.verts.new(tp)
        for s in range(sides):
            sn = (s + 1) % sides
            bm.faces.new((rings[-1][s], rings[-1][sn], tv))

def make_obj(name, bm, prop_id, region_fn, mat_idx=0):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.verts.ensure_lookup_table()
    me = bpy.data.meshes.new("MESH_" + name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(m_bake)
    me.materials.append(m_glow)
    for p in me.polygons:
        p.material_index = mat_idx
        p.use_smooth = True
    ca = me.color_attributes.new(name="PropMeta", type="FLOAT_COLOR", domain="POINT")
    for i, v in enumerate(me.vertices):
        ca.data[i].color = region_fn(v.co)
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    vg = ob.vertex_groups.new(name=prop_id)
    vg.add(list(range(len(me.vertices))), 1.0, "REPLACE")
    return ob

# Region codes in PropMeta.R:
# 0.00 = Stump bark, 0.15 = Stump top cut wood rings, 0.30 = Moss pillow,
# 0.45 = Toadstool stem, 0.60 = Toadstool cap, 0.75 = Grass blade, 0.90 = Rock stone
# PropMeta.G = radial/height t [0..1], PropMeta.B = extra seed/detail

# ------------------------------------------------------------------------------
# 1. PROP_W01_LETTER_STUMP (exact flat top perch at z = 0.500 m, radius ~0.40 m)
# ------------------------------------------------------------------------------
bm = bmesh.new()
sides = 16
# Fluted stylized stump barrel flaring smoothly at bottom, crisp beveled crown at top
profile = [
    (0.000, 0.500, 0.075),
    (0.070, 0.460, 0.065),
    (0.180, 0.400, 0.045),
    (0.320, 0.385, 0.032),
    (0.445, 0.415, 0.024),
    (0.486, 0.410, 0.014),
    (0.500, 0.382, 0.004),  # exact perch flat rim
    (0.500, 0.250, 0.000),  # inner perch ring (for concentric grain)
    (0.500, 0.120, 0.000),
]
rings = []
for z, rad, flute in profile:
    row = []
    for s in range(sides):
        a = 2.0 * math.pi * s / sides
        f = 1.0 + flute * math.cos(a * 4.0 + z * 1.6) + (flute * 0.45) * math.sin(a * 7.0 - 0.5)
        row.append(bm.verts.new(Vector((math.cos(a) * rad * f, math.sin(a) * rad * f, z))))
    rings.append(row)
loft_rings(bm, rings, cap_bot=True, cap_top=True, bot_pt=Vector((0, 0, 0.0)), top_pt=Vector((0, 0, 0.500)))
make_obj(
    "Stump_Body", bm, "PROP_W01_LETTER_STUMP",
    lambda p: (0.15, min(1.0, math.hypot(p.x, p.y) / 0.40), (math.atan2(p.y, p.x) + math.pi) / (2 * math.pi), 1.0)
    if p.z >= 0.494 else (0.00, max(0.0, min(1.0, p.z / 0.50)), (math.atan2(p.y, p.x) + math.pi) / (2 * math.pi), 1.0),
)

# 4 Plump Flared Roots radiating outward (8 sides x 4 rings each)
for ri in range(4):
    ang = ri * (math.pi * 0.5) + 0.38
    rot = Matrix.Rotation(ang, 4, "Z")
    bm = bmesh.new()
    pts = [
        (0.34, 0.17, 0.095, 0.088),
        (0.47, 0.11, 0.082, 0.072),
        (0.58, 0.055, 0.062, 0.050),
        (0.65, 0.022, 0.036, 0.026),
    ]
    rr = []
    for dist, cz, rw, rh in pts:
        row = []
        for s in range(8):
            th = 2.0 * math.pi * s / 8
            lp = Vector((dist, math.cos(th) * rw, max(0.0, cz + math.sin(th) * rh)))
            row.append(bm.verts.new(rot @ lp))
        rr.append(row)
    loft_rings(bm, rr, cap_bot=False, cap_top=True, top_pt=rot @ Vector((0.68, 0.0, 0.015)))
    make_obj(f"Stump_Root_{ri}", bm, "PROP_W01_LETTER_STUMP", lambda p: (0.00, max(0.0, min(1.0, p.z / 0.50)), 0.3, 1.0))

# Subtle glowing golden inlay torus band around stump top rim (below y=0.500 so feet sit flat!)
bm = bmesh.new()
maj, mn = 18, 6
R_maj, r_min, z_ring = 0.352, 0.011, 0.496
rr = []
for i in range(maj):
    a = 2.0 * math.pi * i / maj
    ca, sa = math.cos(a), math.sin(a)
    row = []
    for j in range(mn):
        b = 2.0 * math.pi * j / mn
        cb, sb = math.cos(b), math.sin(b)
        row.append(bm.verts.new(Vector(((R_maj + r_min * cb) * ca, (R_maj + r_min * cb) * sa, min(0.500, z_ring + r_min * sb)))))
    rr.append(row)
for i in range(maj):
    inext = (i + 1) % maj
    for j in range(mn):
        jnext = (j + 1) % mn
        bm.faces.new((rr[i][j], rr[inext][j], rr[inext][jnext], rr[i][jnext]))
make_obj("Stump_GlowRing", bm, "PROP_W01_LETTER_STUMP", lambda p: (0.15, 0.9, 0.5, 1.0), mat_idx=1)

# 3 Soft Moss Pillows nestled between roots
moss_specs = [
    (Vector((0.40, -0.22, 0.045)), Vector((0.14, 0.10, 0.055)), 0.5),
    (Vector((-0.38, 0.25, 0.040)), Vector((0.13, 0.11, 0.050)), -0.7),
    (Vector((-0.18, -0.43, 0.042)), Vector((0.12, 0.09, 0.048)), 1.2),
]
for mi, (pos, sc, yaw) in enumerate(moss_specs):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
    rot = Matrix.Rotation(yaw, 4, "Z")
    for v in bm.verts:
        p = Vector((v.co.x * sc.x, v.co.y * sc.y, v.co.z * sc.z))
        if p.z < 0.0:
            p.z *= 0.28
        wp = pos + (rot @ p)
        wp.z = max(0.0, wp.z)
        v.co = wp
    make_obj(f"Stump_Moss_{mi}", bm, "PROP_W01_LETTER_STUMP", lambda p, c=pos: (0.30, max(0.0, min(1.0, (p.z) / 0.10)), 0.5, 1.0))

# 2 Cute Rounded Forest Toadstools (coral-amber & sunny cream stem, strictly <= 0.18 m tall)
shroom_specs = [
    (Vector((-0.44, -0.18, 0.0)), 0.095, 0.024, 0.068, 0.042, 0.12),
    (Vector((-0.51, -0.10, 0.0)), 0.062, 0.017, 0.046, 0.030, -0.15),
]
for si, (base, sh, sr, cr, ch, tilt) in enumerate(shroom_specs):
    rot = Matrix.Rotation(tilt, 4, "Y")
    # Stem
    bm = bmesh.new()
    rr = []
    for k in range(3):
        t = k / 2.0
        r = sr * (1.15 - 0.30 * t)
        rr.append([bm.verts.new(base + (rot @ Vector((math.cos(2*math.pi*s/6)*r, math.sin(2*math.pi*s/6)*r, t*sh)))) for s in range(6)])
    loft_rings(bm, rr, cap_bot=True, cap_top=True)
    make_obj(f"Stump_ShroomStem_{si}", bm, "PROP_W01_LETTER_STUMP", lambda p: (0.45, 0.5, 0.5, 1.0))
    # Cap
    bm = bmesh.new()
    cap_base = base + (rot @ Vector((0, 0, sh * 0.92)))
    rr = []
    for k, (rf, zf) in enumerate(((0.95, 0.0), (1.06, 0.25), (0.82, 0.65), (0.42, 0.92))):
        rr.append([bm.verts.new(cap_base + (rot @ Vector((math.cos(2*math.pi*s/8)*cr*rf, math.sin(2*math.pi*s/8)*cr*rf, ch*zf)))) for s in range(8)])
    loft_rings(bm, rr, cap_bot=True, cap_top=True, top_pt=cap_base + (rot @ Vector((0, 0, ch))))
    make_obj(f"Stump_ShroomCap_{si}", bm, "PROP_W01_LETTER_STUMP", lambda p, cb=cap_base, h=ch: (0.60, max(0.0, min(1.0, (p.z - cb.z) / max(1e-4, h))), 0.2 + 0.6 * si, 1.0))

# ------------------------------------------------------------------------------
# 2. PROP_W01_GRASS_TUFT (5 plump rounded curved leaf blades, zero sharp tips)
# ------------------------------------------------------------------------------
blade_specs = [
    (0.00, 0.27, 0.052, 0.11, Vector((0.00, 0.00, 0.0))),
    (1.26, 0.24, 0.048, 0.13, Vector((0.03, 0.02, 0.0))),
    (2.51, 0.25, 0.046, 0.12, Vector((-0.03, 0.02, 0.0))),
    (3.77, 0.21, 0.044, 0.14, Vector((-0.02, -0.03, 0.0))),
    (5.03, 0.22, 0.045, 0.13, Vector((0.03, -0.02, 0.0))),
]
for bi, (yaw, bh, bw, lean, off) in enumerate(blade_specs):
    rot = Matrix.Rotation(yaw, 4, "Z")
    bm = bmesh.new()
    # Soft pillowy 4-sided cross section (rounded plump blade, NOT razor-thin)
    rr = []
    for k, (tz, wf, tf, curve) in enumerate(((0.0, 0.72, 0.65, 0.0), (0.35, 1.0, 0.72, 0.25), (0.72, 0.82, 0.55, 0.68), (0.94, 0.42, 0.35, 0.94))):
        w = bw * wf
        thk = bw * 0.38 * tf
        cx = lean * curve
        cz = bh * tz
        row = [
            bm.verts.new(off + (rot @ Vector((cx + thk, 0.0, cz)))),
            bm.verts.new(off + (rot @ Vector((cx, w, cz)))),
            bm.verts.new(off + (rot @ Vector((cx - thk, 0.0, cz)))),
            bm.verts.new(off + (rot @ Vector((cx, -w, cz)))),
        ]
        rr.append(row)
    tip = off + (rot @ Vector((lean * 1.04, 0.0, bh)))
    loft_rings(bm, rr, cap_bot=False, cap_top=True, top_pt=tip)
    make_obj(f"Grass_Blade_{bi}", bm, "PROP_W01_GRASS_TUFT", lambda p, h=bh, s=bi: (0.75, max(0.0, min(1.0, p.z / h)), s / 5.0, 1.0))

# ------------------------------------------------------------------------------
# 3. PROP_W01_LOW_ROCK_A (pillowy rounded mossy boulder, ~0.58 x 0.46 x 0.30 m)
# ------------------------------------------------------------------------------
bm = bmesh.new()
bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
for v in bm.verts:
    nx, ny, nz = v.co.x, v.co.y, v.co.z
    wob = 1.0 + 0.09 * math.sin(nx * 3.2 + 0.4) * math.cos(ny * 2.8) + 0.06 * math.cos(nz * 3.5 - nx)
    px = nx * 0.29 * wob
    py = ny * 0.23 * wob
    pz = (nz * 0.21 + 0.105) * wob
    if pz < 0.0:
        pz = 0.0
    v.co = Vector((px, py, pz))
# Moss cap cushion on top of Rock A
make_obj("RockA_Main", bm, "PROP_W01_LOW_ROCK_A", lambda p: (0.90, max(0.0, min(1.0, p.z / 0.30)), 0.25, 1.0))

# ------------------------------------------------------------------------------
# 4. PROP_W01_LOW_ROCK_B (twin smooth mossy pebble cluster, ~0.52 x 0.38 x 0.24 m)
# ------------------------------------------------------------------------------
for ri, (center, sc, yaw, subdiv, seed) in enumerate((
    (Vector((-0.07, 0.02, 0.0)), (0.21, 0.17, 0.16), 0.35, 2, 0.7),
    (Vector((0.15, -0.06, 0.0)), (0.125, 0.105, 0.095), -0.6, 1, 1.9),
)):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    rot = Matrix.Rotation(yaw, 4, "Z")
    for v in bm.verts:
        nx, ny, nz = v.co.x, v.co.y, v.co.z
        wob = 1.0 + 0.08 * math.cos(nx * 3.1 + seed) * math.sin(ny * 2.9 - seed)
        lp = Vector((nx * sc[0] * wob, ny * sc[1] * wob, max(0.0, (nz * sc[2] + sc[2] * 0.56) * wob)))
        v.co = center + (rot @ lp)
    make_obj(f"RockB_Part_{ri}", bm, "PROP_W01_LOW_ROCK_B", lambda p: (0.90, max(0.0, min(1.0, p.z / 0.24)), 0.75, 1.0))

# Join all parts temporarily into 1 atlas-pack object? Keep 4 separate _LOD0 objects placed at spaced X
# during shared Smart UV pack & AO bake so they don't occlude each other, then reset to origin (0,0,0)!
groups = {
    "PROP_W01_LETTER_STUMP": [],
    "PROP_W01_GRASS_TUFT": [],
    "PROP_W01_LOW_ROCK_A": [],
    "PROP_W01_LOW_ROCK_B": [],
}
for o in list(bpy.data.objects):
    for g in groups:
        if g in o.vertex_groups:
            groups[g].append(o)

bake_offsets = {
    "PROP_W01_LETTER_STUMP": Vector((0.0, 0.0, 0.0)),
    "PROP_W01_GRASS_TUFT": Vector((2.2, 0.0, 0.0)),
    "PROP_W01_LOW_ROCK_A": Vector((4.0, 0.0, 0.0)),
    "PROP_W01_LOW_ROCK_B": Vector((5.8, 0.0, 0.0)),
}
joined = []
for g, objs in groups.items():
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = f"{g}_LOD0"
    ob.data.name = f"MESH_{g}_LOD0"
    # Ground-snap exactly to z = 0.000
    min_z = min(v.co.z for v in ob.data.vertices)
    if abs(min_z) > 1e-6:
        for v in ob.data.vertices:
            v.co.z = max(0.0, v.co.z - min_z)
    ob.location = bake_offsets[g]
    ob.data.update()
    joined.append(ob)

# Join into single temporary atlas mesh for clean shared 0..1 UV packing & single bake call
bpy.ops.object.select_all(action="DESELECT")
for o in joined:
    o.select_set(True)
bpy.context.view_layer.objects.active = joined[0]
bpy.ops.object.join()
atlas = bpy.context.active_object
atlas.name = "TMP_W01_Props_AtlasMesh"
atlas.location = (0, 0, 0)

# Report exact per-prop tri counts
counts = {}
for g in groups:
    vidx = atlas.vertex_groups[g].index
    vset = {v.index for v in atlas.data.vertices if any(gr.group == vidx for gr in v.groups)}
    counts[g] = sum(max(0, len(p.vertices) - 2) for p in atlas.data.polygons if all(vi in vset for vi in p.vertices))
print(f"PROPS_GEOM_OK tris={counts} total_verts={len(atlas.data.vertices)} total_polys={len(atlas.data.polygons)}")
'''

CODE_SETUP_SHADERS = r'''
import bpy, math

def hex_lin(h):
    h = h.lstrip("#")
    vals = [int(h[i:i+2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in vals) + (1.0,)

def setup_helpers(nt):
    def mix_col(fac, a, b, blend="MIX"):
        n = nt.nodes.new("ShaderNodeMix")
        n.data_type = "RGBA"
        n.blend_type = blend
        n.clamp_factor = True
        if isinstance(fac, (int, float)): n.inputs["Factor"].default_value = fac
        else: nt.links.new(fac, n.inputs["Factor"])
        if isinstance(a, tuple): n.inputs["A"].default_value = a
        else: nt.links.new(a, n.inputs["A"])
        if isinstance(b, tuple): n.inputs["B"].default_value = b
        else: nt.links.new(b, n.inputs["B"])
        return n.outputs["Result"]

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

    def map_r(v, f0, f1, t0, t1):
        n = nt.nodes.new("ShaderNodeMapRange")
        n.clamp = True
        n.inputs["From Min"].default_value = f0
        n.inputs["From Max"].default_value = f1
        n.inputs["To Min"].default_value = t0
        n.inputs["To Max"].default_value = t1
        nt.links.new(v, n.inputs["Value"])
        return n.outputs["Result"]

    return mix_col, math_op, map_r

mat = bpy.data.materials["TMP_W01_Props_Bake"]
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
mix_col, math_op, map_r = setup_helpers(nt)

out = nt.nodes.new("ShaderNodeOutputMaterial")
emit = nt.nodes.new("ShaderNodeEmission")
emit.inputs["Strength"].default_value = 1.0
nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])

geom = nt.nodes.new("ShaderNodeNewGeometry")
sep_n = nt.nodes.new("ShaderNodeSeparateXYZ")
nt.links.new(geom.outputs["Normal"], sep_n.inputs["Vector"])

attr = nt.nodes.new("ShaderNodeAttribute")
attr.attribute_name = "PropMeta"
sep_m = nt.nodes.new("ShaderNodeSeparateColor")
nt.links.new(attr.outputs["Color"], sep_m.inputs["Color"])
reg, mg, mb = sep_m.outputs["Red"], sep_m.outputs["Green"], sep_m.outputs["Blue"]

def is_reg(val):
    return map_r(math_op("ABSOLUTE", math_op("SUBTRACT", reg, val)), 0.04, 0.07, 1.0, 0.0)

# Painterly noise generators (stretched vertical bark + dappled organic stone/moss)
mapping_bark = nt.nodes.new("ShaderNodeMapping")
mapping_bark.inputs["Scale"].default_value = (14.0, 14.0, 3.2)
nt.links.new(geom.outputs["Position"], mapping_bark.inputs["Vector"])
n_bark = nt.nodes.new("ShaderNodeTexNoise")
n_bark.inputs["Scale"].default_value = 2.6
n_bark.inputs["Detail"].default_value = 6.0
n_bark.inputs["Roughness"].default_value = 0.62
nt.links.new(mapping_bark.outputs["Vector"], n_bark.inputs["Vector"])

n_soft = nt.nodes.new("ShaderNodeTexNoise")
n_soft.inputs["Scale"].default_value = 9.5
n_soft.inputs["Detail"].default_value = 5.0
n_soft.inputs["Roughness"].default_value = 0.58
nt.links.new(geom.outputs["Position"], n_soft.inputs["Vector"])

n_fine = nt.nodes.new("ShaderNodeTexNoise")
n_fine.inputs["Scale"].default_value = 26.0
n_fine.inputs["Detail"].default_value = 4.0
nt.links.new(geom.outputs["Position"], n_fine.inputs["Vector"])

# 0.00 Stump bark (matches Magical Tree v3 warm chocolate-cinnamon bark + painterly grain)
c_bark = mix_col(mg, hex_lin("#5E3A2B"), hex_lin("#9E6B52"))
c_bark = mix_col(map_r(n_bark.outputs["Fac"], 0.28, 0.72, 0.0, 0.65), c_bark, hex_lin("#4D2D20"))
c_bark = mix_col(map_r(n_bark.outputs["Fac"], 0.60, 0.85, 0.0, 0.45), c_bark, hex_lin("#B78262"))

# 0.15 Stump top cut wood (warm honey-cream + concentric painted growth rings!)
ring_wave = math_op("SINE", math_op("ADD", math_op("MULTIPLY", mg, 34.0), math_op("MULTIPLY", n_soft.outputs["Fac"], 3.2)))
ring_fac = map_r(ring_wave, -0.4, 0.8, 0.0, 1.0)
c_top = mix_col(mg, hex_lin("#F6DEB2"), hex_lin("#D9A86C"))
c_top = mix_col(ring_fac, c_top, hex_lin("#BA8148"))
c_top = mix_col(map_r(mg, 0.86, 0.99, 0.0, 1.0), c_top, hex_lin("#8B5A3C"))

# 0.30 Moss pillow (lush storybook emerald -> sunlit chartreuse tip)
c_moss = mix_col(mg, hex_lin("#3F8F54"), hex_lin("#7FD16A"))
c_moss = mix_col(map_r(n_soft.outputs["Fac"], 0.3, 0.75, 0.0, 0.55), c_moss, hex_lin("#5AB363"))

# 0.45 Toadstool stem (warm cream)
c_sstem = mix_col(n_soft.outputs["Fac"], hex_lin("#E8D6B5"), hex_lin("#FFF5E1"))

# 0.60 Toadstool cap (warm coral-berry with soft golden highlight & Voronoi cream dots!)
c_scap = mix_col(mg, hex_lin("#C74B4B"), hex_lin("#F07B67"))
vor = nt.nodes.new("ShaderNodeTexVoronoi")
vor.inputs["Scale"].default_value = 46.0
nt.links.new(geom.outputs["Position"], vor.inputs["Vector"])
dots = map_r(vor.outputs["Distance"], 0.18, 0.28, 1.0, 0.0)
c_scap = mix_col(dots, c_scap, hex_lin("#FFF3D4"))

# 0.75 Grass blade (deep meadow base -> sunny lime-sage rounded tip + subtle per-blade warmth)
c_grass = mix_col(mg, hex_lin("#388550"), hex_lin("#94DB6B"))
c_grass = mix_col(math_op("MULTIPLY", mb, 0.35), c_grass, hex_lin("#6CC45C"))
c_grass = mix_col(map_r(n_fine.outputs["Fac"], 0.35, 0.75, 0.0, 0.35), c_grass, hex_lin("#B5E87E"))

# 0.90 Rock stone (warm storybook taupe-grey + fine mineral speckles + natural top moss cap!)
c_rock = mix_col(mg, hex_lin("#6F6E6A"), hex_lin("#B8B4A8"))
c_rock = mix_col(map_r(n_soft.outputs["Fac"], 0.3, 0.72, 0.0, 0.48), c_rock, hex_lin("#8E8B82"))
c_rock = mix_col(map_r(n_fine.outputs["Fac"], 0.55, 0.80, 0.0, 0.35), c_rock, hex_lin("#CFCAC0"))
moss_mask = map_r(math_op("ADD", sep_n.outputs["Z"], math_op("MULTIPLY", math_op("SUBTRACT", n_soft.outputs["Fac"], 0.5), 0.45)), 0.62, 0.80, 0.0, 1.0)
c_rock = mix_col(moss_mask, c_rock, c_moss)

c = c_bark
c = mix_col(is_reg(0.15), c, c_top)
c = mix_col(is_reg(0.30), c, c_moss)
c = mix_col(is_reg(0.45), c, c_sstem)
c = mix_col(is_reg(0.60), c, c_scap)
c = mix_col(is_reg(0.75), c, c_grass)
c = mix_col(is_reg(0.90), c, c_rock)

# Soft tinted warm AO baked gently into albedo (0.38)
ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
ao.samples = 8
ao.inputs["Distance"].default_value = 0.28
nt.links.new(c, ao.inputs["Color"])
c_out = mix_col(0.38, c, mix_col(ao.outputs["AO"], hex_lin("#4F3B2E"), (1, 1, 1, 1)), blend="MULTIPLY")
nt.links.new(c_out, emit.inputs["Color"])

# Glow material matching Magical Tree v3 (#FFB703 warm honey gold)
mglow = bpy.data.materials["M_W01_Props_Glow"]
mglow.use_nodes = True
ng = mglow.node_tree
ng.nodes.clear()
og = ng.nodes.new("ShaderNodeOutputMaterial")
eg = ng.nodes.new("ShaderNodeEmission")
eg.inputs["Color"].default_value = hex_lin("#FFD147")
eg.inputs["Strength"].default_value = 1.6
ng.links.new(eg.outputs["Emission"], og.inputs["Surface"])
print("PROPS_SHADERS_OK")
'''

CODE_GROUND_TEX = r'''
import bpy

def hex_lin(h):
    h = h.lstrip("#")
    vals = [int(h[i:i+2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in vals) + (1.0,)

bpy.ops.mesh.primitive_plane_add(size=2.0, location=(0, 0, -5.0))
plane = bpy.context.active_object
plane.name = "TMP_GroundBakePlane"
mat = bpy.data.materials.new("TMP_GroundBakeMat")
mat.use_nodes = True
plane.data.materials.append(mat)
nt = mat.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial")
emit = nt.nodes.new("ShaderNodeEmission")
nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])

tc = nt.nodes.new("ShaderNodeTexCoord")
sep = nt.nodes.new("ShaderNodeSeparateXYZ")
nt.links.new(tc.outputs["UV"], sep.inputs["Vector"])

def m_op(op, a, b=None):
    n = nt.nodes.new("ShaderNodeMath")
    n.operation = op
    if isinstance(a, (int, float)): n.inputs[0].default_value = a
    else: nt.links.new(a, n.inputs[0])
    if b is not None:
        if isinstance(b, (int, float)): n.inputs[1].default_value = b
        else: nt.links.new(b, n.inputs[1])
    return n.outputs["Value"]

def map_r(v, f0, f1, t0, t1):
    n = nt.nodes.new("ShaderNodeMapRange")
    n.clamp = True
    n.inputs["From Min"].default_value = f0; n.inputs["From Max"].default_value = f1
    n.inputs["To Min"].default_value = t0; n.inputs["To Max"].default_value = t1
    nt.links.new(v, n.inputs["Value"])
    return n.outputs["Result"]

def mix_c(fac, a, b):
    n = nt.nodes.new("ShaderNodeMix"); n.data_type = "RGBA"; n.clamp_factor = True
    if isinstance(fac, (int, float)): n.inputs["Factor"].default_value = fac
    else: nt.links.new(fac, n.inputs["Factor"])
    if isinstance(a, tuple): n.inputs["A"].default_value = a
    else: nt.links.new(a, n.inputs["A"])
    if isinstance(b, tuple): n.inputs["B"].default_value = b
    else: nt.links.new(b, n.inputs["B"])
    return n.outputs["Result"]

dx = m_op("SUBTRACT", sep.outputs["X"], 0.5)
dy = m_op("SUBTRACT", sep.outputs["Y"], 0.5)
r = m_op("SQRT", m_op("ADD", m_op("POWER", dx, 2.0), m_op("POWER", dy, 2.0)))

n1 = nt.nodes.new("ShaderNodeTexNoise"); n1.inputs["Scale"].default_value = 7.0; n1.inputs["Detail"].default_value = 5.0
nt.links.new(tc.outputs["UV"], n1.inputs["Vector"])
n2 = nt.nodes.new("ShaderNodeTexNoise"); n2.inputs["Scale"].default_value = 28.0; n2.inputs["Detail"].default_value = 4.0
nt.links.new(tc.outputs["UV"], n2.inputs["Vector"])

# Sunlit butter-green clearing center -> lush meadow -> soft shaded rim
c = mix_c(map_r(r, 0.06, 0.34, 0.0, 1.0), hex_lin("#A6DE6F"), hex_lin("#6FBC50"))
c = mix_c(map_r(r, 0.30, 0.50, 0.0, 1.0), c, hex_lin("#4B9449"))
c = mix_c(map_r(n1.outputs["Fac"], 0.28, 0.72, 0.0, 0.38), c, hex_lin("#8AD162"))
c = mix_c(map_r(n2.outputs["Fac"], 0.45, 0.78, 0.0, 0.22), c, hex_lin("#B7E880"))
# Soft warm cream-ochre storybook clearing path glow in inner ring
c = mix_c(map_r(m_op("ADD", r, m_op("MULTIPLY", m_op("SUBTRACT", n1.outputs["Fac"], 0.5), 0.12)), 0.11, 0.21, 0.32, 0.0), c, hex_lin("#E8D29B"))
# Tiny warm wildflower speckles near meadow mid-ring
vor = nt.nodes.new("ShaderNodeTexVoronoi"); vor.inputs["Scale"].default_value = 42.0
nt.links.new(tc.outputs["UV"], vor.inputs["Vector"])
fl = m_op("MULTIPLY", map_r(vor.outputs["Distance"], 0.06, 0.12, 1.0, 0.0), map_r(r, 0.18, 0.28, 0.0, 0.75))
c = mix_c(fl, c, hex_lin("#FFF2B8"))

nt.links.new(c, emit.inputs["Color"])
print("GROUND_SHADER_OK")
'''


def make_split_and_lod_code(alb_path: str, ao_path: str) -> str:
    return rf'''
import bpy, bmesh
from mathutils import Vector

# Remove temporary ground plane
gp = bpy.data.objects.get("TMP_GroundBakePlane")
if gp:
    bpy.data.objects.remove(gp, do_unlink=True)

# Build final runtime material M_W01_Props_Atlas (Principled BSDF + packed Albedo & AO)
m_rt = bpy.data.materials.new("M_W01_Props_Atlas")
m_rt.use_nodes = True
nt = m_rt.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial")
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
bsdf.inputs["Roughness"].default_value = 0.82
bsdf.inputs["Specular IOR Level"].default_value = 0.22
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

img_alb = bpy.data.images.load(r"{alb_path}", check_existing=True)
img_alb.colorspace_settings.name = "sRGB"
img_ao = bpy.data.images.load(r"{ao_path}", check_existing=True)
img_ao.colorspace_settings.name = "Non-Color"
img_alb.pack()
img_ao.pack()

ta = nt.nodes.new("ShaderNodeTexImage"); ta.image = img_alb
nt.links.new(ta.outputs["Color"], bsdf.inputs["Base Color"])

atlas = bpy.data.objects["TMP_W01_Props_AtlasMesh"]
m_glow = bpy.data.materials["M_W01_Props_Glow"]

bake_offsets = {{
    "PROP_W01_LETTER_STUMP": Vector((0.0, 0.0, 0.0)),
    "PROP_W01_GRASS_TUFT": Vector((2.2, 0.0, 0.0)),
    "PROP_W01_LOW_ROCK_A": Vector((4.0, 0.0, 0.0)),
    "PROP_W01_LOW_ROCK_B": Vector((5.8, 0.0, 0.0)),
}}

summary = {{}}
for pname, off in bake_offsets.items():
    # Duplicate atlas and keep only vertices belonging to `pname`
    dup = atlas.copy()
    dup.data = atlas.data.copy()
    bpy.context.collection.objects.link(dup)
    vidx = dup.vertex_groups[pname].index
    keep = {{v.index for v in dup.data.vertices if any(gr.group == vidx for gr in v.groups)}}
    bm = bmesh.new()
    bm.from_mesh(dup.data)
    bm.verts.ensure_lookup_table()
    to_del = [v for v in bm.verts if v.index not in keep]
    bmesh.ops.delete(bm, geom=to_del, context="VERTS")
    for v in bm.verts:
        v.co -= off
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(dup.data)
    bm.free()
    dup.vertex_groups.clear()
    dup.name = f"{{pname}}_LOD0"
    dup.data.name = f"MESH_{{pname}}_LOD0"
    dup.data.materials.clear()
    dup.data.materials.append(m_rt)
    if pname == "PROP_W01_LETTER_STUMP":
        dup.data.materials.append(m_glow)
    else:
        for p in dup.data.polygons:
            p.material_index = 0
    for p in dup.data.polygons:
        p.use_smooth = True
    # Remove bake-only PropMeta color attribute so Unity mesh stays tiny
    if "PropMeta" in dup.data.color_attributes:
        dup.data.color_attributes.remove(dup.data.color_attributes["PropMeta"])
    dup.location = (0, 0, 0)
    dup.data.update()

    t0 = sum(max(0, len(p.vertices) - 2) for p in dup.data.polygons)
    min_z = min(v.co.z for v in dup.data.vertices)
    max_z = max(v.co.z for v in dup.data.vertices)
    # Snap strictly to z = 0
    if abs(min_z) > 1e-6:
        for v in dup.data.vertices:
            v.co.z = max(0.0, v.co.z - min_z)
        max_z -= min_z

    # Generate LOD1 (50%) and LOD2 (25%) with UV delimiter
    lod_tris = [t0]
    for li, ratio in ((1, 0.50), (2, 0.28 if pname == "PROP_W01_GRASS_TUFT" else 0.25)):
        lo = dup.copy()
        lo.data = dup.data.copy()
        lo.name = f"{{pname}}_LOD{{li}}"
        lo.data.name = f"MESH_{{pname}}_LOD{{li}}"
        bpy.context.collection.objects.link(lo)
        dm = lo.modifiers.new("Decimate", "DECIMATE")
        dm.decimate_type = "COLLAPSE"
        dm.ratio = ratio
        dm.delimit = {{"MATERIAL", "UV"}}
        bpy.ops.object.select_all(action="DESELECT")
        lo.select_set(True)
        bpy.context.view_layer.objects.active = lo
        bpy.ops.object.modifier_apply(modifier=dm.name)
        for p in lo.data.polygons:
            p.use_smooth = True
        lod_tris.append(sum(max(0, len(p.vertices) - 2) for p in lo.data.polygons))
    summary[pname] = {{"tris": lod_tris, "height_m": round(max_z, 4), "mats": len(dup.data.materials)}}

bpy.data.objects.remove(atlas, do_unlink=True)
old_m = bpy.data.materials.get("TMP_W01_Props_Bake")
if old_m:
    bpy.data.materials.remove(old_m, do_unlink=True)
print("SPLIT_LOD_OK " + str(summary))
'''


def run_build(out_json: pathlib.Path, preview_out: pathlib.Path | None, mcp_bin: str, blender_exe: str) -> int:
    ART_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_DIR.mkdir(parents=True, exist_ok=True)
    UNITY_TEX_DIR.mkdir(parents=True, exist_ok=True)

    alb_art = ART_DIR / "T_PROP_W01_Props_Albedo.png"
    ao_art = ART_DIR / "T_PROP_W01_Props_AO.png"
    gnd_art = ART_DIR / "T_W01_Clearing_Ground.png"
    blend_path = ART_DIR / "PROP_W01_GROUND_PROPS.blend"

    c = McpClient(mcp_bin, blender_exe)
    blender_pid = None
    t0 = time.perf_counter()
    try:
        c.req_id += 1
        c._send({"jsonrpc": "2.0", "id": c.req_id, "method": "initialize", "params": {"protocolVersion": "2024-11-05", "capabilities": {}, "clientInfo": {"name": "eirania-w01-props", "version": "1.0"}}})
        c._recv()
        c._send({"jsonrpc": "2.0", "method": "notifications/initialized", "params": {}})

        call_must(c, "session", {"action": "launch", "headless": True}, "session_launch")
        lst = call_must(c, "session", {"action": "list"}, "session_list")
        blender_pid = int(re.search(r"pid\s+(\d+)", lst["text"]).group(1))

        call_must(c, "file", {"action": "new", "discard_changes": True}, "file_new")
        gr = call_must(c, "exec", {"code": CODE_BUILD_ALL_PROPS, "label": "build_props"}, "build_props")
        call_must(
            c,
            "batch",
            {
                "steps": [
                    {"op": "mesh_edit", "args": {"op": "merge", "objects": ["TMP_W01_Props_AtlasMesh"], "distance": 0.0002}},
                    {"op": "mesh_edit", "args": {"op": "delete_loose", "objects": ["TMP_W01_Props_AtlasMesh"]}},
                    {"op": "mesh_edit", "args": {"op": "normals", "objects": ["TMP_W01_Props_AtlasMesh"]}},
                    {"op": "mesh_edit", "args": {"op": "shade_smooth", "objects": ["TMP_W01_Props_AtlasMesh"]}},
                    {"op": "uv", "args": {"objects": ["TMP_W01_Props_AtlasMesh"], "method": "smart", "angle_limit": 66.0, "margin": 0.015}},
                ],
                "atomic": True,
                "label": "clean_uv_props",
            },
            "batch_clean_uv",
        )

        # Bake shared 512x512 Albedo + AO + Ground Floor Texture
        call_must(c, "exec", {"code": CODE_SETUP_SHADERS, "label": "setup_shaders"}, "setup_shaders")
        call_must(c, "exec", {"code": CODE_GROUND_TEX, "label": "setup_ground"}, "setup_ground")
        call_must(c, "render", {"action": "configure", "engine": "CYCLES", "device": "CPU"}, "cfg_cycles")
        call_must(c, "bake", {"object": "TMP_W01_Props_AtlasMesh", "kind": "emit", "size": 512, "samples": 12, "margin": 6, "output": str(alb_art), "connect": False, "preview_size": 0}, "bake_albedo")
        call_must(c, "bake", {"object": "TMP_W01_Props_AtlasMesh", "kind": "ao", "size": 512, "samples": 16, "margin": 6, "output": str(ao_art), "connect": False, "preview_size": 0}, "bake_ao")
        call_must(c, "bake", {"object": "TMP_GroundBakePlane", "kind": "emit", "size": 512, "samples": 8, "margin": 4, "output": str(gnd_art), "connect": False, "preview_size": 0}, "bake_ground")

        for tf in (alb_art, ao_art, gnd_art):
            shutil.copy2(tf, UNITY_TEX_DIR / tf.name)

        sr = call_must(c, "exec", {"code": make_split_and_lod_code(str(alb_art), str(ao_art)), "label": "split_lods"}, "split_lods")

        # Validate each LOD0 against game profile
        checks = {}
        budgets = {
            "PROP_W01_LETTER_STUMP": 1800,
            "PROP_W01_GRASS_TUFT": 300,
            "PROP_W01_LOW_ROCK_A": 400,
            "PROP_W01_LOW_ROCK_B": 420,
        }
        for pn, bgt in budgets.items():
            chk = call_must(c, "measure", {"action": "check", "objects": [f"{pn}_LOD0"], "profile": "game", "max_tris": bgt}, f"check_{pn}")
            checks[pn] = chk["text"].strip()

        # Save master .blend
        call_must(c, "file", {"action": "save_as", "path": str(blend_path), "compress": True}, "save_blend")

        # Export each prop FBX (LOD0 + LOD1 + LOD2 at origin for automatic Unity LODGroup)
        fbx_files = {}
        for pn in PROP_NAMES:
            fp = UNITY_DIR / f"{pn}.fbx"
            call_must(
                c,
                "exec",
                {
                    "code": (
                        "import bpy\n"
                        "bpy.ops.object.select_all(action='DESELECT')\n"
                        f"for li in (0, 1, 2): bpy.data.objects['{pn}_LOD' + str(li)].select_set(True)\n"
                        "bpy.ops.export_scene.fbx(\n"
                        f"  filepath=r'{fp}', use_selection=True, object_types={{'MESH'}},\n"
                        "  global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',\n"
                        "  use_space_transform=True, bake_space_transform=True, axis_forward='-Z', axis_up='Y',\n"
                        "  mesh_smooth_type='FACE', use_mesh_modifiers=False, use_tspace=False,\n"
                        "  bake_anim=False, path_mode='AUTO', embed_textures=False)\n"
                    ),
                    "label": f"export_{pn}",
                },
                f"export_{pn}",
            )
            fbx_files[pn] = {"path": str(fp), "bytes": fp.stat().st_size}

        # Render showcase image (AFTER saving/exporting!)
        showcase_saved = None
        if preview_out is not None:
            call_must(
                c,
                "exec",
                {
                    "code": (
                        "import bpy\n"
                        "for o in bpy.data.objects:\n"
                        "  if o.name.endswith(('_LOD1','_LOD2')): o.hide_viewport=True; o.hide_render=True\n"
                        "locs = {'PROP_W01_LETTER_STUMP_LOD0':(-1.05,0,0),'PROP_W01_GRASS_TUFT_LOD0':(0.05,0.1,0),'PROP_W01_LOW_ROCK_A_LOD0':(0.75,0,0),'PROP_W01_LOW_ROCK_B_LOD0':(1.50,0,0)}\n"
                        "for k, v in locs.items(): bpy.data.objects[k].location = v\n"
                        "bpy.context.view_layer.update()\n"
                    ),
                    "label": "layout_showcase",
                },
                "layout_showcase",
            )
            lk = call_must(
                c,
                "look",
                {
                    "view": "angles",
                    "targets": [f"{pn}_LOD0" for pn in PROP_NAMES],
                    "isolate": True,
                    "angles": ["iso", "front"],
                    "shading": "material",
                    "size": 512,
                    "labels": True,
                },
                "look_showcase",
            )
            preview_out.parent.mkdir(parents=True, exist_ok=True)
            showcase_saved = str(save_first_image(lk, preview_out.with_suffix("")))

        total_ms = round((time.perf_counter() - t0) * 1000.0, 2)
        report = {
            "tool": "rust-blender-mcp v0.5.7 (guarded)",
            "ops": len(c.op_log),
            "batch_ok": c.batch_ok,
            "total_ms": total_ms,
            "geom": gr["text"].splitlines()[0],
            "split_lod": sr["text"].splitlines()[0],
            "checks": checks,
            "blend_bytes": blend_path.stat().st_size,
            "textures": {tf.name: tf.stat().st_size for tf in (alb_art, ao_art, gnd_art)},
            "fbx": fbx_files,
            "preview": showcase_saved,
        }
        out_json.write_text(json.dumps(report, indent=2), encoding="utf-8")
        print(f"[PASS] {report['geom']}")
        print(f"[PASS] {report['split_lod']}")
        print(f"[PASS] ops={report['ops']} batch_ok={report['batch_ok']} total_ms={total_ms} blend={report['blend_bytes']}B preview={showcase_saved}")
        return 0
    finally:
        if blender_pid is not None:
            try:
                call_must(c, "session", {"action": "close", "pid": blender_pid}, "close")
            except Exception:
                pass
        c.proc.kill()
        if blender_pid is not None:
            time.sleep(0.5)
            subprocess.run(["taskkill", "/F", "/PID", str(blender_pid)], capture_output=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out-json", default=str(pathlib.Path(tempfile.gettempdir()) / "w01_props_build.json"))
    ap.add_argument("--preview-out", default="")
    args = ap.parse_args()
    prev = pathlib.Path(args.preview_out) if args.preview_out else None
    raise SystemExit(run_build(pathlib.Path(args.out_json), prev, resolve_mcp_bin(), resolve_blender_exe()))


if __name__ == "__main__":
    main()
