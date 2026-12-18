"""EIRANIA — M3 Track B Production Builder for 4 Approved V2 Main Characters (IB1, IB3, IG1, IG3).

Runs inside Blender 4.5.10 LTS (`bpy`, `bmesh`, `mathutils`, `numpy`, zero `pip install`).
Generates:
  - 4 hand-painted 1024x1024 albedo atlases (`v2_char_textures.py`)
  - 4 rigged 1.000m stylized matte-satin 3D characters (`LOD0` 6,500-9,500 tris, `LOD1`, `LOD2`)
    sharing the exact 37-core-bone armature (+2 secondary bones for IG1 ponytail / IG3 bergo)
    from `shared_rig_contract.json`, 4-bone-max smooth analytical capsule weights, and 18 real
    functional blendshapes (blinks, brows, smiles, & visemes).
  - 11 shared animation clips (`ANIM_EIRANIA_SHARED_ALL.fbx`) matching `animation_states_contract.json`.
  - Saves `.blend` sources under `art-source/characters-3d/<cid>/` (never touching frozen Phase 2 JPGs).
  - Exports FBX 7.4 Binary to `unity-project/Assets/_Eirania/Art/Characters/<CID>/SK_<CID>.fbx`.
  - Validates every character with `validate_eirania_rig.py`.
  - Renders 4-view turnaround boards (Front/3-4/Side/Back) + 4-hero lineup preview via Cycles CPU.

Usage:
  blender --background --factory-startup --python tools/blender/build_v2_main_characters.py -- \
    [--only CHAR_MC_BOY_01] [--skip-renders] [--preview-dir path]
"""

import argparse
import json
import math
import pathlib
import shutil
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

SCRIPT_DIR = pathlib.Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

from export_eirania_fbx import export_fbx
from v2_char_textures import TILES, paint_character_atlas
from validate_eirania_rig import validate_scene

REPO_ROOT = SCRIPT_DIR.parents[1]
CONTRACT_PATH = REPO_ROOT / "unity-project/Assets/_Eirania/Resources/Contracts/shared_rig_contract.json"
ANIM_CONTRACT_PATH = REPO_ROOT / "unity-project/Assets/_Eirania/Resources/Contracts/animation_states_contract.json"
ART_SRC_3D = REPO_ROOT / "art-source/characters-3d"
UNITY_CHARS = REPO_ROOT / "unity-project/Assets/_Eirania/Art/Characters"
UNITY_SHARED = REPO_ROOT / "unity-project/Assets/_Eirania/Art/Shared"

ALL_CHARS = ["CHAR_MC_BOY_01", "CHAR_MC_BOY_02", "CHAR_MC_GIRL_01", "CHAR_MC_GIRL_02"]


def unity_to_blender(vec3):
    # Matches create_dummy_rig_fbx.py: Unity (+X left, +Y up, +Z forward) -> Blender (-X left, -Y forward, +Z up)
    x, y, z = vec3
    return Vector((-x, -z, y))


def map_uv(tile_key: str, u_loc: float, v_loc: float):
    u0, v0, u1, v1 = TILES[tile_key]
    u = max(0.0, min(1.0, u_loc))
    v = max(0.0, min(1.0, v_loc))
    return (u0 + (u1 - u0) * u, v0 + (v1 - v0) * v)


# ---------------------------------------------------------------------------
# Mesh Builder (closed manifold bmesh sub-shells + semantic vertex tags)
# ---------------------------------------------------------------------------

class CharMeshBuilder:
    """Collects tagged closed manifold bmesh sub-shells and builds 1 clean skinned mesh."""

    def __init__(self):
        self.bm = bmesh.new()
        self.uv_layer = self.bm.loops.layers.uv.new("UVMap")
        # Each entry: (bmesh.types.BMVert, region_tag, part_meta)
        self.vert_tags = {}

    def _tag_verts(self, verts, tag: str, meta=None):
        for v in verts:
            self.vert_tags[v] = (tag, meta)

    def add_sphere(self, center, radii, segs=20, rings=14, tile="skin_plain", tag="head", meta=None,
                   rot_euler=None, uv_mode="box", uv_ref=None, deform_fn=None):
        cx, cy, cz = center
        rx, ry, rz = radii
        rot = Euler(rot_euler, "XYZ").to_matrix() if rot_euler else Matrix.Identity(3)
        cvec = Vector((cx, cy, cz))
        grid = []
        created = []
        # Bottom pole
        bp_loc = Vector((0.0, 0.0, -rz))
        bp_w = cvec + rot @ bp_loc
        if deform_fn:
            bp_w = deform_fn(bp_w)
        v_bot = self.bm.verts.new(bp_w)
        created.append(v_bot)

        for r in range(1, rings):
            phi = -0.5 * math.pi + math.pi * r / rings
            cp, sp = math.cos(phi), math.sin(phi)
            row = []
            for s in range(segs):
                th = 2.0 * math.pi * s / segs
                p_loc = Vector((rx * cp * math.cos(th), ry * cp * math.sin(th), rz * sp))
                p_w = cvec + rot @ p_loc
                if deform_fn:
                    p_w = deform_fn(p_w)
                v = self.bm.verts.new(p_w)
                row.append(v)
                created.append(v)
            grid.append(row)

        tp_loc = Vector((0.0, 0.0, rz))
        tp_w = cvec + rot @ tp_loc
        if deform_fn:
            tp_w = deform_fn(tp_w)
        v_top = self.bm.verts.new(tp_w)
        created.append(v_top)

        faces = []
        for s in range(segs):
            sn = (s + 1) % segs
            faces.append(self.bm.faces.new((v_bot, grid[0][sn], grid[0][s])))
        for r in range(len(grid) - 1):
            for s in range(segs):
                sn = (s + 1) % segs
                faces.append(self.bm.faces.new((grid[r][s], grid[r][sn], grid[r + 1][sn], grid[r + 1][s])))
        for s in range(segs):
            sn = (s + 1) % segs
            faces.append(self.bm.faces.new((grid[-1][s], grid[-1][sn], v_top)))

        self._assign_uvs(faces, tile, uv_mode, cvec, radii, uv_ref)
        for f in faces:
            f.smooth = True
        self._tag_verts(created, tag, meta)
        return created

    def add_loft(self, rings_spec, segs=20, tile="outer", tag="torso", meta=None,
                 uv_mode="cyl", cap_bottom=True, cap_top=True, deform_fn=None):
        """rings_spec: list of (center_vec3, rx, ry) ordered bottom -> top along Z (or arbitrary axis)."""
        rows = []
        created = []
        n_rings = len(rings_spec)
        for ri, spec in enumerate(rings_spec):
            if len(spec) == 3:
                c, rx, ry = spec
                rot = Matrix.Identity(3)
            else:
                c, rx, ry, rot = spec
            cvec = Vector(c)
            row = []
            for s in range(segs):
                th = 2.0 * math.pi * s / segs
                p = cvec + rot @ Vector((rx * math.cos(th), ry * math.sin(th), 0.0))
                if deform_fn:
                    p = deform_fn(p, ri, s)
                v = self.bm.verts.new(p)
                row.append(v)
                created.append(v)
            rows.append(row)

        faces = []
        for ri in range(n_rings - 1):
            v_lo = ri / float(max(1, n_rings - 1))
            v_hi = (ri + 1) / float(max(1, n_rings - 1))
            for s in range(segs):
                sn = (s + 1) % segs
                f = self.bm.faces.new((rows[ri][s], rows[ri][sn], rows[ri + 1][sn], rows[ri + 1][s]))
                faces.append(f)
                if uv_mode == "cyl_ring":
                    for loop, uu, vv in zip(f.loops, (s / segs, (s + 1) / segs, (s + 1) / segs, s / segs), (v_lo, v_lo, v_hi, v_hi)):
                        # Shift so -Y (th = 1.5*pi -> u=0.75) maps to u=0.5 (front center!)
                        u_shift = (uu - 0.25) % 1.0
                        loop[self.uv_layer].uv = map_uv(tile, u_shift, vv)

        if cap_bottom:
            cb = Vector(rings_spec[0][0])
            vc = self.bm.verts.new(cb)
            created.append(vc)
            for s in range(segs):
                sn = (s + 1) % segs
                f = self.bm.faces.new((vc, rows[0][sn], rows[0][s]))
                faces.append(f)
                if uv_mode == "cyl_ring":
                    for loop in f.loops:
                        loop[self.uv_layer].uv = map_uv(tile, 0.5, 0.02)
        if cap_top:
            ct = Vector(rings_spec[-1][0])
            vc = self.bm.verts.new(ct)
            created.append(vc)
            for s in range(segs):
                sn = (s + 1) % segs
                f = self.bm.faces.new((rows[-1][s], rows[-1][sn], vc))
                faces.append(f)
                if uv_mode == "cyl_ring":
                    for loop in f.loops:
                        loop[self.uv_layer].uv = map_uv(tile, 0.5, 0.98)

        if uv_mode != "cyl_ring":
            zs = [Vector(sp[0]).z for sp in rings_spec]
            c_mid = Vector((0.0, 0.0, 0.5 * (min(zs) + max(zs))))
            self._assign_uvs(faces, tile, uv_mode, c_mid, (0.2, 0.2, max(0.05, max(zs) - min(zs))), (min(zs), max(zs)))

        for f in faces:
            f.smooth = True
        self._tag_verts(created, tag, meta)
        return created

    def add_tube_along(self, pts_radii, segs=14, tile="skin_plain", tag="arm_l", meta=None,
                       cap_start=True, cap_end=True, oval_y=1.0):
        """pts_radii: list of (Vector, radius) along a smooth 3D curve."""
        n = len(pts_radii)
        rings_spec = []
        up_ref = Vector((0.0, 1.0, 0.0))
        for i, (pt, rad) in enumerate(pts_radii):
            p = Vector(pt)
            if i == 0:
                tang = (Vector(pts_radii[1][0]) - p).normalized()
            elif i == n - 1:
                tang = (p - Vector(pts_radii[i - 1][0])).normalized()
            else:
                tang = (Vector(pts_radii[i + 1][0]) - Vector(pts_radii[i - 1][0])).normalized()
            if abs(tang.dot(up_ref)) > 0.95:
                up_ref = Vector((1.0, 0.0, 0.0))
            side = tang.cross(up_ref).normalized()
            up = side.cross(tang).normalized()
            rot = Matrix((side, up, tang)).transposed()
            rings_spec.append((p, rad, rad * oval_y, rot))
        return self.add_loft(rings_spec, segs=segs, tile=tile, tag=tag, meta=meta,
                             uv_mode="cyl_ring", cap_bottom=cap_start, cap_top=cap_end)

    def add_torus(self, center, major_r, minor_r, maj_segs=20, min_segs=10, rot_euler=None,
                  tile="gold", tag="head", meta=None):
        cvec = Vector(center)
        rot = Euler(rot_euler, "XYZ").to_matrix() if rot_euler else Matrix.Identity(3)
        grid = []
        created = []
        for i in range(maj_segs):
            a = 2.0 * math.pi * i / maj_segs
            ca, sa = math.cos(a), math.sin(a)
            row = []
            for j in range(min_segs):
                b = 2.0 * math.pi * j / min_segs
                cb, sb = math.cos(b), math.sin(b)
                rr = major_r + minor_r * cb
                p = cvec + rot @ Vector((rr * ca, rr * sa, minor_r * sb))
                v = self.bm.verts.new(p)
                row.append(v)
                created.append(v)
            grid.append(row)
        faces = []
        for i in range(maj_segs):
            inxt = (i + 1) % maj_segs
            for j in range(min_segs):
                jnxt = (j + 1) % min_segs
                f = self.bm.faces.new((grid[i][j], grid[inxt][j], grid[inxt][jnxt], grid[i][jnxt]))
                f.smooth = True
                for loop in f.loops:
                    loop[self.uv_layer].uv = map_uv(tile, i / maj_segs, j / min_segs)
                faces.append(f)
        self._tag_verts(created, tag, meta)
        return created

    def add_star(self, center, outer_r, inner_r, depth, points=5, rot_euler=None, tile="gold", tag="head"):
        cvec = Vector(center)
        rot = Euler(rot_euler, "XYZ").to_matrix() if rot_euler else Matrix.Identity(3)
        n = points * 2
        ring_f = []
        ring_b = []
        created = []
        for i in range(n):
            a = 2.0 * math.pi * i / n + math.pi * 0.5
            r = outer_r if i % 2 == 0 else inner_r
            vf = self.bm.verts.new(cvec + rot @ Vector((r * math.cos(a), -depth * 0.5, r * math.sin(a))))
            vb = self.bm.verts.new(cvec + rot @ Vector((r * math.cos(a), depth * 0.5, r * math.sin(a))))
            ring_f.append(vf)
            ring_b.append(vb)
            created.extend((vf, vb))
        cf = self.bm.verts.new(cvec + rot @ Vector((0.0, -depth * 0.9, 0.0)))
        cb = self.bm.verts.new(cvec + rot @ Vector((0.0, depth * 0.9, 0.0)))
        created.extend((cf, cb))
        faces = []
        for i in range(n):
            inxt = (i + 1) % n
            faces.append(self.bm.faces.new((cf, ring_f[i], ring_f[inxt])))
            faces.append(self.bm.faces.new((cb, ring_b[inxt], ring_b[i])))
            faces.append(self.bm.faces.new((ring_f[i], ring_b[i], ring_b[inxt], ring_f[inxt])))
        for f in faces:
            f.smooth = True
            for loop in f.loops:
                loop[self.uv_layer].uv = map_uv(tile, 0.5, 0.5)
        self._tag_verts(created, tag, None)
        return created

    def _assign_uvs(self, faces, tile, uv_mode, cvec, radii, uv_ref):
        for f in faces:
            for loop in f.loops:
                co = loop.vert.co
                if uv_mode == "face_cyl":
                    ang = math.atan2(co.x - cvec.x, -(co.y - cvec.y))
                    u_loc = 0.5 + ang / (2.0 * math.pi)
                    v_loc = (co.z - 0.67) / 0.29
                elif uv_mode == "front_disc":
                    cx, cy, cz, rad = uv_ref
                    u_loc = 0.5 + (co.x - cx) / (rad * 1.55)
                    v_loc = 0.5 + (co.z - cz) / (rad * 1.55)
                elif uv_mode == "cyl":
                    z0, z1 = uv_ref if uv_ref else (cvec.z - radii[2], cvec.z + radii[2])
                    ang = math.atan2(co.x - cvec.x, -(co.y - cvec.y))
                    u_loc = 0.5 + ang / (2.0 * math.pi)
                    v_loc = (co.z - z0) / max(z1 - z0, 1e-4)
                elif uv_mode == "hair_cap":
                    ang = math.atan2(co.x - cvec.x, -(co.y - cvec.y))
                    u_loc = (ang / (2.0 * math.pi)) % 1.0
                    v_loc = (co.z - 0.72) / 0.28
                else:
                    u_loc = 0.5 + (co.x - cvec.x) / max(radii[0] * 2.2, 0.05)
                    v_loc = 0.5 + (co.z - cvec.z) / max(radii[2] * 2.2, 0.05)
                loop[self.uv_layer].uv = map_uv(tile, u_loc, v_loc)

    def normalize_height_to_1m(self):
        self.bm.verts.ensure_lookup_table()
        min_z = min(v.co.z for v in self.bm.verts)
        max_z = max(v.co.z for v in self.bm.verts)
        h = max_z - min_z
        if h <= 1e-4:
            return
        scale_z = 1.000 / h
        for v in self.bm.verts:
            v.co.z = (v.co.z - min_z) * scale_z

    def finalize(self, name: str):
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.verts.ensure_lookup_table()
        # Preserve index-ordered tag list before freeing bmesh
        tags_by_idx = [self.vert_tags.get(v, ("torso", None)) for v in self.bm.verts]
        me = bpy.data.meshes.new(name + "_Mesh")
        self.bm.to_mesh(me)
        self.bm.free()
        obj = bpy.data.objects.new(name, me)
        return obj, tags_by_idx


# ---------------------------------------------------------------------------
# Build Shared Base Anatomy + Character-Specific V2 Outfit/Headwear
# ---------------------------------------------------------------------------

def build_character_geometry(cid: str):
    b = CharMeshBuilder()

    # 1. HEAD (plump adorable 4-6yo Indonesian child head, center z=0.818)
    hc = (0.0, 0.0, 0.818)

    def sculpt_head(p: Vector) -> Vector:
        dx = p.x - hc[0]
        dy = p.y - hc[1]
        dz = p.z - hc[2]
        out = p.copy()
        # Slightly softer wider cheeks at front-lower face
        if dy < 0.0:
            fw = min(1.0, -dy / 0.14)
            cheek_l = math.exp(-((dx + 0.088) / 0.052) ** 2 - ((dz + 0.036) / 0.044) ** 2)
            cheek_r = math.exp(-((dx - 0.088) / 0.052) ** 2 - ((dz + 0.036) / 0.044) ** 2)
            bump = (cheek_l + cheek_r) * fw * 0.015
            out.x += math.copysign(bump * 0.7, dx) if abs(dx) > 0.001 else 0.0
            out.y -= bump * 0.8
            # Gentle rounded chin tuck
            if dz < -0.075:
                t = (-dz - 0.075) / 0.065
                out.x *= (1.0 - min(0.22, t * 0.22))
                out.y *= (1.0 - min(0.10, t * 0.10))
            # Subtle eye-socket recess so big glossy eyes nestle warmly
            for sx in (-0.056, 0.056):
                es = math.exp(-((dx - sx) / 0.038) ** 2 - ((dz - 0.006) / 0.034) ** 2)
                out.y += es * fw * 0.010
        return out

    b.add_sphere(hc, (0.144, 0.140, 0.138), segs=26, rings=18, tile="skin", tag="head_skin",
                 uv_mode="face_cyl", deform_fn=sculpt_head)

    # Cute rounded button nose
    b.add_sphere((0.0, -0.145, 0.793), (0.017, 0.016, 0.013), segs=12, rings=8, tile="skin_plain", tag="head")

    # Cute rounded ears (skipped for IG3 since bergo hijab covers ears cleanly!)
    if cid != "CHAR_MC_GIRL_02":
        for side, sx in (("l", -0.140), ("r", 0.140)):
            b.add_sphere((sx, 0.002, 0.806), (0.022, 0.020, 0.028), segs=10, rings=8,
                         tile="skin_plain", tag="head", rot_euler=(0.0, -0.15 if sx < 0 else 0.15, 0.0))

    # 2. BIG BRIGHT-EYED EXPRESSIVE EYES + TUCKED EYELIDS + SCULPTED BROWS
    for side, sx in (("l", -0.056), ("r", 0.056)):
        ec = (sx, -0.106, 0.822)
        er = 0.039
        b.add_sphere(ec, (er, er * 0.88, er * 1.04), segs=14, rings=10, tile="eye",
                     tag="eye_" + side, uv_mode="front_disc", uv_ref=(sx, -0.106, 0.822, er * 0.94))
        # Subtle crisp dark upper-lash rim framing the bright eye
        lash_pts = [
            (Vector((sx - 0.034, -0.126, 0.840)), 0.0040),
            (Vector((sx, -0.139, 0.858)), 0.0052),
            (Vector((sx + 0.034, -0.126, 0.840)), 0.0040),
        ]
        b.add_tube_along(lash_pts, segs=6, tile="brow", tag="lid_up_" + side, meta=ec)
        # Upper eyelid shell parked HIGH & neatly tucked behind brow until eyeBlink drops it down!
        b.add_sphere((sx, -0.098, 0.862), (er * 1.00, er * 0.90, er * 0.28), segs=12, rings=5,
                     tile="eyelid", tag="lid_up_" + side, meta=ec, rot_euler=(-0.22, 0.0, 0.0))
        # Lower eyelid shell tucked smoothly inside cheek (zero puffy eye-bags!) — rises on eyeSquintHappy
        b.add_sphere((sx, -0.095, 0.793), (er * 0.98, er * 0.86, er * 0.24), segs=10, rings=4,
                     tile="eyelid", tag="lid_lo_" + side, meta=ec, rot_euler=(0.18, 0.0, 0.0))
        # Sculpted softly arched 3D eyebrow (clearly visible below hairline!)
        sgn = -1.0 if sx < 0 else 1.0
        brow_pts = [
            (Vector((sx - sgn * 0.026, -0.126, 0.872)), 0.0062),
            (Vector((sx, -0.136, 0.880)), 0.0074),
            (Vector((sx + sgn * 0.027, -0.121, 0.871)), 0.0056),
        ]
        b.add_tube_along(brow_pts, segs=6, tile="brow", tag="brow_" + side, meta=sx)

    # 3. CUTE SCULPTED 3D MOUTH (warm happy toddler smile + tucked inner mouth cavity)
    up_lip = [
        (Vector((-0.034, -0.121, 0.765)), 0.0034),
        (Vector((-0.017, -0.132, 0.757)), 0.0040),
        (Vector((0.000, -0.136, 0.755)), 0.0042),
        (Vector((0.017, -0.132, 0.757)), 0.0040),
        (Vector((0.034, -0.121, 0.765)), 0.0034),
    ]
    lo_lip = [
        (Vector((-0.028, -0.122, 0.761)), 0.0028),
        (Vector((-0.014, -0.131, 0.753)), 0.0036),
        (Vector((0.000, -0.134, 0.751)), 0.0038),
        (Vector((0.014, -0.131, 0.753)), 0.0036),
        (Vector((0.028, -0.122, 0.761)), 0.0028),
    ]
    b.add_tube_along(up_lip, segs=6, tile="lip", tag="mouth_up")
    b.add_tube_along(lo_lip, segs=6, tile="lip", tag="mouth_lo")
    # Recessed inner mouth cavity (tucked inside face so it never pokes out in side profile!)
    b.add_sphere((0.0, -0.118, 0.755), (0.020, 0.007, 0.007), segs=10, rings=5, tile="mouth_in", tag="mouth_in")

    # 4. NECK
    b.add_loft([
        ((0.0, 0.0, 0.642), 0.048, 0.045),
        ((0.0, 0.0, 0.680), 0.043, 0.041),
        ((0.0, 0.0, 0.720), 0.046, 0.044),
    ], segs=14, tile="skin_plain", tag="neck")

    # 5. TORSO & CHARACTER-SPECIFIC UPPER OUTFIT (z = 0.36..0.66)
    torso_rings = [
        ((0.0, 0.0, 0.365), 0.112, 0.088),
        ((0.0, 0.0, 0.420), 0.118, 0.094),
        ((0.0, 0.0, 0.495), 0.122, 0.098),
        ((0.0, 0.0, 0.575), 0.124, 0.094),
        ((0.0, 0.0, 0.635), 0.112, 0.082),
        ((0.0, 0.0, 0.658), 0.068, 0.056),
    ]
    if cid == "CHAR_MC_BOY_01":  # IB1: striped shirt + open blue puffer vest
        b.add_loft(torso_rings, segs=18, tile="shirt", tag="torso", uv_mode="cyl_ring")
        vest_rings = [
            ((0.0, 0.006, 0.388), 0.126, 0.104),
            ((0.0, 0.005, 0.450), 0.136, 0.112),
            ((0.0, 0.004, 0.525), 0.140, 0.114),
            ((0.0, 0.003, 0.598), 0.136, 0.106),
            ((0.0, 0.002, 0.648), 0.116, 0.088),
            ((0.0, 0.002, 0.672), 0.072, 0.062),
        ]
        # Pinched slight inward indent at front center so vest opens gracefully around striped tee
        def vest_open(p: Vector, ri: int, s: int) -> Vector:
            out = p.copy()
            if out.y < -0.055 and abs(out.x) < 0.038:
                out.y = -0.072
            return out
        b.add_loft(vest_rings, segs=22, tile="outer", tag="torso", uv_mode="cyl_ring", deform_fn=vest_open)
        # Cute standing collar puffs
        b.add_torus((0.0, 0.004, 0.664), 0.066, 0.018, maj_segs=18, min_segs=8, tile="outer", tag="torso")
    elif cid == "CHAR_MC_BOY_02":  # IB3: meadow green koko shirt (slightly longer hem)
        koko_rings = [
            ((0.0, 0.0, 0.345), 0.132, 0.104),
            ((0.0, 0.0, 0.415), 0.130, 0.102),
            ((0.0, 0.0, 0.505), 0.130, 0.102),
            ((0.0, 0.0, 0.590), 0.128, 0.096),
            ((0.0, 0.0, 0.642), 0.114, 0.084),
            ((0.0, 0.0, 0.662), 0.068, 0.056),
        ]
        b.add_loft(koko_rings, segs=22, tile="outer", tag="torso", uv_mode="cyl_ring")
        # Crisp mandarin collar
        b.add_torus((0.0, 0.0, 0.664), 0.056, 0.014, maj_segs=18, min_segs=8, tile="outer", tag="torso")
    elif cid == "CHAR_MC_GIRL_01":  # IG1: cream inner tee + coral-berry cropped jacket
        b.add_loft(torso_rings, segs=18, tile="shirt", tag="torso", uv_mode="cyl_ring")
        jack_rings = [
            ((0.0, 0.006, 0.418), 0.130, 0.104),
            ((0.0, 0.005, 0.495), 0.132, 0.106),
            ((0.0, 0.004, 0.585), 0.130, 0.100),
            ((0.0, 0.003, 0.644), 0.114, 0.086),
            ((0.0, 0.002, 0.668), 0.068, 0.058),
        ]
        def jack_open(p: Vector, ri: int, s: int) -> Vector:
            out = p.copy()
            if out.y < -0.050 and abs(out.x) < 0.044:
                out.y = -0.070
            return out
        b.add_loft(jack_rings, segs=22, tile="outer", tag="torso", uv_mode="cyl_ring", deform_fn=jack_open)
        b.add_torus((0.0, 0.004, 0.662), 0.064, 0.016, maj_segs=18, min_segs=8, tile="outer", tag="torso")
    else:  # CHAR_MC_GIRL_02 (IG3): flared modest long-sleeve teal tunic
        tunic_rings = [
            ((0.0, 0.0, 0.290), 0.148, 0.118),
            ((0.0, 0.0, 0.365), 0.138, 0.110),
            ((0.0, 0.0, 0.460), 0.132, 0.104),
            ((0.0, 0.0, 0.565), 0.128, 0.098),
            ((0.0, 0.0, 0.638), 0.114, 0.084),
            ((0.0, 0.0, 0.662), 0.068, 0.056),
        ]
        b.add_loft(tunic_rings, segs=22, tile="outer", tag="torso", uv_mode="cyl_ring")

    # 6. ARMS, SLEEVES, HANDS & 3 PLUMP FINGERS (seamless shoulder + wrist overlap!)
    sleeve_tile = {"CHAR_MC_BOY_01": "shirt", "CHAR_MC_BOY_02": "shirt", "CHAR_MC_GIRL_01": "outer", "CHAR_MC_GIRL_02": "shoe_accent"}[cid]
    long_sleeve = (cid == "CHAR_MC_GIRL_02")
    for side, sgn in (("l", -1.0), ("r", 1.0)):
        p_sh = Vector((sgn * 0.095, 0.0, 0.625))
        p_ua = Vector((sgn * 0.172, 0.0, 0.592))
        p_el = Vector((sgn * 0.230, 0.0, 0.560))
        p_fa = Vector((sgn * 0.285, 0.0, 0.525))
        p_wr = Vector((sgn * 0.336, 0.0, 0.490))
        p_hd = Vector((sgn * 0.366, 0.0, 0.472))
        # Seamless rounded shoulder cap merging sleeve cleanly into torso
        b.add_sphere(p_sh, (0.052, 0.050, 0.050), segs=10, rings=6, tile=sleeve_tile, tag="arm_" + side)
        # Sleeve
        if long_sleeve:
            b.add_tube_along([(p_sh, 0.050), (p_ua, 0.046), (p_el, 0.042), (p_fa, 0.038), (p_wr, 0.034)],
                             segs=12, tile=sleeve_tile, tag="arm_" + side)
            # Cute sleeve cuff + overlapping wrist skin bridge
            b.add_sphere(p_wr, (0.037, 0.037, 0.037), segs=10, rings=6, tile=sleeve_tile, tag="arm_" + side)
            b.add_sphere(p_wr + (p_hd - p_wr) * 0.35, (0.028, 0.026, 0.026), segs=10, rings=6, tile="skin_plain", tag="hand_" + side)
        else:
            b.add_tube_along([(p_sh, 0.052), (p_ua, 0.050), (p_el, 0.048)],
                             segs=12, tile=sleeve_tile, tag="arm_" + side)
            if cid == "CHAR_MC_GIRL_01":
                b.add_sphere(p_el, (0.052, 0.052, 0.034), segs=10, rings=6, tile=sleeve_tile, tag="arm_" + side,
                             rot_euler=(0.0, sgn * 0.55, 0.0))
            b.add_tube_along([(p_el, 0.037), (p_fa, 0.033), (p_wr, 0.029), (p_hd, 0.026)],
                             segs=12, tile="skin_plain", tag="arm_" + side)
        # Cute plump rounded palm (overlapping forearm end — zero wrist slit!)
        b.add_sphere(p_hd, (0.036, 0.026, 0.032), segs=10, rings=8, tile="skin_plain",
                     tag="hand_" + side, rot_euler=(0.0, sgn * 0.45, 0.0))
        # 3 soft plump stylized fingers matching contract bones (Thumb, Index, MidRing)
        th_p = [Vector((sgn * 0.352, -0.022, 0.478)), Vector((sgn * 0.374, -0.038, 0.468)), Vector((sgn * 0.390, -0.048, 0.460))]
        ix_p = [Vector((sgn * 0.382, -0.015, 0.468)), Vector((sgn * 0.410, -0.015, 0.458)), Vector((sgn * 0.430, -0.015, 0.450))]
        mr_p = [Vector((sgn * 0.382, 0.010, 0.460)), Vector((sgn * 0.410, 0.010, 0.450)), Vector((sgn * 0.430, 0.010, 0.440))]
        b.add_tube_along([(p, 0.012 - i * 0.002) for i, p in enumerate(th_p)], segs=6, tile="skin_plain", tag="thumb_" + side)
        b.add_tube_along([(p, 0.012 - i * 0.002) for i, p in enumerate(ix_p)], segs=6, tile="skin_plain", tag="index_" + side)
        b.add_tube_along([(p, 0.014 - i * 0.002) for i, p in enumerate(mr_p)], segs=6, tile="skin_plain", tag="midring_" + side)

    # 7. PELVIS, LEGS & CHUNKY SHOES (resting cleanly on z = 0.000)
    b.add_sphere((0.0, 0.0, 0.375), (0.118, 0.092, 0.068), segs=18, rings=10, tile="pants", tag="hips")
    for side, sgn in (("l", -1.0), ("r", 1.0)):
        lx = sgn * 0.076
        if cid == "CHAR_MC_GIRL_01":  # Teal cargo shorts + charcoal leggings
            b.add_loft([
                ((lx, 0.0, 0.215), 0.058, 0.056),
                ((lx, 0.0, 0.285), 0.060, 0.058),
                ((lx, 0.0, 0.385), 0.062, 0.060),
            ], segs=14, tile="pants", tag="leg_" + side, uv_mode="cyl_ring")
            b.add_loft([
                ((lx, 0.0, 0.065), 0.040, 0.039),
                ((lx, 0.0, 0.145), 0.043, 0.042),
                ((lx, 0.0, 0.220), 0.046, 0.045),
            ], segs=14, tile="pants2", tag="leg_" + side, uv_mode="cyl_ring")
        else:
            b.add_loft([
                ((lx, 0.0, 0.072), 0.044, 0.044),
                ((lx, 0.0, 0.105), 0.056, 0.056),
                ((lx, 0.0, 0.215), 0.060, 0.058),
                ((lx, 0.0, 0.315), 0.062, 0.060),
                ((lx, 0.0, 0.385), 0.064, 0.062),
            ], segs=14, tile="pants", tag="leg_" + side, uv_mode="cyl_ring")
            # Ribbed jogger cuff
            b.add_torus((lx, 0.0, 0.088), 0.046, 0.013, maj_segs=14, min_segs=6, tile="pants2", tag="leg_" + side)

        # Chunky adorable shoe / boot with flat thick sole on z = 0.000
        def shoe_deform(p: Vector) -> Vector:
            out = p.copy()
            if out.z < 0.010:
                out.z = 0.000  # crisp flat grounded sole
            return out
        # Sole
        b.add_sphere((lx, -0.042, 0.014), (0.054, 0.088, 0.016), segs=12, rings=6,
                     tile="shoe_accent", tag="foot_" + side, deform_fn=shoe_deform)
        # Upper
        up_h = 0.048 if cid == "CHAR_MC_BOY_01" else 0.036
        b.add_sphere((lx, -0.038, 0.022 + up_h * 0.55), (0.050, 0.082, up_h), segs=14, rings=8,
                     tile="shoe", tag="foot_" + side)
        # Toe cap accent / tongue
        b.add_sphere((lx, -0.095, 0.032), (0.040, 0.034, 0.022), segs=12, rings=6,
                     tile="shoe_accent", tag="foot_" + side)

    # 8. SIGNATURE V2 HAIR, HEADWEAR & ACCESSORIES
    def add_crossbody_satchel(with_compass=True):
        # Closed diagonal leather strap hugging torso seamlessly over right shoulder (+X) to left hip (-X)
        strap_pts = [
            Vector((0.074, 0.006, 0.654)),
            Vector((0.080, -0.068, 0.635)),
            Vector((0.032, -0.106, 0.558)),
            Vector((-0.028, -0.112, 0.474)),
            Vector((-0.098, -0.092, 0.402)),
            Vector((-0.146, -0.018, 0.365)),
            Vector((-0.102, 0.088, 0.415)),
            Vector((-0.012, 0.112, 0.512)),
            Vector((0.068, 0.080, 0.628)),
            Vector((0.074, 0.006, 0.654)),
        ]
        b.add_tube_along([(p, 0.012) for p in strap_pts], segs=6, tile="leather", tag="torso")
        # Rounded leather satchel pouch on left hip (-X)
        b.add_sphere((-0.155, -0.012, 0.352), (0.038, 0.058, 0.062), segs=14, rings=10, tile="leather", tag="hips")
        b.add_sphere((-0.168, -0.012, 0.372), (0.028, 0.054, 0.036), segs=12, rings=8, tile="leather", tag="hips")
        if with_compass:
            b.add_sphere((-0.190, -0.014, 0.358), (0.012, 0.026, 0.026), segs=12, rings=8, tile="gold", tag="hips")
            b.add_sphere((-0.198, -0.014, 0.358), (0.008, 0.019, 0.019), segs=12, rings=6, tile="dial", tag="hips")
        else:
            b.add_sphere((-0.190, -0.012, 0.358), (0.010, 0.020, 0.014), segs=10, rings=6, tile="gold", tag="hips")

    if cid == "CHAR_MC_BOY_01":  # IB1 — Daru: tousled hair + aviator goggles + hip compass
        def hair_cap_df(p: Vector) -> Vector:
            out = p.copy()
            # Keep forehead open above arched eyebrows (z=0.880)
            if out.y < -0.020 and out.z < 0.900 - abs(out.x) * 0.25:
                out.y += 0.028
                out.z = max(out.z, 0.896 - abs(out.x) * 0.28)
            return out
        b.add_sphere((0.0, 0.010, 0.862), (0.156, 0.154, 0.132), segs=18, rings=12,
                     tile="hair", tag="head", uv_mode="hair_cap", deform_fn=hair_cap_df)
        # Soft rounded layered crown hair volume (no boxy nubs!)
        tufts = [
            ((-0.048, -0.098, 0.916), (-0.062, -0.128, 0.896), 0.030),
            ((0.000, -0.108, 0.922), (-0.006, -0.134, 0.898), 0.034),
            ((0.048, -0.098, 0.916), (0.062, -0.128, 0.896), 0.030),
            ((-0.072, 0.008, 0.952), (-0.092, -0.002, 0.986), 0.042),
            ((0.004, 0.012, 0.958), (0.010, 0.000, 0.996), 0.048),
            ((0.074, 0.008, 0.950), (0.094, 0.000, 0.984), 0.040),
        ]
        for p0, p1, r0 in tufts:
            pm = (Vector(p0) + Vector(p1)) * 0.5 + Vector((0.0, 0.0, 0.010))
            b.add_tube_along([(p0, r0), (pm, r0 * 0.78), (p1, r0 * 0.36)], segs=6, tile="hair", tag="head")

        # Snug wrap-around leather aviator goggle strap (100% Head weight)
        b.add_torus((0.0, 0.008, 0.904), 0.148, 0.015, maj_segs=20, min_segs=6,
                    rot_euler=(0.18, 0.0, 0.0), tile="leather", tag="head")
        # Thick dual-ring brass goggles + domed glossy teal lenses (high visibility at 48px!)
        for sx in (-0.064, 0.064):
            yaw = 0.28 if sx > 0 else -0.28
            gc = (sx, -0.146, 0.922)
            b.add_torus(gc, 0.046, 0.015, maj_segs=14, min_segs=6,
                        rot_euler=(1.32, 0.0, yaw), tile="gold", tag="head")
            b.add_sphere((sx, -0.150, 0.922), (0.040, 0.018, 0.038), segs=12, rings=8,
                         rot_euler=(0.0, 0.0, yaw), tile="headwear", tag="head")
        # Center bridge piece
        b.add_sphere((0.0, -0.156, 0.924), (0.022, 0.014, 0.016), segs=10, rings=6, tile="leather", tag="head")
        # Hanging brass compass on right hip (+X)
        b.add_sphere((0.148, -0.028, 0.345), (0.024, 0.036, 0.036), segs=14, rings=8, tile="gold", tag="hips")
        b.add_sphere((0.154, -0.036, 0.345), (0.018, 0.026, 0.026), segs=12, rings=6, tile="dial", tag="hips")

    elif cid == "CHAR_MC_BOY_02":  # IB3 — Danis: neat hair + rounded navy peci + star pin + satchel
        def hair_back(p: Vector) -> Vector:
            out = p.copy()
            if out.y < -0.020 and out.z < 0.898 - abs(out.x) * 0.24:
                out.y += 0.026
                out.z = max(out.z, 0.896 - abs(out.x) * 0.24)
            return out
        b.add_sphere((0.0, 0.010, 0.854), (0.152, 0.148, 0.118), segs=20, rings=12,
                     tile="hair", tag="head", uv_mode="hair_cap", deform_fn=hair_back)
        # Smooth flat sweeping bangs tucked cleanly inside peci rim (above eyebrows!)
        for bx, tx in ((-0.068, -0.088), (-0.012, -0.038), (0.048, 0.022)):
            b.add_sphere((0.5 * (bx + tx), -0.116, 0.898), (0.038, 0.018, 0.018), segs=8, rings=6,
                         tile="hair", tag="head", rot_euler=(0.0, 0.0, -0.25 if bx < 0 else 0.25))
        # Rounded friendly navy peci/kopiah (crown at z=1.000)
        peci_rot = Euler((0.12, 0.0, 0.0), "XYZ").to_matrix()
        b.add_loft([
            ((0.0, 0.004, 0.892), 0.156, 0.158, peci_rot),
            ((0.0, 0.008, 0.938), 0.154, 0.156, peci_rot),
            ((0.0, 0.012, 0.978), 0.138, 0.140, peci_rot),
            ((0.0, 0.014, 0.996), 0.092, 0.096, peci_rot),
            ((0.0, 0.015, 1.000), 0.042, 0.044, peci_rot),
        ], segs=24, tile="headwear", tag="head", uv_mode="cyl_ring")
        # Golden 8-point compass star pin on left temple (-X in Blender = character's left!)
        b.add_star((-0.108, -0.118, 0.942), 0.030, 0.014, 0.014, points=8,
                   rot_euler=(0.12, 0.0, -0.72), tile="gold", tag="head")
        add_crossbody_satchel(with_compass=False)

    elif cid == "CHAR_MC_GIRL_01":  # IG1 — Kinasih: single ponytail + yellow polka-dot bow + satchel
        def hair_ig1(p: Vector) -> Vector:
            out = p.copy()
            if out.y < -0.020 and out.z < 0.900 - abs(out.x) * 0.26:
                out.y += 0.026
                out.z = max(out.z, 0.896 - abs(out.x) * 0.26)
            return out
        b.add_sphere((0.0, 0.010, 0.858), (0.154, 0.152, 0.124), segs=20, rings=12,
                     tile="hair", tag="head", uv_mode="hair_cap", deform_fn=hair_ig1)
        # Smooth side-swept soft bangs above eyebrows
        for bx, by, bz, rx in ((-0.072, -0.114, 0.902, 0.048), (0.000, -0.120, 0.908, 0.052), (0.072, -0.114, 0.902, 0.048)):
            b.add_sphere((bx, by, bz), (rx, 0.022, 0.022), segs=10, rings=6, tile="hair", tag="head")
        # SINGLE high lush flowing ponytail with silky smooth 9-point S-curve!
        pony_pts = [
            (Vector((0.0, 0.102, 0.938)), 0.036),
            (Vector((0.0, 0.145, 0.954)), 0.054),
            (Vector((0.0, 0.188, 0.950)), 0.066),
            (Vector((0.0, 0.222, 0.922)), 0.072),
            (Vector((0.0, 0.238, 0.878)), 0.072),
            (Vector((0.0, 0.236, 0.828)), 0.064),
            (Vector((0.0, 0.226, 0.780)), 0.052),
            (Vector((0.0, 0.228, 0.736)), 0.036),
            (Vector((0.0, 0.242, 0.700)), 0.016),
        ]
        b.add_tube_along(pony_pts, segs=12, tile="hair", tag="ponytail", oval_y=0.92)
        # Puffy mustard-yellow polka-dot butterfly bow + knot (top at z=1.000)
        b.add_sphere((0.0, 0.088, 0.962), (0.028, 0.026, 0.028), segs=12, rings=8, tile="headwear", tag="head")
        for sx in (-0.068, 0.068):
            b.add_sphere((sx, 0.078, 0.974), (0.056, 0.032, 0.042), segs=14, rings=10,
                         rot_euler=(0.22, -0.35 if sx < 0 else 0.35, -0.18 if sx < 0 else 0.18),
                         tile="headwear", tag="head")
        add_crossbody_satchel(with_compass=True)

    else:  # CHAR_MC_GIRL_02 (IG3 — Shafia): mustard instant bergo hijab + cream inner + star pin + satchel
        # Soft cream inner band peaking neatly around forehead
        def inner_band(p: Vector) -> Vector:
            out = p.copy()
            if out.y < -0.055 and out.z < 0.885 and abs(out.x) < 0.105:
                out.y += 0.030
            return out
        b.add_sphere((0.0, 0.004, 0.835), (0.153, 0.148, 0.144), segs=22, rings=14,
                     tile="shirt", tag="head", deform_fn=inner_band)
        # Full sculpted rounded mustard-yellow bergo hood (wraps crown, ears, back & chin cleanly!)
        def bergo_hood(p: Vector) -> Vector:
            out = p.copy()
            if out.y < -0.025:
                # Carve clean oval face opening centered at (0, -0.14, 0.810)
                ex = out.x / 0.118
                ez = (out.z - 0.808) / 0.106
                ed = math.sqrt(ex * ex + ez * ez)
                if ed < 1.0:
                    # Tuck opening edge gently around the cheek/forehead/chin perimeter
                    ang = math.atan2(ez, ex)
                    out.x = math.cos(ang) * 0.118 * (0.96 + 0.04 * ed)
                    out.z = 0.808 + math.sin(ang) * 0.106 * (0.96 + 0.04 * ed)
                    out.y = max(out.y, -0.102)
            return out
        b.add_sphere((0.0, 0.012, 0.838), (0.168, 0.166, 0.162), segs=24, rings=18,
                     tile="headwear", tag="head", uv_mode="cyl", deform_fn=bergo_hood)
        # Soft flared tucked shoulder drape/shawl covering neck, collarbone & upper chest/back
        drape_rings = [
            ((0.0, 0.008, 0.562), 0.148, 0.132),
            ((0.0, 0.006, 0.608), 0.156, 0.136),
            ((0.0, 0.004, 0.658), 0.142, 0.126),
            ((0.0, 0.002, 0.706), 0.112, 0.108),
        ]
        b.add_loft(drape_rings, segs=22, tile="headwear", tag="bergo_drape", uv_mode="cyl_ring")
        # Cute golden 5-point star pin on left temple (-X)
        b.add_star((-0.146, -0.072, 0.878), 0.026, 0.012, 0.012, points=5,
                   rot_euler=(0.0, 0.0, -1.05), tile="gold", tag="head")
        add_crossbody_satchel(with_compass=True)

    b.normalize_height_to_1m()
    return b.finalize(f"SK_{cid}_LOD0")


# ---------------------------------------------------------------------------
# Armature (37 core + 0/2 secondary), Smooth Skinning, 18 Blendshapes, LODs
# ---------------------------------------------------------------------------

def build_armature(contract: dict, cid: str):
    arm_data = bpy.data.armatures.new("Armature_SharedRig")
    arm_obj = bpy.data.objects.new("Armature_SharedRig", arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    eb_map = {}
    for b in contract["bone_budget"]["core_deform_bones"]:
        eb = arm_data.edit_bones.new(b["name"])
        eb.head = unity_to_blender(b["head"])
        tail = unity_to_blender(b["tail"])
        if (tail - eb.head).length < 0.005:
            tail = eb.head + Vector((0.0, 0.0, 0.03))
        eb.tail = tail
        eb.use_deform = True
        eb_map[b["name"]] = eb
    for b in contract["bone_budget"]["core_deform_bones"]:
        if b["parent"]:
            eb_map[b["name"]].parent = eb_map[b["parent"]]

    # Optional secondary bones from contract (2 for IG1 ponytail, 2 for IG3 bergo drape)
    sec_coords = {
        "Hair_Ponytail_01": (Vector((0.0, 0.115, 0.935)), Vector((0.0, 0.225, 0.870))),
        "Hair_Ponytail_02": (Vector((0.0, 0.225, 0.870)), Vector((0.0, 0.240, 0.720))),
        "Bergo_Drape_L":    (Vector((-0.095, -0.015, 0.650)), Vector((-0.140, 0.000, 0.565))),
        "Bergo_Drape_R":    (Vector((0.095, -0.015, 0.650)), Vector((0.140, 0.000, 0.565))),
    }
    sec_list = contract["bone_budget"]["optional_secondary_bones"].get(cid, [])
    for sb in sec_list:
        h, t = sec_coords[sb["name"]]
        eb = arm_data.edit_bones.new(sb["name"])
        eb.head = h
        eb.tail = t
        eb.use_deform = True
        eb_map[sb["name"]] = eb
    for sb in sec_list:
        if sb["parent"] in eb_map:
            eb_map[sb["name"]].parent = eb_map[sb["parent"]]

    bpy.ops.object.mode_set(mode="OBJECT")
    return arm_obj


def assign_semantic_weights(mesh_obj, arm_obj, tags_by_idx, cid: str):
    mesh_obj.parent = arm_obj
    mod = mesh_obj.modifiers.new("Armature", "ARMATURE")
    mod.object = arm_obj

    deform_names = [b.name for b in arm_obj.data.bones if b.use_deform]
    vg = {name: mesh_obj.vertex_groups.new(name=name) for name in deform_names}
    bound_counts = {name: 0 for name in deform_names}

    def set_w(vi: int, pairs):
        # Clamp to max 4 weights, normalize strictly to 1.0
        clean = [(bn, float(w)) for bn, w in pairs if bn in vg and w > 0.0005]
        if not clean:
            clean = [("Spine", 1.0)]
        clean.sort(key=lambda x: -x[1])
        clean = clean[:4]
        tot = sum(w for _, w in clean)
        for bn, w in clean:
            vg[bn].add([vi], w / tot, "REPLACE")
            bound_counts[bn] += 1

    verts = mesh_obj.data.vertices
    for vi, v in enumerate(verts):
        co = v.co
        tag, _ = tags_by_idx[vi]
        ax = abs(co.x)

        if tag in ("head", "head_skin", "lid_up_l", "lid_up_r", "lid_lo_l", "lid_lo_r", "brow_l", "brow_r", "mouth_up"):
            if co.z < 0.725 and tag == "head_skin":
                t = max(0.0, min(1.0, (0.725 - co.z) / 0.035))
                set_w(vi, [("Head", 1.0 - t * 0.45), ("Neck", t * 0.45)])
            else:
                set_w(vi, [("Head", 1.0)])
        elif tag == "eye_l":
            set_w(vi, [("Eye_L", 1.0)])
        elif tag == "eye_r":
            set_w(vi, [("Eye_R", 1.0)])
        elif tag in ("mouth_lo", "mouth_in"):
            set_w(vi, [("Jaw", 0.85), ("Head", 0.15)])
        elif tag == "neck":
            t = max(0.0, min(1.0, (co.z - 0.65) / 0.07))
            set_w(vi, [("Chest", (1.0 - t) * 0.6), ("Neck", 0.4 + 0.4 * (1.0 - abs(t - 0.5) * 2)), ("Head", t * 0.5)])
        elif tag == "ponytail":
            if co.z > 0.88:
                t = max(0.0, min(1.0, (0.94 - co.z) / 0.08))
                set_w(vi, [("Head", 1.0 - t), ("Hair_Ponytail_01", t)])
            else:
                t = max(0.0, min(1.0, (0.88 - co.z) / 0.15))
                set_w(vi, [("Hair_Ponytail_01", 1.0 - t), ("Hair_Ponytail_02", t)])
        elif tag == "bergo_drape":
            t_up = max(0.0, min(1.0, (co.z - 0.61) / 0.09))
            drape_b = "Bergo_Drape_L" if co.x < 0.0 else "Bergo_Drape_R"
            side_w = max(0.0, min(0.55, (ax - 0.04) / 0.12))
            set_w(vi, [("Neck", t_up * 0.55), ("Chest", (1.0 - t_up) * (0.75 - side_w)), (drape_b, (1.0 - t_up) * side_w + 0.15)])
        elif tag == "hips":
            set_w(vi, [("Hips", 1.0)])
        elif tag == "torso":
            if co.z < 0.45:
                t = max(0.0, min(1.0, (co.z - 0.36) / 0.09))
                set_w(vi, [("Hips", 1.0 - t), ("Spine", t)])
            elif co.z < 0.56:
                t = max(0.0, min(1.0, (co.z - 0.45) / 0.11))
                set_w(vi, [("Spine", 1.0 - t), ("Chest", t)])
            else:
                sh_b = "Shoulder_L" if co.x < 0.0 else "Shoulder_R"
                sw = max(0.0, min(0.45, (ax - 0.085) / 0.055))
                set_w(vi, [("Chest", 1.0 - sw), (sh_b, sw)])
        elif tag in ("arm_l", "arm_r"):
            S = "L" if tag.endswith("l") else "R"
            if ax < 0.135:
                set_w(vi, [("Shoulder_" + S, 0.75), ("UpperArm_" + S, 0.25)])
            elif ax < 0.230:
                t = (ax - 0.135) / 0.095
                set_w(vi, [("UpperArm_" + S, 1.0 - t * 0.35), ("LowerArm_" + S, t * 0.35)])
            elif ax < 0.320:
                t = (ax - 0.230) / 0.090
                set_w(vi, [("UpperArm_" + S, (1.0 - t) * 0.3), ("LowerArm_" + S, 0.7 + t * 0.3)])
            else:
                set_w(vi, [("LowerArm_" + S, 0.35), ("Hand_" + S, 0.65)])
        elif tag in ("hand_l", "hand_r"):
            S = "L" if tag.endswith("l") else "R"
            set_w(vi, [("Hand_" + S, 1.0)])
        elif tag in ("thumb_l", "thumb_r", "index_l", "index_r", "midring_l", "midring_r"):
            S = "L" if tag.endswith("l") else "R"
            pfx = "Thumb" if tag.startswith("thumb") else ("Index" if tag.startswith("index") else "MidRing")
            split = 0.372 if pfx == "Thumb" else 0.408
            if ax < split:
                set_w(vi, [(f"{pfx}_01_{S}", 1.0)])
            else:
                set_w(vi, [(f"{pfx}_02_{S}", 1.0)])
        elif tag in ("leg_l", "leg_r"):
            S = "L" if tag.endswith("l") else "R"
            if co.z > 0.24:
                t = max(0.0, min(1.0, (co.z - 0.35) / 0.05))
                set_w(vi, [("UpperLeg_" + S, 1.0 - t * 0.25), ("Hips", t * 0.25)])
            elif co.z > 0.18:
                t = (0.24 - co.z) / 0.06
                set_w(vi, [("UpperLeg_" + S, 1.0 - t), ("LowerLeg_" + S, t)])
            else:
                set_w(vi, [("LowerLeg_" + S, 1.0)])
        elif tag in ("foot_l", "foot_r"):
            S = "L" if tag.endswith("l") else "R"
            if co.y < -0.075:
                set_w(vi, [("Toe_" + S, 0.85), ("Foot_" + S, 0.15)])
            else:
                set_w(vi, [("Foot_" + S, 1.0)])
        else:
            set_w(vi, [("Spine", 1.0)])

    # Guarantee every deform bone (including Root) has at least 1 weighted vertex so Unity keeps it in smr.bones!
    for bn in deform_names:
        if bound_counts[bn] == 0:
            bhead = arm_obj.data.bones[bn].head_local
            best_i = min(range(len(verts)), key=lambda i: (verts[i].co - bhead).length_squared)
            vg[bn].add([best_i], 0.005, "REPLACE")
            bound_counts[bn] += 1


def add_18_blendshapes(mesh_obj, contract: dict, tags_by_idx):
    mesh_obj.shape_key_add(name="Basis", from_mix=False)
    verts = mesh_obj.data.vertices
    req = contract["required_blendshapes"]

    for sk_name in req:
        sk = mesh_obj.shape_key_add(name=sk_name, from_mix=False)
        for vi, v in enumerate(verts):
            tag, meta = tags_by_idx[vi]
            co = v.co
            d = Vector((0.0, 0.0, 0.0))

            if sk_name == "eyeBlink_L" and tag == "lid_up_l":
                d.z -= 0.044; d.y -= 0.008
            elif sk_name == "eyeBlink_L" and tag == "lid_lo_l":
                d.z += 0.016; d.y -= 0.012
            elif sk_name == "eyeBlink_R" and tag == "lid_up_r":
                d.z -= 0.044; d.y -= 0.008
            elif sk_name == "eyeBlink_R" and tag == "lid_lo_r":
                d.z += 0.016; d.y -= 0.012
            elif sk_name == "eyeWide" and tag in ("lid_up_l", "lid_up_r"):
                d.z += 0.011; d.y += 0.003
            elif sk_name == "eyeSquintHappy" and tag in ("lid_lo_l", "lid_lo_r"):
                d.z += 0.018; d.y -= 0.004
            elif sk_name == "eyeSquintHappy" and tag == "head_skin" and co.y < -0.08 and 0.76 < co.z < 0.81 and 0.03 < abs(co.x) < 0.11:
                d.z += 0.008; d.y -= 0.005
            elif sk_name == "browUp_L" and tag == "brow_l":
                d.z += 0.012
            elif sk_name == "browUp_R" and tag == "brow_r":
                d.z += 0.012
            elif sk_name == "browSadSoft" and tag in ("brow_l", "brow_r"):
                inner = max(0.0, 1.0 - abs(co.x) / 0.085)
                d.z += (inner - 0.35) * 0.014
            elif sk_name == "browCurious":
                if tag == "brow_l":
                    d.z += 0.013
                elif tag == "brow_r":
                    d.z -= 0.004
            elif sk_name == "mouthSmile" and tag in ("mouth_up", "mouth_lo"):
                corner = max(0.0, (abs(co.x) - 0.010) / 0.024)
                d.z += corner * 0.010
                d.x += math.copysign(corner * 0.004, co.x)
            elif sk_name == "mouthSmileBig":
                if tag == "mouth_up":
                    corner = max(0.0, (abs(co.x) - 0.008) / 0.026)
                    d.z += corner * 0.013 + 0.003
                    d.x += math.copysign(corner * 0.006, co.x)
                elif tag == "mouth_lo":
                    mid = max(0.0, 1.0 - abs(co.x) / 0.032)
                    d.z -= mid * 0.010
                elif tag == "mouth_in":
                    d.y -= 0.008; d.z -= 0.003
            elif sk_name == "mouthFrownSoft" and tag in ("mouth_up", "mouth_lo"):
                corner = max(0.0, (abs(co.x) - 0.010) / 0.024)
                d.z -= corner * 0.010
            elif sk_name == "mouthOpenExcited":
                if tag == "mouth_up":
                    d.z += 0.006
                elif tag == "mouth_lo":
                    d.z -= 0.014
                elif tag == "mouth_in":
                    d.y -= 0.010
                    if co.z < 0.754:
                        d.z -= 0.010
            elif sk_name == "jawOpen":
                if tag == "mouth_lo":
                    d.z -= 0.015; d.y += 0.002
                elif tag == "mouth_in":
                    d.y -= 0.010
                    if co.z < 0.754:
                        d.z -= 0.011
            elif sk_name == "mouthEE" and tag in ("mouth_up", "mouth_lo"):
                d.x += math.copysign(abs(co.x) * 0.25, co.x)
                d.z += 0.002 if tag == "mouth_up" else -0.003
            elif sk_name == "mouthO":
                if tag == "mouth_up":
                    d.x *= 0.0; d.x -= co.x * 0.35; d.z += 0.005; d.y -= 0.004
                elif tag == "mouth_lo":
                    d.x -= co.x * 0.35; d.z -= 0.010; d.y -= 0.004
                elif tag == "mouth_in":
                    d.y -= 0.009
            elif sk_name == "mouthFunnel":
                if tag in ("mouth_up", "mouth_lo"):
                    d.x -= co.x * 0.42; d.y -= 0.006
                    d.z += 0.003 if tag == "mouth_up" else -0.005
                elif tag == "mouth_in":
                    d.y -= 0.008
            elif sk_name == "mouthClosedMBP":
                if tag == "mouth_up":
                    d.z -= 0.003; d.y += 0.002
                elif tag == "mouth_lo":
                    d.z += 0.003; d.y += 0.002
            elif sk_name == "mouthFV" and tag == "mouth_lo":
                d.z += 0.004; d.y += 0.005

            if d.length_squared > 0.0:
                sk.data[vi].co = co + d


def make_lod_copy(lod0_obj, arm_obj, suffix: str, ratio: float):
    me_copy = lod0_obj.data.copy()
    me_copy.name = lod0_obj.name.replace("_LOD0", suffix) + "_Mesh"
    obj = bpy.data.objects.new(lod0_obj.name.replace("_LOD0", suffix), me_copy)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = arm_obj
    # Copy vertex groups & remove shape keys so Decimate can apply cleanly
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    if obj.data.shape_keys:
        obj.shape_key_clear()
    for vg in lod0_obj.vertex_groups:
        nvg = obj.vertex_groups.new(name=vg.name)
    for vi in range(len(lod0_obj.data.vertices)):
        for g in lod0_obj.data.vertices[vi].groups:
            name = lod0_obj.vertex_groups[g.group].name
            obj.vertex_groups[name].add([vi], g.weight, "REPLACE")
    dec = obj.modifiers.new("Decimate", "DECIMATE")
    dec.ratio = ratio
    bpy.ops.object.modifier_apply(modifier="Decimate")
    arm_mod = obj.modifiers.new("Armature", "ARMATURE")
    arm_mod.object = arm_obj
    return obj


def make_material(cid: str, tex_path: pathlib.Path):
    mat = bpy.data.materials.new(f"M_{cid}_Body")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.78
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.25
    tex = nt.nodes.new("ShaderNodeTexImage")
    img = bpy.data.images.load(str(tex_path), check_existing=False)
    img.colorspace_settings.name = "sRGB"
    tex.image = img
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


# ---------------------------------------------------------------------------
# 11 Shared Animations (ANIM_EIRANIA_SHARED_ALL.fbx)
# ---------------------------------------------------------------------------

def export_shared_animations(contract: dict, anim_contract: dict, out_fbx: pathlib.Path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.render.fps = 30

    arm_obj = build_armature(contract, "CHAR_MC_BOY_01")
    arm_obj.animation_data_create()
    # Attach a tiny dummy mesh so FBX exports the exact same {'ARMATURE','MESH'} root hierarchy
    # as SK_CHAR_MC_*.fbx (matches proven Lenteru build_sup_w01_a_mcp.py export preset).
    dm = bpy.data.meshes.new("_AnimProxy")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=0.02)
    bm.to_mesh(dm); bm.free()
    do = bpy.data.objects.new("_AnimProxy", dm)
    scene.collection.objects.link(do)
    do.parent = arm_obj
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = "XYZ"

    def reset_pose():
        for pb in arm_obj.pose.bones:
            pb.location = (0.0, 0.0, 0.0)
            pb.rotation_euler = (0.0, 0.0, 0.0)

    def set_r(name, rx, ry, rz):
        if name in arm_obj.pose.bones:
            arm_obj.pose.bones[name].rotation_euler = (rx, ry, rz)

    def set_l(name, lx, ly, lz):
        if name in arm_obj.pose.bones:
            arm_obj.pose.bones[name].location = (lx, ly, lz)

    def key_all(frame, names):
        for n in names:
            pb = arm_obj.pose.bones.get(n)
            if pb:
                pb.keyframe_insert(data_path="rotation_euler", frame=frame)
                if n == "Hips":
                    pb.keyframe_insert(data_path="location", frame=frame)

    core_anim = [
        "Hips", "Spine", "Chest", "Neck", "Head", "Jaw",
        "UpperArm_L", "LowerArm_L", "UpperArm_R", "LowerArm_R",
        "UpperLeg_L", "LowerLeg_L", "UpperLeg_R", "LowerLeg_R",
    ]

    for st in anim_contract["states"]:
        sname = st["name"]
        dur = float(st["duration_sec"])
        frames = max(6, int(round(dur * 30)))
        act = bpy.data.actions.new(name=sname)
        act.use_fake_user = True
        arm_obj.animation_data.action = act
        if hasattr(act, "slots") and len(act.slots) > 0:
            arm_obj.animation_data.action_slot = act.slots[0]
        step = max(2, frames // 12)
        f_list = sorted(set(list(range(1, frames + 1, step)) + [frames]))
        for fr in f_list:
            u = (fr - 1) / float(max(1, frames - 1))
            s1 = math.sin(u * 2.0 * math.pi)
            c1 = math.cos(u * 2.0 * math.pi)
            s2 = math.sin(u * 4.0 * math.pi)
            reset_pose()
            if sname == "Idle":
                set_l("Hips", 0, 0, s1 * 0.008)
                set_r("Spine", s1 * 0.03, 0, s1 * 0.02)
                set_r("Head", -s1 * 0.02, c1 * 0.04, 0)
                set_r("UpperArm_L", 0, 0, -0.35 + s1 * 0.04)
                set_r("UpperArm_R", 0, 0, 0.35 - s1 * 0.04)
            elif sname == "Walking":
                set_l("Hips", 0, 0, abs(s1) * 0.022)
                set_r("Hips", 0, s1 * 0.08, 0)
                set_r("Chest", 0.05, -s1 * 0.09, 0)
                set_r("UpperLeg_L", s1 * 0.42, 0, 0)
                set_r("UpperLeg_R", -s1 * 0.42, 0, 0)
                set_r("LowerLeg_L", max(0.0, -s1) * 0.38, 0, 0)
                set_r("LowerLeg_R", max(0.0, s1) * 0.38, 0, 0)
                set_r("UpperArm_L", -s1 * 0.34, 0, -0.32)
                set_r("UpperArm_R", s1 * 0.34, 0, 0.32)
                set_r("LowerArm_L", -0.22, 0, 0)
                set_r("LowerArm_R", -0.22, 0, 0)
            elif sname == "Running":
                set_l("Hips", 0, 0, abs(s1) * 0.035)
                set_r("Chest", 0.14, -s1 * 0.14, 0)
                set_r("UpperLeg_L", s1 * 0.65, 0, 0)
                set_r("UpperLeg_R", -s1 * 0.65, 0, 0)
                set_r("LowerLeg_L", max(0.0, -s1) * 0.62, 0, 0)
                set_r("LowerLeg_R", max(0.0, s1) * 0.62, 0, 0)
                set_r("UpperArm_L", -s1 * 0.55, 0, -0.28)
                set_r("UpperArm_R", s1 * 0.55, 0, 0.28)
                set_r("LowerArm_L", -0.45, 0, 0)
                set_r("LowerArm_R", -0.45, 0, 0)
            elif sname == "Jumping":
                arc = math.sin(u * math.pi)
                set_l("Hips", 0, 0, arc * 0.14)
                set_r("UpperArm_L", 0, 0, -0.30 + arc * 1.15)
                set_r("UpperArm_R", 0, 0, 0.30 - arc * 1.15)
                set_r("UpperLeg_L", -arc * 0.28, 0, 0)
                set_r("UpperLeg_R", -arc * 0.28, 0, 0)
            elif sname == "Talking":
                set_r("Head", s2 * 0.06, s1 * 0.08, 0)
                set_r("Jaw", abs(s2) * 0.14, 0, 0)
                set_r("UpperArm_L", -0.22 + s1 * 0.12, 0, -0.22)
                set_r("UpperArm_R", -0.22 - s1 * 0.12, 0, 0.22)
            elif sname == "Happy":
                arc = abs(s2)
                set_l("Hips", 0, 0, arc * 0.055)
                set_r("Head", -0.08, s1 * 0.12, 0)
                set_r("UpperArm_L", 0, 0, -0.10 + arc * 1.10)
                set_r("UpperArm_R", 0, 0, 0.10 - arc * 1.10)
            elif sname == "Sad":
                env = math.sin(u * math.pi)
                set_r("Spine", env * 0.16, 0, 0)
                set_r("Head", env * 0.22, s1 * 0.06, 0)
                set_r("UpperArm_L", 0.12 * env, 0, -0.45)
                set_r("UpperArm_R", 0.12 * env, 0, 0.45)
            elif sname == "Surprised":
                env = math.sin(u * math.pi)
                set_l("Hips", 0, 0, env * 0.03)
                set_r("Chest", -env * 0.10, 0, 0)
                set_r("UpperArm_L", -env * 0.35, 0, 0.35 * env)
                set_r("UpperArm_R", -env * 0.35, 0, -0.35 * env)
            elif sname == "Celebrating":
                arc = abs(math.sin(u * 3.0 * math.pi))
                set_l("Hips", 0, 0, arc * 0.075)
                set_r("Chest", 0, s2 * 0.15, 0)
                set_r("UpperArm_L", 0, 0, 0.95 + s2 * 0.25)
                set_r("UpperArm_R", 0, 0, -0.95 + s2 * 0.25)
            elif sname == "Interaction":
                env = math.sin(u * math.pi)
                set_r("UpperArm_R", -env * 0.55, 0, -0.95 * env)
                set_r("LowerArm_R", 0, 0, s2 * 0.35 * env)
                set_r("UpperArm_L", 0, 0, -0.32)
            elif sname == "Sleepy_Rest":
                set_l("Hips", 0, 0, s1 * 0.012)
                set_r("Head", 0.14 + s1 * 0.05, 0, 0.08)
                set_r("UpperArm_L", 0, 0, -0.42)
                set_r("UpperArm_R", 0, 0, 0.42)
            key_all(fr, core_anim)

    export_fbx(str(out_fbx), mode="both")


# ---------------------------------------------------------------------------
# Fast Clean Cycles CPU Studio Preview (4-View Turnaround + 4-Hero Lineup)
# ---------------------------------------------------------------------------

def render_studio_board(blend_files, out_png: pathlib.Path, mode="lineup", res=(1280, 640)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 14
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.max_bounces = 3
    scene.cycles.diffuse_bounces = 2
    scene.cycles.glossy_bounces = 1
    scene.render.resolution_x = res[0]
    scene.render.resolution_y = res[1]
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "Standard"

    # Warm cream storybook studio backdrop
    world = bpy.data.worlds.new("Studio")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.98, 0.96, 0.90, 1.0)
        bg.inputs["Strength"].default_value = 0.72

    # Soft studio floor
    bpy.ops.mesh.primitive_plane_add(size=16, location=(0, 0, 0))
    fl = bpy.context.active_object
    fm = bpy.data.materials.new("Floor")
    fm.use_nodes = True
    fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.95, 0.92, 0.85, 1.0)
    fm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.95
    fl.data.materials.append(fm)

    # 3-point soft storybook lighting
    for name, loc, rot, energy, size, col in [
        ("Key", (2.4, -3.2, 3.0), (0.88, 0.0, 0.62), 180, 2.2, (1.0, 0.97, 0.92)),
        ("Fill", (-2.8, -2.5, 2.0), (1.05, 0.0, -0.78), 85, 2.8, (0.88, 0.95, 1.0)),
        ("Rim", (0.0, 3.0, 2.6), (2.25, 0.0, 0.0), 95, 2.6, (1.0, 0.96, 0.84)),
    ]:
        ld = bpy.data.lights.new(name, type="AREA")
        ld.energy = energy
        ld.size = size
        ld.color = col
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        lo.rotation_euler = rot
        scene.collection.objects.link(lo)

    def append_lod0(bp: pathlib.Path, x_off: float, yaw_deg: float):
        with bpy.data.libraries.load(str(bp), link=False) as (src, dst):
            dst.objects = [n for n in src.objects if n.endswith("_LOD0")]
        for o in dst.objects:
            if o is None:
                continue
            scene.collection.objects.link(o)
            o.modifiers.clear()
            o.parent = None
            o.location = (x_off, 0.0, 0.0)
            o.rotation_euler = (0.0, 0.0, math.radians(yaw_deg))

    if mode == "lineup":
        xs = [-1.22, -0.41, 0.41, 1.22]
        for bp, x in zip(blend_files, xs):
            append_lod0(bp, x, 12.0)
        cam_y = -5.1
    else:
        bp = blend_files[0]
        for x, yaw in ((-1.22, 0.0), (-0.41, 36.0), (0.41, 90.0), (1.22, 180.0)):
            append_lod0(bp, x, yaw)
        cam_y = -5.1

    cd = bpy.data.cameras.new("Cam")
    cd.lens = 58
    co = bpy.data.objects.new("Cam", cd)
    co.location = (0.0, cam_y, 0.62)
    co.rotation_euler = (math.radians(87.5), 0.0, 0.0)
    scene.collection.objects.link(co)
    scene.camera = co

    out_png.parent.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(out_png)
    bpy.ops.render.render(write_still=True)
    print(f"[RENDER] {out_png.name} -> {out_png.stat().st_size} B")


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--skip-renders", action="store_true")
    ap.add_argument("--preview-dir", default=str(REPO_ROOT / "scratch/m3_chars_preview"))
    return ap.parse_args(argv)


def main():
    args = parse_args()
    contract = json.loads(CONTRACT_PATH.read_text(encoding="utf-8"))
    anim_contract = json.loads(ANIM_CONTRACT_PATH.read_text(encoding="utf-8"))
    targets = [args.only] if args.only else ALL_CHARS
    prev_dir = pathlib.Path(args.preview_dir)
    blend_paths = []

    for cid in targets:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene = bpy.context.scene
        scene.unit_settings.system = "METRIC"
        scene.unit_settings.scale_length = 1.0
        scene.render.fps = 30

        slug = cid.lower()
        tex_src = ART_SRC_3D / slug / f"T_{cid}_Albedo.png"
        tex_uni = UNITY_CHARS / cid / "Textures" / f"T_{cid}_Albedo.png"
        paint_character_atlas(cid, tex_src)
        tex_uni.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(tex_src, tex_uni)

        arm_obj = build_armature(contract, cid)
        lod0_obj, tags_by_idx = build_character_geometry(cid)
        scene.collection.objects.link(lod0_obj)

        mat = make_material(cid, tex_src)
        lod0_obj.data.materials.append(mat)
        assign_semantic_weights(lod0_obj, arm_obj, tags_by_idx, cid)
        add_18_blendshapes(lod0_obj, contract, tags_by_idx)

        # Validate LOD0 strictly against shared_rig_contract.json before adding LOD1/LOD2
        rep = validate_scene(str(CONTRACT_PATH), dummy_mode=False)
        print(f"[VALIDATE {cid}]", json.dumps(rep))
        if not rep["passed"]:
            raise RuntimeError(f"{cid} FAILED validate_eirania_rig: {rep['errors']}")

        lod1_obj = make_lod_copy(lod0_obj, arm_obj, "_LOD1", 0.50)
        lod2_obj = make_lod_copy(lod0_obj, arm_obj, "_LOD2", 0.25)
        lod1_obj.data.calc_loop_triangles()
        lod2_obj.data.calc_loop_triangles()
        print(f"[LODS {cid}] LOD0={rep['triangles_lod0']} LOD1={len(lod1_obj.data.loop_triangles)} LOD2={len(lod2_obj.data.loop_triangles)}")

        blend_p = ART_SRC_3D / slug / f"SK_{cid}.blend"
        blend_p.parent.mkdir(parents=True, exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(blend_p))
        blend_paths.append(blend_p)

        fbx_p = UNITY_CHARS / cid / f"SK_{cid}.fbx"
        export_fbx(str(fbx_p), mode="mesh")

    if not args.only:
        anim_fbx = UNITY_SHARED / "ANIM_EIRANIA_SHARED_ALL.fbx"
        export_shared_animations(contract, anim_contract, anim_fbx)

    if not args.skip_renders:
        for cid, bp in zip(targets, blend_paths):
            render_studio_board([bp], prev_dir / f"{cid.lower()}_turnaround_3d.png", mode="turnaround")
        if len(blend_paths) == 4:
            render_studio_board(blend_paths, prev_dir / "roster_4char_3d_lineup.png", mode="lineup")

    print("[PASS] build_v2_main_characters complete.")


if __name__ == "__main__":
    main()
