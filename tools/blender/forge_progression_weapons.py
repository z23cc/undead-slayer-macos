"""
Blender 5.2+ Headless Script: Forge ALL remaining 13 Progression 3D Weapons (wp_3 .. wp_15),
completing 100% of all 26 playable weapons in Undead Slayer macOS Remaster (wp_0 .. wp_25).

Generates dedicated 512x512 4-quadrant Forged Steel / Bronze / Blued-Steel / Leather-Wrap
PBR Albedo + Normal Atlas (wp_progression_atlas.png & NormalMaps/wp_progression_atlas_n.png),
exports all 13 FBX meshes with exact sub-2mm Unity local-space grip & AABB alignment,
and renders two clean multi-weapon studio EEVEE showcase sheets for visual QA.

Unity FBX axis mapping (axis_forward='-Z', axis_up='Y', bake_space_transform=True):
  Blender (0,0,0) -> Unity (0,0,0)  (exact hand grip pivot)
  Blender -Y      -> Unity +Z       (blade length toward tip)
  Blender +Z      -> Unity +Y       (cutting edge / width)
  Blender +X      -> Unity -X       (symmetric thickness)
"""

import math
import pathlib
import sys
import bmesh
import bpy
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True

ROOT = pathlib.Path(__file__).resolve().parent.parent.parent
OUT_MODELS_DIR = ROOT / "Assets/_Project/Art/Models/Weapons"
OUT_TEX_DIR = ROOT / "Assets/_Project/Art/Textures"
OUT_NMAP_DIR = OUT_TEX_DIR / "NormalMaps"
SCRATCH_DIR = pathlib.Path("/Users/duange/.gemini/antigravity/brain/5b85a02d-cf0a-4c89-86e4-86bdcb10e8cb/scratch/blender_weapons")


def save_rgb_png_via_blender(rgb_f, out_path: pathlib.Path):
    import numpy as np

    h, w, _ = rgb_f.shape
    flipped = np.flipud(np.clip(rgb_f, 0.0, 1.0))
    rgba = np.ones((h, w, 4), dtype=np.float32)
    rgba[:, :, :3] = flipped
    img = bpy.data.images.new(out_path.stem, width=w, height=h, alpha=False, float_buffer=False)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = str(out_path)
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def generate_progression_atlas():
    """
    512x512 4-quadrant Three Kingdoms Forged Armaments PBR Albedo + Normal Atlas:
      - Top-Left  ('steel'):     Hand-folded Han Damascus silver-steel with razor-honed specular edge
      - Top-Right ('bronze'):    Antique burnished war-bronze & gilded cloud-scroll relief
      - Bot-Left  ('darksteel'): Tempered blued-gunmetal high-tier steel with ice-silver bevel edge
      - Bot-Right ('wrap'):      Lacquered dark-walnut shaft & woven indigo/oxblood cord grip
    """
    import numpy as np

    S = 512
    H = S // 2
    alb = np.zeros((S, S, 3), dtype=np.float32)
    height = np.full((S, S), 0.5, dtype=np.float32)

    yy, xx = np.indices((H, H), dtype=np.float32)
    u = xx / float(H - 1)
    v = yy / float(H - 1)
    rng = np.random.default_rng(404)
    grain = rng.normal(0.0, 1.0, (H, H)).astype(np.float32)

    # 1. Top-Left (UV U 0..0.5, V 0.5..1.0): Folded Han Damascus Steel
    fold = np.sin(v * 58.0 + np.sin(u * 14.0) * 2.0) * 0.048 + grain * 0.012
    bevel = 0.72 + 0.24 * (np.abs(v * 2.0 - 1.0) ** 1.15) + fold
    fuller = np.exp(-((v - 0.5) / 0.11) ** 2)
    sv = np.clip(bevel - fuller * 0.14, 0.36, 0.98)
    alb[0:H, 0:H, 0] = np.clip(sv * 0.92, 0.0, 1.0)
    alb[0:H, 0:H, 1] = np.clip(sv * 0.95, 0.0, 1.0)
    alb[0:H, 0:H, 2] = np.clip(sv * 1.01, 0.0, 1.0)
    height[0:H, 0:H] = np.clip(0.56 - fuller * 0.24 + fold * 1.1, 0.0, 1.0)

    # 2. Top-Right (UV U 0.5..1.0, V 0.5..1.0): Burnished War-Bronze & Gilded Relief
    scroll = (
        np.sin(u * math.pi * 12.0) * np.cos(v * math.pi * 12.0) * 0.14
        + np.sin((u + v) * math.pi * 16.0) * 0.06
    )
    br = np.clip(0.74 + scroll + grain * 0.016, 0.38, 0.98)
    alb[0:H, H:S, 0] = np.clip(br * 1.02, 0.0, 1.0)
    alb[0:H, H:S, 1] = np.clip(br * 0.75, 0.0, 1.0)
    alb[0:H, H:S, 2] = np.clip(br * 0.28, 0.0, 1.0)
    height[0:H, H:S] = np.clip(0.5 + scroll * 1.7, 0.0, 1.0)

    # 3. Bot-Left (UV U 0..0.5, V 0..0.5): Tempered Blued-Gunmetal High-Tier Steel
    edge_gleam = np.clip((np.abs(v * 2.0 - 1.0) - 0.62) / 0.38, 0.0, 1.0)
    ripple = np.sin(u * 26.0 + np.cos(v * 18.0) * 1.5) * 0.04 + grain * 0.014
    dk = np.clip(0.30 + 0.16 * np.abs(v * 2.0 - 1.0) + ripple, 0.16, 0.56)
    alb[H:S, 0:H, 0] = np.clip(dk * 0.85 + edge_gleam * 0.52, 0.0, 1.0)
    alb[H:S, 0:H, 1] = np.clip(dk * 0.96 + edge_gleam * 0.58, 0.0, 1.0)
    alb[H:S, 0:H, 2] = np.clip(dk * 1.18 + edge_gleam * 0.62, 0.0, 1.0)
    height[H:S, 0:H] = np.clip(0.48 + edge_gleam * 0.28 + ripple * 1.2, 0.0, 1.0)

    # 4. Bot-Right (UV U 0.5..1.0, V 0..0.5): Dark Walnut Shaft & Cord Wrap
    weave = np.abs(np.sin((u + v) * math.pi * 10.0)) * 0.5 + np.abs(np.sin((u - v) * math.pi * 10.0)) * 0.5
    wood = np.sin(u * 65.0 + np.sin(v * 10.0) * 2.0) * 0.04
    alb[H:S, H:S, 0] = np.clip(0.24 + weave * 0.18 + wood, 0.08, 0.52)
    alb[H:S, H:S, 1] = np.clip(0.13 + weave * 0.10 + wood * 0.6, 0.05, 0.34)
    alb[H:S, H:S, 2] = np.clip(0.11 + weave * 0.11, 0.04, 0.32)
    height[H:S, H:S] = np.clip(0.28 + weave * 0.62, 0.0, 1.0)

    OUT_TEX_DIR.mkdir(parents=True, exist_ok=True)
    OUT_NMAP_DIR.mkdir(parents=True, exist_ok=True)
    alb_path = OUT_TEX_DIR / "wp_progression_atlas.png"
    save_rgb_png_via_blender(alb, alb_path)

    gy, gx = np.gradient(height)
    strength = 4.4
    nx = np.clip(-gx * strength, -0.85, 0.85)
    ny = np.clip(gy * strength, -0.85, 0.85)
    nz = np.sqrt(np.clip(1.0 - nx * nx - ny * ny, 0.1, 1.0))
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    nmap_f = np.empty((S, S, 3), dtype=np.float32)
    nmap_f[:, :, 0] = nx * inv * 0.5 + 0.5
    nmap_f[:, :, 1] = ny * inv * 0.5 + 0.5
    nmap_f[:, :, 2] = nz * inv * 0.5 + 0.5
    nmap_path = OUT_NMAP_DIR / "wp_progression_atlas_n.png"
    save_rgb_png_via_blender(nmap_f, nmap_path)
    print(f"[TEX] Saved progression atlas {alb_path.name} & {nmap_path.name}")
    return alb_path, nmap_path


def create_material(alb_path: pathlib.Path, nmap_path: pathlib.Path):
    mat = bpy.data.materials.new("wp_progression_atlas_mat")
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")

    tex_alb = nodes.new("ShaderNodeTexImage")
    tex_alb.image = bpy.data.images.load(str(alb_path))
    links.new(tex_alb.outputs["Color"], bsdf.inputs["Base Color"])

    tex_n = nodes.new("ShaderNodeTexImage")
    tex_n.image = bpy.data.images.load(str(nmap_path))
    tex_n.image.colorspace_settings.name = "Non-Color"
    nmap_node = nodes.new("ShaderNodeNormalMap")
    nmap_node.inputs["Strength"].default_value = 0.85
    links.new(tex_n.outputs["Color"], nmap_node.inputs["Color"])
    links.new(nmap_node.outputs["Normal"], bsdf.inputs["Normal"])

    bsdf.inputs["Metallic"].default_value = 0.74
    bsdf.inputs["Roughness"].default_value = 0.27
    return mat


def assign_uv(bm, faces, quadrant: str):
    uv_layer = bm.loops.layers.uv.verify()
    u0, u1, v0, v1 = {
        "steel":     (0.04, 0.46, 0.54, 0.96),
        "bronze":    (0.54, 0.96, 0.54, 0.96),
        "darksteel": (0.04, 0.46, 0.04, 0.46),
        "wrap":      (0.54, 0.96, 0.04, 0.46),
    }[quadrant]
    valid = [f for f in faces if f.is_valid]
    ys = [l.vert.co.y for f in valid for l in f.loops]
    zs = [l.vert.co.z for f in valid for l in f.loops]
    if not ys:
        return
    ymin, ymax = min(ys), max(ys)
    zmin, zmax = min(zs), max(zs)
    yr, zr = max(ymax - ymin, 1e-5), max(zmax - zmin, 1e-5)
    for f in valid:
        for l in f.loops:
            l[uv_layer].uv = (
                u0 + ((l.vert.co.y - ymin) / yr) * (u1 - u0),
                v0 + ((l.vert.co.z - zmin) / zr) * (v1 - v0),
            )


def add_loft(bm, rings, cap_start=True, cap_end=True):
    faces = []
    vrings = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(vrings[0])
    for i in range(len(vrings) - 1):
        r0, r1 = vrings[i], vrings[i + 1]
        for j in range(n):
            jn = (j + 1) % n
            try:
                faces.append(bm.faces.new((r0[j], r0[jn], r1[jn], r1[j])))
            except ValueError:
                pass
    if cap_start and len(vrings[0]) >= 3:
        try:
            faces.append(bm.faces.new(list(reversed(vrings[0]))))
        except ValueError:
            pass
    if cap_end and len(vrings[-1]) >= 3:
        try:
            faces.append(bm.faces.new(vrings[-1]))
        except ValueError:
            pass
    return faces


def add_shaft(bm, y_start, y_end, rx, rz, segs=8, bulge=0.0):
    steps = 5
    rings = []
    for i in range(steps + 1):
        t = i / steps
        y = y_start + (y_end - y_start) * t
        s = 1.0 + bulge * math.sin(t * math.pi)
        ring = []
        for k in range(segs):
            a = 2.0 * math.pi * k / segs
            ring.append((math.cos(a) * rx * s, y, math.sin(a) * rz * s))
        rings.append(ring)
    return add_loft(bm, rings)


def add_blade_strip(bm, profile):
    """profile: list of (y, z_bot, z_mid, z_top, half_x_spine, half_x_mid)"""
    rings = []
    for y, zb, zm, zt, hxs, hxm in profile:
        rings.append([
            (0.0,  y, zb),
            (hxm,  y, zm),
            (hxs,  y, zt),
            (0.0,  y, zt + 0.0005),
            (-hxs, y, zt),
            (-hxm, y, zm),
        ])
    return add_loft(bm, rings)


def add_double_edge_blade(bm, profile):
    """Symmetrical double-edged blade: list of (y, half_z, half_x_center)"""
    rings = []
    for y, hz, hx in profile:
        rings.append([
            (0.0,  y, -hz),
            (hx,   y, 0.0),
            (0.0,  y, hz),
            (-hx,  y, 0.0),
        ])
    return add_loft(bm, rings)


def add_crossguard_wing(bm, y_c, half_y, half_x, z_bot, z_top, sweep_y=0.0):
    rings = [
        [(0.0, y_c + sweep_y, z_bot), (half_x * 0.55, y_c + sweep_y + half_y * 0.5, z_bot), (0.0, y_c + sweep_y + half_y, z_bot), (-half_x * 0.55, y_c + sweep_y + half_y * 0.5, z_bot)],
        [(0.0, y_c - half_y, (z_bot + z_top) * 0.5), (half_x, y_c, (z_bot + z_top) * 0.5), (0.0, y_c + half_y, (z_bot + z_top) * 0.5), (-half_x, y_c, (z_bot + z_top) * 0.5)],
        [(0.0, y_c - sweep_y, z_top), (half_x * 0.55, y_c - sweep_y + half_y * 0.5, z_top), (0.0, y_c - sweep_y + half_y, z_top), (-half_x * 0.55, y_c - sweep_y + half_y * 0.5, z_top)],
    ]
    return add_loft(bm, rings)


def finalize(bm, name, mat):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = False
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


# ==============================================================================
# 13 PROGRESSION WEAPONS (wp_3 .. wp_15)
# ==============================================================================

def build_wp3_slashing_sword(mat):
    """wp_3 (锐刀 / Slashing Sword): Unity Z=[-0.029,+0.157] Y=[-0.010,+0.015]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.024, -0.022, 0.0028, 0.0034, bulge=0.14), "wrap")
    assign_uv(bm, add_shaft(bm, 0.029, 0.023, 0.0044, 0.0056, segs=8), "bronze")
    assign_uv(bm, add_crossguard_wing(bm, -0.024, 0.0045, 0.0048, -0.010, 0.014, sweep_y=-0.006), "bronze")
    prof = [
        (-0.025, -0.0042, 0.0005, 0.0058, 0.0025, 0.0032),
        (-0.062, -0.0050, 0.0012, 0.0080, 0.0023, 0.0031),
        (-0.105, -0.0055, 0.0032, 0.0118, 0.0020, 0.0028),
        (-0.135, -0.0015, 0.0072, 0.0148, 0.0015, 0.0022),
        (-0.149,  0.0048, 0.0098, 0.0135, 0.0009, 0.0013),
        (-0.157,  0.0108, 0.0112, 0.0116, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, prof), "steel")
    return finalize(bm, "wp_3_hd", mat)


def build_wp4_falchion(mat):
    """wp_4 (柳叶刀 / Willow-Leaf Dual Sabre): Unity Z=[-0.041,+0.115] Y=[-0.013,+0.014]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.033, -0.018, 0.0030, 0.0036, bulge=0.12), "wrap")
    assign_uv(bm, add_shaft(bm, 0.040, 0.032, 0.0050, 0.0060, segs=8), "bronze")
    assign_uv(bm, add_shaft(bm, -0.016, -0.022, 0.0062, 0.0128, segs=10), "bronze")
    prof = [
        (-0.022, -0.0045, 0.0005, 0.0062, 0.0024, 0.0032),
        (-0.052, -0.0058, 0.0015, 0.0092, 0.0022, 0.0030),
        (-0.084, -0.0048, 0.0042, 0.0136, 0.0019, 0.0026),
        (-0.103,  0.0002, 0.0075, 0.0138, 0.0012, 0.0018),
        (-0.115,  0.0092, 0.0096, 0.0100, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, prof), "steel")
    return finalize(bm, "wp_4_hd", mat)


def build_wp5_cross_spear(mat):
    """wp_5 (十字阴矛 / Long Silver Cross-Spear): Unity Z=[-0.050,+0.196] Y=[-0.029,+0.029]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.044, -0.118, 0.0034, 0.0034, segs=8), "wrap")
    assign_uv(bm, add_shaft(bm, 0.050, 0.042, 0.0044, 0.0044, segs=8), "bronze")
    assign_uv(bm, add_shaft(bm, -0.114, -0.130, 0.0048, 0.0056, segs=8), "bronze")
    spear = [
        (-0.128, 0.0055, 0.0040),
        (-0.145, 0.0108, 0.0044),
        (-0.172, 0.0065, 0.0028),
        (-0.195, 0.0004, 0.0004),
    ]
    assign_uv(bm, add_double_edge_blade(bm, spear), "steel")
    for sign in (1.0, -1.0):
        hook = [
            (-0.128, sign * 0.004, sign * 0.006, sign * 0.009, 0.0022, 0.0026),
            (-0.133, sign * 0.012, sign * 0.016, sign * 0.021, 0.0018, 0.0022),
            (-0.144, sign * 0.022, sign * 0.025, sign * 0.028, 0.0011, 0.0014),
            (-0.154, sign * 0.0282, sign * 0.0286, sign * 0.029, 0.0002, 0.0003),
        ]
        if sign < 0:
            hook = [(y, zt, zm, zb, hx1, hx2) for (y, zb, zm, zt, hx1, hx2) in hook]
        assign_uv(bm, add_blade_strip(bm, hook), "steel")
    return finalize(bm, "wp_5_hd", mat)


def build_wp6_royal_blade(mat):
    """wp_6 (破天剑 / Royal Heavy Broadsword): Unity Z=[-0.020,+0.149] Y=[-0.021,+0.030]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.016, -0.022, 0.0025, 0.0035, bulge=0.14), "wrap")
    assign_uv(bm, add_shaft(bm, 0.020, 0.015, 0.0032, 0.0060, segs=8), "bronze")
    assign_uv(bm, add_crossguard_wing(bm, -0.024, 0.005, 0.0032, -0.020, 0.016, sweep_y=-0.006), "bronze")
    # Heavy notched Dadao cleaver-blade widening dramatically toward swept razor tip
    prof = [
        (-0.026, -0.0065, 0.002, 0.0105, 0.0025, 0.0030),
        (-0.062, -0.0072, 0.005, 0.0165, 0.0023, 0.0029),
        (-0.102, -0.0078, 0.009, 0.0245, 0.0020, 0.0027),
        (-0.128, -0.0035, 0.014, 0.0298, 0.0016, 0.0022),
        (-0.141,  0.0065, 0.017, 0.0265, 0.0010, 0.0014),
        (-0.149,  0.0168, 0.0172, 0.0176, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, prof), "darksteel")
    # Sleek inlaid gilded spine collar near base (flush, never bulky)
    ridge = [
        (-0.027, -0.0072, -0.0055, -0.0035, 0.0026, 0.0028),
        (-0.072, -0.0080, -0.0065, -0.0045, 0.0023, 0.0025),
        (-0.088, -0.0075, -0.0070, -0.0064, 0.0012, 0.0014),
    ]
    assign_uv(bm, add_blade_strip(bm, ridge), "bronze")
    return finalize(bm, "wp_6_hd", mat)


def build_wp7_gongfu_blade(mat):
    """wp_7 (洪儒烨刀 / Dual Butterfly War-Knife): Unity Z=[-0.020,+0.081] Y=[-0.018,+0.009]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.016, -0.016, 0.0028, 0.0035, bulge=0.10), "wrap")
    assign_uv(bm, add_shaft(bm, 0.020, 0.015, 0.0042, 0.0050, segs=8), "bronze")
    bow = [
        (0.014, -0.005, -0.008, -0.010, 0.0022, 0.0028),
        (0.000, -0.014, -0.016, -0.018, 0.0020, 0.0026),
        (-0.018, -0.012, -0.014, -0.016, 0.0022, 0.0028),
        (-0.022, -0.003,  0.002,  0.008, 0.0024, 0.0030),
    ]
    assign_uv(bm, add_blade_strip(bm, bow), "bronze")
    prof = [
        (-0.022, -0.010, -0.002, 0.0072, 0.0025, 0.0034),
        (-0.046, -0.013, -0.003, 0.0088, 0.0023, 0.0031),
        (-0.066, -0.013, -0.002, 0.0082, 0.0017, 0.0024),
        (-0.075, -0.006,  0.000, 0.0060, 0.0010, 0.0014),
        (-0.081,  0.0020, 0.0024, 0.0028, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, prof), "steel")
    return finalize(bm, "wp_7_hd", mat)


def build_wp8_serpent_spear(mat):
    """wp_8 (蛇矛 / Zhang Fei 丈八蛇矛 Serpent Spear): Unity Z=[-0.061,+0.271] Y=[-0.016,+0.016]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.052, -0.152, 0.0036, 0.0036, segs=8), "wrap")
    assign_uv(bm, add_shaft(bm, 0.061, 0.050, 0.0046, 0.0046, segs=8), "bronze")
    assign_uv(bm, add_shaft(bm, -0.146, -0.166, 0.0054, 0.0068, segs=8, bulge=0.25), "bronze")
    # Undulating 3-wave serpent tongue spearhead converging to needle point
    rings = []
    steps = 18
    for i in range(steps + 1):
        t = i / steps
        y = -0.164 - t * 0.107
        wave = math.sin(t * math.pi * 3.0) * 0.0105 * (1.0 - 0.65 * t)
        hz = (0.0072 * (1.0 - 0.94 * t)) + 0.0003
        hx = (0.0038 * (1.0 - 0.92 * t)) + 0.00025
        rings.append([
            (0.0, y, wave - hz),
            (hx,  y, wave),
            (0.0, y, wave + hz),
            (-hx, y, wave),
        ])
    assign_uv(bm, add_loft(bm, rings), "darksteel")
    return finalize(bm, "wp_8_hd", mat)


def build_wp9_zhanmadao(mat):
    """wp_9 (斩马刀 / Anti-Cavalry Zhanmadao): Unity Z=[-0.025,+0.137] Y=[-0.011,+0.022]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.020, -0.020, 0.0020, 0.0030, bulge=0.10), "wrap")
    assign_uv(bm, add_shaft(bm, 0.025, 0.019, 0.0024, 0.0048, segs=8), "bronze")
    assign_uv(bm, add_crossguard_wing(bm, -0.022, 0.004, 0.0024, -0.011, 0.014, sweep_y=-0.004), "bronze")
    prof = [
        (-0.024, -0.0045, 0.001, 0.0068, 0.0018, 0.0022),
        (-0.062, -0.0040, 0.0035, 0.0112, 0.0018, 0.0022),
        (-0.100, -0.0020, 0.0075, 0.0185, 0.0016, 0.0020),
        (-0.122,  0.0025, 0.0115, 0.0218, 0.0013, 0.0017),
        (-0.131,  0.0092, 0.0145, 0.0195, 0.0008, 0.0011),
        (-0.137,  0.0156, 0.0160, 0.0164, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, prof), "steel")
    return finalize(bm, "wp_9_hd", mat)


def build_wp10_twin_iron_ji(mat):
    """wp_10 (铁戟 / Dual Twin-Crescent Iron Ji): Unity Z=[-0.026,+0.071] Y=[-0.037,+0.035]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.020, -0.044, 0.0032, 0.0034, segs=8), "wrap")
    assign_uv(bm, add_shaft(bm, 0.026, 0.019, 0.0046, 0.0048, segs=8), "bronze")
    assign_uv(bm, add_shaft(bm, -0.038, -0.050, 0.0052, 0.0065, segs=8), "bronze")
    tip = [
        (-0.046, 0.0060, 0.0038),
        (-0.058, 0.0072, 0.0034),
        (-0.071, 0.0004, 0.0004),
    ]
    assign_uv(bm, add_double_edge_blade(bm, tip), "darksteel")
    for sign in (1.0, -1.0):
        wing = [
            (-0.038, sign * 0.005, sign * 0.010, sign * 0.015, 0.0026, 0.0032),
            (-0.045, sign * 0.015, sign * 0.023, sign * 0.030, 0.0022, 0.0028),
            (-0.058, sign * 0.025, sign * 0.031, sign * 0.035, 0.0014, 0.0020),
            (-0.068, sign * 0.0332, sign * 0.0338, sign * 0.0342, 0.0002, 0.0003),
        ]
        if sign < 0:
            wing = [(y, zt, zm, zb, hx1, hx2) for (y, zb, zm, zt, hx1, hx2) in wing]
        assign_uv(bm, add_blade_strip(bm, wing), "steel")
    return finalize(bm, "wp_10_hd", mat)


def build_wp11_guandao(mat):
    """wp_11 (偃月刀 / Green Dragon Crescent Guandao): Unity Z=[-0.061,+0.262] Y=[-0.016,+0.029]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.050, -0.146, 0.0038, 0.0038, segs=8), "wrap")
    butt = [
        (0.048, 0.0048, 0.0044),
        (0.061, 0.0004, 0.0004),
    ]
    assign_uv(bm, add_double_edge_blade(bm, butt), "bronze")
    assign_uv(bm, add_shaft(bm, -0.140, -0.162, 0.0056, 0.0085, segs=8, bulge=0.26), "bronze")
    # Sweeping heavy crescent Guan Dao blade with dorsal hook notch & sharp upturned tip
    prof = [
        (-0.158, -0.007, 0.002, 0.011, 0.0030, 0.0038),
        (-0.184, -0.009, 0.005, 0.0185, 0.0028, 0.0036),
        (-0.212, -0.012, 0.008, 0.0255, 0.0026, 0.0033),
        (-0.236, -0.014, 0.010, 0.0288, 0.0020, 0.0027),
        (-0.251, -0.002, 0.013, 0.0240, 0.0012, 0.0017),
        (-0.262,  0.0132, 0.0136, 0.0140, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, prof), "darksteel")
    # Sleek dorsal spine bronze hook ornament (flush & sculpted)
    trim = [
        (-0.160, -0.0085, -0.0068, -0.0048, 0.0031, 0.0034),
        (-0.208, -0.0130, -0.0112, -0.0090, 0.0025, 0.0028),
        (-0.224, -0.0155, -0.0142, -0.0125, 0.0016, 0.0019),
    ]
    assign_uv(bm, add_blade_strip(bm, trim), "bronze")
    return finalize(bm, "wp_11_hd", mat)


def build_wp12_scimitar_jian(mat):
    """wp_12 (蕨手刀 / Imperial Warabite Jian): Unity Z=[-0.044,+0.150] Y=[-0.016,+0.016]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.036, -0.020, 0.0022, 0.0028, bulge=0.14), "wrap")
    assign_uv(bm, add_shaft(bm, 0.044, 0.035, 0.0030, 0.0068, segs=8), "bronze")
    assign_uv(bm, add_crossguard_wing(bm, -0.022, 0.005, 0.0030, -0.016, 0.016, sweep_y=-0.006), "bronze")
    blade = [
        (-0.025, 0.0090, 0.0028),
        (-0.070, 0.0085, 0.0027),
        (-0.122, 0.0072, 0.0023),
        (-0.140, 0.0046, 0.0015),
        (-0.150, 0.0003, 0.0003),
    ]
    assign_uv(bm, add_double_edge_blade(bm, blade), "darksteel")
    return finalize(bm, "wp_12_hd", mat)


def build_wp13_crescent_dual(mat):
    """wp_13 (半月刀 / Twin Half-Moon Sabre): Unity Z=[-0.030,+0.099] Y=[-0.021,+0.017]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.024, -0.016, 0.0028, 0.0034, bulge=0.12), "wrap")
    assign_uv(bm, add_shaft(bm, 0.030, 0.023, 0.0042, 0.0052, segs=8), "bronze")
    assign_uv(bm, add_crossguard_wing(bm, -0.018, 0.0045, 0.0044, -0.020, 0.016, sweep_y=-0.008), "bronze")
    prof = [
        (-0.020, -0.007, 0.000, 0.0072, 0.0026, 0.0034),
        (-0.048, -0.011, -0.001, 0.0095, 0.0024, 0.0031),
        (-0.076, -0.012, 0.000, 0.0140, 0.0019, 0.0026),
        (-0.091, -0.003, 0.006, 0.0162, 0.0012, 0.0017),
        (-0.099,  0.0098, 0.0102, 0.0106, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, prof), "darksteel")
    return finalize(bm, "wp_13_hd", mat)


def build_wp14_painted_halberd(mat):
    """wp_14 (画戟 / Painted Sky Halberd): Unity Z=[-0.044,+0.164] Y=[-0.019,+0.008]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.038, -0.104, 0.0028, 0.0030, segs=8), "wrap")
    assign_uv(bm, add_shaft(bm, 0.044, 0.036, 0.0036, 0.0038, segs=8), "bronze")
    assign_uv(bm, add_shaft(bm, -0.100, -0.114, 0.0040, 0.0048, segs=8), "bronze")
    spear = [
        (-0.112, 0.0048, 0.0032),
        (-0.132, 0.0074, 0.0032),
        (-0.152, 0.0042, 0.0022),
        (-0.164, 0.0003, 0.0003),
    ]
    assign_uv(bm, add_double_edge_blade(bm, spear), "steel")
    moon = [
        (-0.106, -0.011, -0.007, -0.003, 0.0022, 0.0028),
        (-0.118, -0.0188, -0.013, -0.005, 0.0020, 0.0026),
        (-0.136, -0.0172, -0.011, -0.005, 0.0014, 0.0019),
        (-0.148, -0.0085, -0.0080, -0.0075, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, moon), "darksteel")
    return finalize(bm, "wp_14_hd", mat)


def build_wp15_gichun_sword(mat):
    """wp_15 (气天剑 / Gichun Supreme Imperial Sword): Unity Z=[-0.034,+0.164] Y=[-0.018,+0.020]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.026, -0.022, 0.0030, 0.0036, bulge=0.15), "wrap")
    # Diamond gilded pommel
    pommel = [
        (0.025, 0.0052, 0.0042),
        (0.030, 0.0070, 0.0048),
        (0.034, 0.0018, 0.0018),
    ]
    assign_uv(bm, add_double_edge_blade(bm, pommel), "bronze")
    # Layered winged imperial lotus crossguard
    assign_uv(bm, add_crossguard_wing(bm, -0.024, 0.006, 0.0048, -0.018, 0.020, sweep_y=-0.008), "bronze")
    # Supreme double-edged broad imperial Jian with central gilded fuller ridge
    blade = [
        (-0.028, 0.0115, 0.0044),
        (-0.068, 0.0110, 0.0042),
        (-0.118, 0.0098, 0.0036),
        (-0.146, 0.0072, 0.0026),
        (-0.164, 0.0006, 0.0006),
    ]
    assign_uv(bm, add_double_edge_blade(bm, blade), "steel")
    # Central dark-steel fuller ornament
    fuller = [
        (-0.032, 0.0042, 0.0048),
        (-0.120, 0.0030, 0.0039),
        (-0.136, 0.0006, 0.0010),
    ]
    assign_uv(bm, add_double_edge_blade(bm, fuller), "bronze")
    return finalize(bm, "wp_15_hd", mat)


def export_fbx(obj, out_path: pathlib.Path):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=str(out_path),
        use_selection=True,
        apply_unit_scale=True,
        global_scale=1.0,
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        path_mode="AUTO",
    )
    tris = len(obj.data.polygons)
    print(f"[FBX] Exported {out_path.name} ({tris} tris)")


def render_gallery(objs, title_slug: str):
    """Render all given weapon objects arrayed vertically in a clean studio EEVEE rack."""
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 760
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("StudioWorld_" + title_slug)
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.045, 0.048, 0.062, 1.0)
        bg.inputs[1].default_value = 1.1

    # Arrange weapons side-by-side showing FULL broadside hero silhouette!
    # Local -Y (blade length) -> World +Z via X=-90; Local +Z (blade edge width) -> World +X via Z=+82 (slight 3/4 bevel catch!)
    n = len(objs)
    spacing = 0.068 if n > 5 else 0.095
    saved_locs = []
    saved_rots = []
    min_z, max_z = 999.0, -999.0
    for i, obj in enumerate(objs):
        saved_locs.append(obj.location.copy())
        saved_rots.append(obj.rotation_euler.copy())
        x = (i - (n - 1) * 0.5) * spacing
        obj.rotation_euler = (math.radians(-90.0), 0.0, math.radians(78.0))
        obj.location = (x, 0.0, 0.0)
        bpy.context.view_layer.update()
        for v in obj.bound_box:
            wz = (obj.matrix_world @ Vector(v)).z
            min_z = min(min_z, wz)
            max_z = max(max_z, wz)

    mid_z = (min_z + max_z) * 0.5
    span_z = max(max_z - min_z, 0.12)
    span_x = max(n * spacing + 0.06, 0.28)
    aspect = scene.render.resolution_x / float(scene.render.resolution_y)
    ortho_scale = max(span_x, span_z * aspect * 1.18)

    # Studio 3-point lighting
    lights = []
    for name, loc, energy, color in [
        ("Key_" + title_slug,   (0.45, -0.65, mid_z + 0.45), 42.0, (1.0, 0.94, 0.86)),
        ("Rim_" + title_slug,   (-0.55, 0.55, mid_z + 0.35), 30.0, (0.55, 0.80, 1.0)),
        ("Fill_" + title_slug,  (0.0, -0.55, mid_z - 0.30), 12.0, (1.0, 0.78, 0.58)),
    ]:
        ldata = bpy.data.lights.new(name, type="AREA")
        ldata.energy = energy
        ldata.size = 0.60
        ldata.color = color
        lobj = bpy.data.objects.new(name, ldata)
        bpy.context.collection.objects.link(lobj)
        lobj.location = loc
        direction = Vector((0.0, 0.0, mid_z)) - lobj.location
        lobj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        lights.append(lobj)

    cam_data = bpy.data.cameras.new("Cam_" + title_slug)
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = ortho_scale
    cam_obj = bpy.data.objects.new("Cam_" + title_slug, cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -0.80, mid_z)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    scene.camera = cam_obj

    SCRATCH_DIR.mkdir(parents=True, exist_ok=True)
    out_png = SCRATCH_DIR / f"{title_slug}.png"
    scene.render.filepath = str(out_png)
    bpy.ops.render.render(write_still=True)
    print(f"[PREVIEW] Rendered {out_png}")

    # Restore & clean lights/cam
    for obj, loc, rot in zip(objs, saved_locs, saved_rots):
        obj.location = loc
        obj.rotation_euler = rot
    for l in lights:
        bpy.data.objects.remove(l, do_unlink=True)
    bpy.data.objects.remove(cam_obj, do_unlink=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    OUT_MODELS_DIR.mkdir(parents=True, exist_ok=True)

    alb_path, nmap_path = generate_progression_atlas()
    mat = create_material(alb_path, nmap_path)

    builders = [
        ("wp_3_hd",  build_wp3_slashing_sword),
        ("wp_4_hd",  build_wp4_falchion),
        ("wp_5_hd",  build_wp5_cross_spear),
        ("wp_6_hd",  build_wp6_royal_blade),
        ("wp_7_hd",  build_wp7_gongfu_blade),
        ("wp_8_hd",  build_wp8_serpent_spear),
        ("wp_9_hd",  build_wp9_zhanmadao),
        ("wp_10_hd", build_wp10_twin_iron_ji),
        ("wp_11_hd", build_wp11_guandao),
        ("wp_12_hd", build_wp12_scimitar_jian),
        ("wp_13_hd", build_wp13_crescent_dual),
        ("wp_14_hd", build_wp14_painted_halberd),
        ("wp_15_hd", build_wp15_gichun_sword),
    ]

    built = []
    for name, fn in builders:
        obj = fn(mat)
        export_fbx(obj, OUT_MODELS_DIR / f"{name}.fbx")
        built.append(obj)

    # Render two grouped EEVEE armory showcase sheets:
    # Sheet A: Blades & Dual Blades (wp_3, 4, 6, 7, 9, 12, 13, 15)
    # Sheet B: Polearms & Halberds (wp_5, 8, 10, 11, 14)
    by_name = {o.name: o for o in built}
    group_a = [by_name[k] for k in ("wp_3_hd", "wp_4_hd", "wp_6_hd", "wp_7_hd", "wp_9_hd", "wp_12_hd", "wp_13_hd", "wp_15_hd")]
    group_b = [by_name[k] for k in ("wp_5_hd", "wp_8_hd", "wp_10_hd", "wp_11_hd", "wp_14_hd")]

    for o in built:
        o.hide_render = True
    for o in group_a:
        o.hide_render = False
    render_gallery(group_a, "preview_wp_prog_blades")

    for o in built:
        o.hide_render = True
    for o in group_b:
        o.hide_render = False
    render_gallery(group_b, "preview_wp_prog_polearms")

    print("[DONE] All 13 progression weapons forged, exported to FBX, and visually previewed!")


if __name__ == "__main__":
    main()
