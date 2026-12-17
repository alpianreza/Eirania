"""EIRANIA Phase 3 — Equivalent Pure Python `bpy` v3 Builder for PROP_W01_MAGICAL_TREE_TEST.

Produces the exact same v3 tree as `build_magical_tree_mcp.py` (LOD0/LOD1/LOD2, max 2 materials,
512x512 baked gradient+AO albedo & 512x512 AO) for apples-to-apples benchmarking and as the
official headless `bpy` fallback for CI / Google Colab Ultra.

Usage:
  blender --background --factory-startup --python tools/blender/build_magical_tree_bpy.py -- \
    --fbx scratch/tree_bench/tree_v3_bpy.fbx --blend scratch/tree_bench/tree_v3_bpy.blend \
    --tex-dir scratch/tree_bench/tex_bpy
"""

import argparse
import json
import math
import pathlib
import sys
import time

import bmesh
import bpy
from mathutils import Vector

BASE_NAME = "PROP_W01_MAGICAL_TREE_TEST"
LOD0_NAME = f"{BASE_NAME}_LOD0"
LOD1_NAME = f"{BASE_NAME}_LOD1"
LOD2_NAME = f"{BASE_NAME}_LOD2"

CANOPY_PUFFS = [
    ("Puff_Crown", (0.05, 0.02, 3.04), (0.94, 0.88, 0.70), 12, 14, 8, 0.82),
    ("Puff_TopLeft", (-0.64, 0.14, 2.74), (0.74, 0.68, 0.58), -18, 14, 8, 0.64),
    ("Puff_TopRight", (0.68, -0.08, 2.82), (0.72, 0.66, 0.56), 28, 14, 8, 0.90),
    ("Puff_FrontMid", (0.08, -0.68, 2.48), (0.70, 0.62, 0.52), 5, 14, 8, 0.48),
    ("Puff_BackMid", (-0.06, 0.68, 2.58), (0.76, 0.66, 0.56), -22, 14, 8, 0.36),
    ("Puff_LowLeft", (-0.98, -0.20, 2.18), (0.66, 0.62, 0.50), 34, 14, 8, 0.28),
    ("Puff_LowRight", (0.98, 0.24, 2.24), (0.64, 0.58, 0.48), -30, 10, 7, 0.56),
    ("Puff_LowFrontR", (0.62, -0.64, 2.14), (0.56, 0.54, 0.44), 15, 10, 7, 0.32),
    ("Puff_LowBackL", (-0.60, 0.64, 2.20), (0.60, 0.56, 0.46), -12, 10, 7, 0.22),
    ("Puff_Caplet", (-0.20, -0.20, 3.42), (0.50, 0.46, 0.38), 40, 10, 7, 0.96),
    ("Puff_CrestR", (0.36, 0.26, 3.30), (0.42, 0.40, 0.34), -48, 10, 7, 0.88),
    ("Puff_FrontLip", (-0.54, -0.64, 2.24), (0.46, 0.44, 0.36), 24, 10, 7, 0.42),
]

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

MOSS_TUFTS = [
    ("Moss_0", (0.28, -0.44, 0.04), (0.24, 0.20, 0.11), 22),
    ("Moss_1", (-0.42, -0.26, 0.04), (0.22, 0.18, 0.10), -36),
    ("Moss_2", (0.44, 0.34, 0.04), (0.25, 0.20, 0.11), 58),
    ("Moss_3", (-0.26, 0.48, 0.04), (0.21, 0.19, 0.10), -18),
]

LANTERNS = [
    ("Lantern_0", (-1.06, -0.44, 1.94, 0.28)),
    ("Lantern_1", (1.06, 0.36, 2.00, 0.30)),
    ("Lantern_2", (0.68, -0.80, 1.90, 0.26)),
    ("Lantern_3", (-0.62, 0.80, 1.96, 0.29)),
]


def hex_lin(h):
    h = h.lstrip("#")
    vals = [int(h[i : i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in vals) + (1.0,)


def make_tube_obj(name, points_radii, sides, flute_amp=0.0, round_end=True, clamp_z0=False, mat=None):
    bm = bmesh.new()
    rings = []
    pts = [Vector(p) for p, _ in points_radii]
    rads = [r for _, r in points_radii]
    n = len(pts)
    for i, (p, r) in enumerate(zip(pts, rads)):
        t = (pts[1] - pts[0]).normalized() if i == 0 else ((pts[-1] - pts[-2]).normalized() if i == n - 1 else (pts[i + 1] - pts[i - 1]).normalized())
        ref = Vector((0, 0, 1)) if abs(t.z) < 0.92 else Vector((1, 0, 0))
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
    tip = pts[-1] + (t_end * (rads[-1] * 0.72) if round_end else Vector((0, 0, 0)))
    if clamp_z0 and tip.z < 0.02:
        tip.z = 0.02
    c1 = bm.verts.new(tip)
    for s in range(sides):
        sn = (s + 1) % sides
        bm.faces.new((rings[-1][s], rings[-1][sn], c1))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    if mat:
        obj.data.materials.append(mat)
    return obj


def build_emit_shader(mat, kind):
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    emit.inputs["Strength"].default_value = 1.0
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])
    if kind == "glow":
        emit.inputs["Color"].default_value = hex_lin("#FFB703")
        return
    geom = nt.nodes.new("ShaderNodeNewGeometry")
    sep_pos = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(geom.outputs["Position"], sep_pos.inputs["Vector"])
    sep_nrm = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(geom.outputs["Normal"], sep_nrm.inputs["Vector"])
    attr = nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "BakeData"
    sep_attr = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(attr.outputs["Color"], sep_attr.inputs["Color"])
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 16
    ao.only_local = True
    ao.inputs["Distance"].default_value = 0.72 if kind == "leaf" else 0.58
    ramp_ao = nt.nodes.new("ShaderNodeValToRGB")
    ramp_ao.color_ramp.elements[0].position = 0.15
    ramp_ao.color_ramp.elements[1].position = 0.92
    nt.links.new(ao.outputs["AO"], ramp_ao.inputs["Fac"])
    noise = nt.nodes.new("ShaderNodeTexNoise")
    mapping = nt.nodes.new("ShaderNodeMapping")
    texcoord = nt.nodes.new("ShaderNodeTexCoord")
    nt.links.new(texcoord.outputs["Object"], mapping.inputs["Vector"])
    nt.links.new(mapping.outputs["Vector"], noise.inputs["Vector"])
    ramp_col = nt.nodes.new("ShaderNodeValToRGB")

    if kind == "bark":
        mapping.inputs["Scale"].default_value = (6.5, 6.5, 1.35)
        noise.inputs["Scale"].default_value = 3.6
        noise.inputs["Detail"].default_value = 4.0
        noise.inputs["Roughness"].default_value = 0.55
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs["From Max"].default_value = 2.25
        nt.links.new(sep_pos.outputs["Z"], mr.inputs["Value"])
        ns = nt.nodes.new("ShaderNodeMapRange")
        ns.inputs["From Min"].default_value, ns.inputs["From Max"].default_value = 0.25, 0.75
        ns.inputs["To Min"].default_value, ns.inputs["To Max"].default_value = -0.14, 0.14
        nt.links.new(noise.outputs["Fac"], ns.inputs["Value"])
        add = nt.nodes.new("ShaderNodeMath")
        add.operation, add.use_clamp = "ADD", True
        nt.links.new(mr.outputs["Result"], add.inputs[0])
        nt.links.new(ns.outputs["Result"], add.inputs[1])
        nt.links.new(add.outputs["Value"], ramp_col.inputs["Fac"])
        els = ramp_col.color_ramp.elements
        els[0].color, els[1].color = hex_lin("#4F3026"), hex_lin("#B57E67")
        els.new(0.45).color = hex_lin("#8D5B4C")
        ramp_ao.color_ramp.elements[0].color = hex_lin("#4A2B22")
        ramp_ao.color_ramp.elements[1].color = (1, 1, 1, 1)
    elif kind == "leaf":
        mapping.inputs["Scale"].default_value = (2.4, 2.4, 2.4)
        noise.inputs["Scale"].default_value = 3.2
        noise.inputs["Detail"].default_value = 3.0
        noise.inputs["Roughness"].default_value = 0.45
        mrz = nt.nodes.new("ShaderNodeMapRange")
        mrz.inputs["From Min"].default_value, mrz.inputs["From Max"].default_value = 1.75, 3.70
        nt.links.new(sep_pos.outputs["Z"], mrz.inputs["Value"])
        mrn = nt.nodes.new("ShaderNodeMapRange")
        mrn.inputs["From Min"].default_value, mrn.inputs["From Max"].default_value = -0.85, 0.90
        nt.links.new(sep_nrm.outputs["Z"], mrn.inputs["Value"])
        mx = nt.nodes.new("ShaderNodeMix")
        mx.data_type = "FLOAT"
        mx.inputs["Factor"].default_value = 0.48
        nt.links.new(mrz.outputs["Result"], mx.inputs["A"])
        nt.links.new(mrn.outputs["Result"], mx.inputs["B"])
        mrt = nt.nodes.new("ShaderNodeMapRange")
        mrt.inputs["To Min"].default_value, mrt.inputs["To Max"].default_value = -0.18, 0.18
        nt.links.new(sep_attr.outputs["Red"], mrt.inputs["Value"])
        mrns = nt.nodes.new("ShaderNodeMapRange")
        mrns.inputs["From Min"].default_value, mrns.inputs["From Max"].default_value = 0.25, 0.75
        mrns.inputs["To Min"].default_value, mrns.inputs["To Max"].default_value = -0.09, 0.09
        nt.links.new(noise.outputs["Fac"], mrns.inputs["Value"])
        a1 = nt.nodes.new("ShaderNodeMath")
        a1.operation = "ADD"
        nt.links.new(mx.outputs["Result"], a1.inputs[0])
        nt.links.new(mrt.outputs["Result"], a1.inputs[1])
        a2 = nt.nodes.new("ShaderNodeMath")
        a2.operation, a2.use_clamp = "ADD", True
        nt.links.new(a1.outputs["Value"], a2.inputs[0])
        nt.links.new(mrns.outputs["Result"], a2.inputs[1])
        nt.links.new(a2.outputs["Value"], ramp_col.inputs["Fac"])
        els = ramp_col.color_ramp.elements
        els[0].position, els[0].color = 0.05, hex_lin("#357D60")
        els[1].position, els[1].color = 0.95, hex_lin("#B5E68B")
        els.new(0.45).color = hex_lin("#5DAF7C")
        els.new(0.72).color = hex_lin("#82CF89")
        ramp_ao.color_ramp.elements[0].color = hex_lin("#2B5F4C")
        ramp_ao.color_ramp.elements[1].color = (1, 1, 1, 1)
    else:
        mrn = nt.nodes.new("ShaderNodeMapRange")
        mrn.inputs["From Min"].default_value, mrn.inputs["From Max"].default_value = -0.2, 1.0
        nt.links.new(sep_nrm.outputs["Z"], mrn.inputs["Value"])
        nt.links.new(mrn.outputs["Result"], ramp_col.inputs["Fac"])
        els = ramp_col.color_ramp.elements
        els[0].color, els[1].color = hex_lin("#357350"), hex_lin("#86D082")
        ramp_ao.color_ramp.elements[0].color = hex_lin("#274C38")
        ramp_ao.color_ramp.elements[1].color = (1, 1, 1, 1)

    mul_ao = nt.nodes.new("ShaderNodeMix")
    mul_ao.data_type, mul_ao.blend_type = "RGBA", "MULTIPLY"
    mul_ao.inputs["Factor"].default_value = 0.55
    nt.links.new(ramp_col.outputs["Color"], mul_ao.inputs["A"])
    nt.links.new(ramp_ao.outputs["Color"], mul_ao.inputs["B"])

    mb = nt.nodes.new("ShaderNodeMath")
    mb.operation, mb.use_clamp = "MULTIPLY", True
    mb.inputs[1].default_value = 0.36
    nt.links.new(sep_attr.outputs["Green"], mb.inputs[0])
    mg = nt.nodes.new("ShaderNodeMix")
    mg.data_type, mg.blend_type = "RGBA", "MIX"
    mg.inputs["B"].default_value = hex_lin("#FFD166")
    nt.links.new(mb.outputs["Value"], mg.inputs["Factor"])
    nt.links.new(mul_ao.outputs["Result"], mg.inputs["A"])
    nt.links.new(mg.outputs["Result"], emit.inputs["Color"])


def bake_pass(obj, img_name, bake_type, samples, out_path: pathlib.Path, colorspace: str):
    img = bpy.data.images.new(img_name, width=512, height=512, alpha=False)
    img.colorspace_settings.name = colorspace
    img.filepath_raw = str(out_path)
    img.file_format = "PNG"
    created = []
    for mat in obj.data.materials:
        nt = mat.node_tree
        node = nt.nodes.new("ShaderNodeTexImage")
        node.image = img
        nt.nodes.active = node
        created.append((nt, node))
    bpy.context.scene.cycles.samples = samples
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.bake(type=bake_type, margin=6, use_clear=True)
    img.save()
    for nt, node in created:
        nt.nodes.remove(node)
    return img


def build_tree_v3(fbx_out: pathlib.Path, blend_out: pathlib.Path, tex_dir: pathlib.Path):
    tex_dir.mkdir(parents=True, exist_ok=True)
    fbx_out.parent.mkdir(parents=True, exist_ok=True)
    blend_out.parent.mkdir(parents=True, exist_ok=True)

    t0 = time.perf_counter()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_bark = bpy.data.materials.new("TMP_Bark_Bake")
    m_leaf = bpy.data.materials.new("TMP_Leaf_Bake")
    m_moss = bpy.data.materials.new("TMP_Moss_Bake")
    m_glow = bpy.data.materials.new("M_W01_Tree_Glow")

    tints = {}
    for pname, loc, scale, rot_z, segs, rings, tv in CANOPY_PUFFS:
        tints[pname] = tv
        bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=1.0, location=loc, rotation=(0, 0, math.radians(rot_z)))
        o = bpy.context.active_object
        o.name, o.scale = pname, scale
        o.data.materials.append(m_leaf)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        seed = sum(ord(c) for c in pname) * 0.23
        for v in bm.verts:
            co = v.co
            w = 1.0 + 0.085 * math.sin(co.x * 3.8 + seed) * math.cos(co.y * 3.4 - seed) + 0.055 * math.sin(co.z * 4.5 + seed * 1.4) * math.cos(co.x * 2.9 + co.y * 2.5) + 0.030 * math.cos(co.y * 6.1 - co.z * 5.2 + seed)
            v.co = Vector((co.x * w, co.y * w, co.z * w * (0.84 if co.z < 0 else 1.07)))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()

    for lname, loc, rot_deg, scale, tv in LEAF_TUFTS:
        tints[lname] = tv
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1.0, location=loc, rotation=[math.radians(a) for a in rot_deg])
        o = bpy.context.active_object
        o.name, o.scale = lname, scale
        o.data.materials.append(m_leaf)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        seed = sum(ord(c) for c in lname) * 0.19
        for v in bm.verts:
            co = v.co
            w = 1.0 + 0.08 * math.sin(co.x * 3.4 + seed) * math.cos(co.y * 3.1 - seed)
            v.co = Vector((co.x * w, co.y * w, co.z * w * (0.85 if co.z < 0 else 1.08)))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()

    for mname, loc, scale, rot_z in MOSS_TUFTS:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1.0, location=loc, rotation=(0, 0, math.radians(rot_z)))
        o = bpy.context.active_object
        o.name, o.scale = mname, scale
        o.data.materials.append(m_moss)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        seed = sum(ord(c) for c in mname) * 0.31
        for v in bm.verts:
            w = 1.0 + 0.12 * math.sin(v.co.x * 4.5 + seed) * math.cos(v.co.y * 4.2 - seed)
            v.co.x *= w
            v.co.y *= w
            if v.co.z < -0.25:
                v.co.z = -0.25
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()

    lantern_pos = []
    for lname, (lx, ly, lz_top, drop) in LANTERNS:
        stem_len = drop + 0.14
        bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.022, depth=stem_len, end_fill_type="TRIFAN", location=(lx, ly, lz_top + 0.07 - stem_len / 2.0))
        bpy.context.active_object.data.materials.append(m_bark)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1.0, location=(lx, ly, lz_top - drop + 0.03))
        cap = bpy.context.active_object
        cap.scale = (0.095, 0.095, 0.055)
        cap.data.materials.append(m_bark)
        bc = (lx, ly, lz_top - drop - 0.08)
        lantern_pos.append(Vector(bc))
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.12, location=bc)
        bulb = bpy.context.active_object
        bulb.data.materials.append(m_glow)
        bm = bmesh.new()
        bm.from_mesh(bulb.data)
        for v in bm.verts:
            t = max(-1.0, min(1.0, v.co.z / 0.12))
            rm = 1.08 - 0.18 * t
            v.co.x *= rm
            v.co.y *= rm
            v.co.z *= 1.18
        bm.to_mesh(bulb.data)
        bm.free()

    for kloc, kscale in [((0.06, -0.29, 0.88), (0.11, 0.075, 0.13)), ((-0.26, 0.10, 1.24), (0.085, 0.095, 0.105))]:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1.0, location=kloc)
        k = bpy.context.active_object
        k.scale = kscale
        k.data.materials.append(m_bark)

    trunk = make_tube_obj("Wood_Trunk", [
        ((0, 0, 0), 0.56), ((0.02, -0.02, 0.24), 0.44), ((0.05, -0.03, 0.62), 0.34), ((0.03, -0.01, 1.06), 0.30),
        ((-0.02, 0.02, 1.50), 0.29), ((-0.01, 0.01, 1.96), 0.27), ((0.02, 0, 2.38), 0.22), ((0.03, 0, 2.66), 0.14),
    ], sides=12, flute_amp=0.07, mat=m_bark)

    for idx, (deg, reach, r0) in enumerate([(28, 1.08, 0.28), (118, 0.98, 0.25), (206, 1.10, 0.27), (302, 1.00, 0.24)]):
        a = math.radians(deg)
        ca, sa = math.cos(a), math.sin(a)
        sw = math.radians(deg + (11 if idx % 2 == 0 else -11))
        cs, ss = math.cos(sw), math.sin(sw)
        make_tube_obj(f"Wood_Root_{idx}", [
            ((ca * 0.20, sa * 0.20, 0.34), r0), ((ca * 0.44, sa * 0.44, 0.24), r0 * 0.88),
            ((ca * 0.66, sa * 0.66, 0.14), r0 * 0.72), ((cs * reach * 0.83, ss * reach * 0.83, 0.09), r0 * 0.54),
            ((cs * reach, ss * reach, 0.07), r0 * 0.35),
        ], sides=8, clamp_z0=True, mat=m_bark)

    branches = []
    for idx, (bpts, brads) in enumerate([
        ([(-0.02, 0, 1.48), (-0.34, -0.06, 1.72), (-0.64, -0.14, 1.98), (-0.90, -0.18, 2.20)], [0.19, 0.16, 0.13, 0.09]),
        ([(0.02, 0.02, 1.62), (0.36, 0.08, 1.84), (0.68, 0.16, 2.06), (0.90, 0.22, 2.26)], [0.18, 0.15, 0.12, 0.09]),
        ([(0.02, -0.04, 1.56), (0.24, -0.28, 1.78), (0.44, -0.48, 2.00), (0.56, -0.62, 2.18)], [0.16, 0.13, 0.11, 0.08]),
        ([(-0.03, 0.06, 1.68), (-0.22, 0.28, 1.90), (-0.42, 0.48, 2.10), (-0.54, 0.58, 2.24)], [0.16, 0.13, 0.11, 0.08]),
    ]):
        branches.append(make_tube_obj(f"Wood_Branch_{idx}", list(zip(bpts, brads)), sides=8, mat=m_bark))

    bpy.context.view_layer.update()
    for o in bpy.data.objects:
        if o.type != "MESH":
            continue
        ca = o.data.color_attributes.new(name="BakeData", type="FLOAT_COLOR", domain="POINT")
        tv = tints.get(o.name, 0.5)
        mw = o.matrix_world
        for i, v in enumerate(o.data.vertices):
            wp = mw @ v.co
            bounce = max((0.0 if (wp - lp).length >= 0.95 else (1.0 - (wp - lp).length / 0.95) ** 1.7 for lp in lantern_pos), default=0.0)
            ca.data[i].color = (tv, bounce, max(0.0, min(1.0, (v.co.z + 1.0) * 0.5)), 1.0)

    for o in [trunk] + branches:
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        mod = o.modifiers.new("SoftOrganic", "SMOOTH")
        mod.factor, mod.iterations = 0.42, 1
        bpy.ops.object.modifier_apply(modifier="SoftOrganic")

    bpy.ops.object.select_all(action="SELECT")
    bpy.context.view_layer.objects.active = trunk
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.join()
    lod0 = bpy.context.active_object
    lod0.name, lod0.data.name = LOD0_NAME, f"MESH_{LOD0_NAME}"

    wvs = [lod0.matrix_world @ v.co for v in lod0.data.vertices]
    min_z, max_z = min(v.z for v in wvs), max(v.z for v in wvs)
    sf = 3.75 / (max_z - min_z)
    for v in lod0.data.vertices:
        wv = lod0.matrix_world @ v.co
        wv.z = max(0.0, wv.z - min_z)
        wv *= sf
        v.co = wv
    lod0.location = lod0.rotation_euler = (0, 0, 0)
    lod0.scale = (1, 1, 1)
    lod0.data.update()

    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.delete_loose()
    bpy.ops.mesh.dissolve_degenerate()
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.uv.smart_project(angle_limit=math.radians(72.0), island_margin=0.008)
    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.shade_smooth()
    t_build = time.perf_counter()

    # Bake 512x512 albedo & AO via Cycles CPU
    build_emit_shader(m_bark, "bark")
    build_emit_shader(m_leaf, "leaf")
    build_emit_shader(m_moss, "moss")
    build_emit_shader(m_glow, "glow")
    bpy.context.scene.render.engine = "CYCLES"
    bpy.context.scene.cycles.device = "CPU"
    alb_path = tex_dir / "T_PROP_W01_Tree_Albedo.png"
    ao_path = tex_dir / "T_PROP_W01_Tree_AO.png"
    img_alb = bake_pass(lod0, "T_PROP_W01_Tree_Albedo", "EMIT", 12, alb_path, "sRGB")
    img_ao = bake_pass(lod0, "T_PROP_W01_Tree_AO", "AO", 16, ao_path, "Non-Color")

    m_atlas = bpy.data.materials.new("M_W01_Tree_Atlas")
    m_atlas.use_nodes = True
    nt = m_atlas.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.72
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    ta = nt.nodes.new("ShaderNodeTexImage")
    ta.image = img_alb
    nt.links.new(ta.outputs["Color"], bsdf.inputs["Base Color"])
    tao = nt.nodes.new("ShaderNodeTexImage")
    tao.image = img_ao

    m_glow.node_tree.nodes.clear()
    og = m_glow.node_tree.nodes.new("ShaderNodeOutputMaterial")
    bg = m_glow.node_tree.nodes.new("ShaderNodeBsdfPrincipled")
    bg.inputs["Base Color"].default_value = hex_lin("#FFB703")
    bg.inputs["Roughness"].default_value = 0.25
    bg.inputs["Emission Color"].default_value = hex_lin("#FFB703")
    bg.inputs["Emission Strength"].default_value = 1.8
    m_glow.node_tree.links.new(bg.outputs["BSDF"], og.inputs["Surface"])

    me = lod0.data
    g_idx = next(i for i, m in enumerate(me.materials) if m == m_glow)
    g_faces = [p.index for p in me.polygons if p.material_index == g_idx]
    me.materials.clear()
    me.materials.append(m_atlas)
    me.materials.append(m_glow)
    for p in me.polygons:
        p.material_index = 0
    for fi in g_faces:
        me.polygons[fi].material_index = 1
    for tm in (m_bark, m_leaf, m_moss):
        bpy.data.materials.remove(tm)
    me.color_attributes.remove(me.color_attributes["BakeData"])
    me.update()
    t_bake = time.perf_counter()

    # LOD1 & LOD2
    lods = [lod0]
    for dst_name, ratio in ((LOD1_NAME, 0.50), (LOD2_NAME, 0.25)):
        dup = lod0.copy()
        dup.data = lod0.data.copy()
        dup.name, dup.data.name = dst_name, f"MESH_{dst_name}"
        bpy.context.collection.objects.link(dup)
        bpy.ops.object.select_all(action="DESELECT")
        dup.select_set(True)
        bpy.context.view_layer.objects.active = dup
        mod = dup.modifiers.new("LodDecimate", "DECIMATE")
        mod.decimate_type, mod.ratio, mod.delimit = "COLLAPSE", ratio, {"MATERIAL"}
        bpy.ops.object.modifier_apply(modifier="LodDecimate")
        for v in dup.data.vertices:
            if v.co.z < 0.0:
                v.co.z = 0.0
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.delete_loose()
        bpy.ops.mesh.dissolve_degenerate()
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        bpy.ops.object.shade_smooth()
        lods.append(dup)
    bpy.ops.file.pack_all()
    t_lod = time.perf_counter()

    bpy.ops.wm.save_as_mainfile(filepath=str(blend_out), compress=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in lods:
        o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_out), use_selection=True, object_types={"MESH"},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        use_space_transform=True, bake_space_transform=True, axis_forward="-Z", axis_up="Y",
        mesh_smooth_type="FACE", use_mesh_modifiers=True, use_tspace=False, bake_anim=False,
    )
    t_exp = time.perf_counter()

    def tri_count(o):
        return sum(max(0, len(p.vertices) - 2) for p in o.data.polygons)

    res = {
        "build_lod0_ms": round((t_build - t0) * 1000.0, 2),
        "bake_and_collapse_ms": round((t_bake - t_build) * 1000.0, 2),
        "lod_gen_ms": round((t_lod - t_bake) * 1000.0, 2),
        "save_and_export_ms": round((t_exp - t_lod) * 1000.0, 2),
        "lod0_tris": tri_count(lods[0]),
        "lod1_tris": tri_count(lods[1]),
        "lod2_tris": tri_count(lods[2]),
        "mats": len(lods[0].data.materials),
        "fbx_bytes": fbx_out.stat().st_size,
        "blend_bytes": blend_out.stat().st_size,
        "albedo_bytes": alb_path.stat().st_size,
        "ao_bytes": ao_path.stat().st_size,
    }
    print("BPY_V3_RESULT " + json.dumps(res))


def main():
    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    ap = argparse.ArgumentParser()
    ap.add_argument("--fbx", required=True)
    ap.add_argument("--blend", required=True)
    ap.add_argument("--tex-dir", required=True)
    args = ap.parse_args(argv)
    build_tree_v3(pathlib.Path(args.fbx), pathlib.Path(args.blend), pathlib.Path(args.tex_dir))


if __name__ == "__main__":
    main()
