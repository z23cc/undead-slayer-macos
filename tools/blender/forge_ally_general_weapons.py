"""
Blender 5.2+ Headless Script: Forge ALL 8 Mesh-Based Ally General 3D Weapons
(wp_general1, 2, 3, 4, 6, 7, 8, and wp_general_staff; wp_general5 is an unarmed
fist TrailRenderer with no mesh and is intentionally untouched).

Completes 34 / 34 (100%) of EVERY 3D weapon mesh across the entire game!
Generates dedicated 512x512 4-quadrant Royal Ally Armaments PBR Albedo + Normal Atlas
(wp_general_atlas.png & NormalMaps/wp_general_atlas_n.png) in Polished Silver,
Imperial Gold Filigree, Jade-Tempered Steel, and Crimson Lacquer Wrap, exports all
8 FBX meshes with sub-2mm Unity local-space grip & AABB alignment, and renders a
studio EEVEE showcase sheet (preview_wp_generals_8.png).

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
from mathutils import Vector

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


def generate_general_atlas():
    """
    512x512 4-quadrant Royal Ally General Armaments PBR Albedo + Normal Atlas:
      - Top-Left  ('silver'): Polished mirror silver-steel with bright bevel sheen
      - Top-Right ('gold'):   Ornate royal gold filigree & carved dragon-ring relief
      - Bot-Left  ('jade'):   Emerald-jade tempered spirit-steel with pale celadon cutting edge
      - Bot-Right ('wrap'):   Crimson-lacquered war-shaft & dark silk cord grip
    """
    import numpy as np

    S = 512
    H = S // 2
    alb = np.zeros((S, S, 3), dtype=np.float32)
    height = np.full((S, S), 0.5, dtype=np.float32)

    yy, xx = np.indices((H, H), dtype=np.float32)
    u = xx / float(H - 1)
    v = yy / float(H - 1)
    rng = np.random.default_rng(888)
    grain = rng.normal(0.0, 1.0, (H, H)).astype(np.float32)

    # 1. Top-Left: Mirror Silver-Steel
    dam = np.sin(v * 64.0 + np.sin(u * 16.0) * 2.1) * 0.045 + grain * 0.011
    sv = np.clip(0.76 + 0.22 * (np.abs(v * 2.0 - 1.0) ** 1.1) + dam, 0.40, 0.99)
    alb[0:H, 0:H, 0] = np.clip(sv * 0.93, 0.0, 1.0)
    alb[0:H, 0:H, 1] = np.clip(sv * 0.96, 0.0, 1.0)
    alb[0:H, 0:H, 2] = np.clip(sv * 1.02, 0.0, 1.0)
    height[0:H, 0:H] = np.clip(0.55 + dam * 1.15, 0.0, 1.0)

    # 2. Top-Right: Royal Gold Filigree
    fil = np.sin(u * math.pi * 14.0) * np.sin(v * math.pi * 14.0) * 0.15 + np.cos((u - v) * math.pi * 16.0) * 0.06
    g = np.clip(0.79 + fil + grain * 0.014, 0.42, 1.0)
    alb[0:H, H:S, 0] = np.clip(g * 1.04, 0.0, 1.0)
    alb[0:H, H:S, 1] = np.clip(g * 0.78, 0.0, 1.0)
    alb[0:H, H:S, 2] = np.clip(g * 0.20, 0.0, 1.0)
    height[0:H, H:S] = np.clip(0.5 + fil * 1.85, 0.0, 1.0)

    # 3. Bot-Left: Jade-Tempered Spirit Steel
    edge = np.clip((np.abs(v * 2.0 - 1.0) - 0.58) / 0.42, 0.0, 1.0)
    swirl = np.sin(u * 22.0 + np.cos(v * 16.0) * 1.8) * 0.05 + grain * 0.012
    jd = np.clip(0.28 + 0.18 * np.abs(v * 2.0 - 1.0) + swirl, 0.14, 0.54)
    alb[H:S, 0:H, 0] = np.clip(jd * 0.52 + edge * 0.56, 0.0, 1.0)
    alb[H:S, 0:H, 1] = np.clip(jd * 1.06 + edge * 0.62, 0.0, 1.0)
    alb[H:S, 0:H, 2] = np.clip(jd * 0.92 + edge * 0.56, 0.0, 1.0)
    height[H:S, 0:H] = np.clip(0.50 + edge * 0.26 + swirl * 1.1, 0.0, 1.0)

    # 4. Bot-Right: Crimson Lacquer & Dark Cord Wrap
    braid = np.abs(np.sin((u + v) * math.pi * 11.0)) * 0.5 + np.abs(np.sin((u - v) * math.pi * 11.0)) * 0.5
    alb[H:S, H:S, 0] = np.clip(0.32 + braid * 0.30, 0.10, 0.68)
    alb[H:S, H:S, 1] = np.clip(0.08 + braid * 0.10, 0.04, 0.28)
    alb[H:S, H:S, 2] = np.clip(0.09 + braid * 0.10, 0.04, 0.28)
    height[H:S, H:S] = np.clip(0.26 + braid * 0.66, 0.0, 1.0)

    OUT_TEX_DIR.mkdir(parents=True, exist_ok=True)
    OUT_NMAP_DIR.mkdir(parents=True, exist_ok=True)
    alb_path = OUT_TEX_DIR / "wp_general_atlas.png"
    save_rgb_png_via_blender(alb, alb_path)

    gy, gx = np.gradient(height)
    strength = 4.5
    nx = np.clip(-gx * strength, -0.85, 0.85)
    ny = np.clip(gy * strength, -0.85, 0.85)
    nz = np.sqrt(np.clip(1.0 - nx * nx - ny * ny, 0.1, 1.0))
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    nmap_f = np.empty((S, S, 3), dtype=np.float32)
    nmap_f[:, :, 0] = nx * inv * 0.5 + 0.5
    nmap_f[:, :, 1] = ny * inv * 0.5 + 0.5
    nmap_f[:, :, 2] = nz * inv * 0.5 + 0.5
    nmap_path = OUT_NMAP_DIR / "wp_general_atlas_n.png"
    save_rgb_png_via_blender(nmap_f, nmap_path)
    print(f"[TEX] Saved general atlas {alb_path.name} & {nmap_path.name}")
    return alb_path, nmap_path


def create_material(alb_path: pathlib.Path, nmap_path: pathlib.Path):
    mat = bpy.data.materials.new("wp_general_atlas_mat")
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
    nmap_node.inputs["Strength"].default_value = 0.88
    links.new(tex_n.outputs["Color"], nmap_node.inputs["Color"])
    links.new(nmap_node.outputs["Normal"], bsdf.inputs["Normal"])

    bsdf.inputs["Metallic"].default_value = 0.76
    bsdf.inputs["Roughness"].default_value = 0.25
    return mat


def assign_uv(bm, faces, quadrant: str):
    uv_layer = bm.loops.layers.uv.verify()
    u0, u1, v0, v1 = {
        "silver": (0.04, 0.46, 0.54, 0.96),
        "gold":   (0.54, 0.96, 0.54, 0.96),
        "jade":   (0.04, 0.46, 0.04, 0.46),
        "wrap":   (0.54, 0.96, 0.04, 0.46),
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
    rings = []
    for y, zb, zm, zt, hxs, hxm in profile:
        rings.append([
            (0.0,  y, zb),
            (hxm,  y, zm),
            (hxs,  y, zt),
            (0.0,  y, zt + 0.0004),
            (-hxs, y, zt),
            (-hxm, y, zm),
        ])
    return add_loft(bm, rings)


def add_double_edge_blade(bm, profile):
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
# 8 MESH-BASED ALLY GENERAL WEAPONS (wp_general1..4, 6..8, staff)
# ==============================================================================

def build_wp_general1(mat):
    """wp_general1 (dual_n04 — Twin Dragon-Claw Katar): X=[-0.027,+0.027] Y=[-0.027,+0.007] Z=[-0.025,+0.090]"""
    bm = bmesh.new()
    # Horizontal fist-grip crossbar inside katar frame
    assign_uv(bm, add_shaft(bm, 0.018, -0.014, 0.0045, 0.0045, segs=8), "wrap")
    assign_uv(bm, add_shaft(bm, 0.025, 0.017, 0.0062, 0.0052, segs=8), "gold")
    # Underslung curved knuckle-bar guard down to -Z=-0.026
    guard = [
        (0.016, -0.006, -0.009, -0.012, 0.0040, 0.0048),
        (0.000, -0.026, -0.023, -0.019, 0.0055, 0.0065),
        (-0.020, -0.018, -0.012, -0.005, 0.0080, 0.0095),
    ]
    assign_uv(bm, add_blade_strip(bm, guard), "gold")
    # Central punch-dagger spike
    center = [
        (-0.016, 0.0062, 0.0068),
        (-0.048, 0.0055, 0.0054),
        (-0.075, 0.0036, 0.0034),
        (-0.090, 0.0003, 0.0003),
    ]
    assign_uv(bm, add_double_edge_blade(bm, center), "jade")
    # Twin lateral dragon-wing blades sweeping out to ±0.0265 in X
    for s in (1.0, -1.0):
        rings = [
            [(s * 0.006, -0.014, -0.006), (s * 0.009, -0.014, 0.004), (s * 0.005, -0.014, 0.006), (s * 0.004, -0.014, -0.004)],
            [(s * 0.018, -0.036, -0.005), (s * 0.022, -0.036, 0.002), (s * 0.016, -0.036, 0.005), (s * 0.014, -0.036, -0.003)],
            [(s * 0.0265, -0.062, -0.003), (s * 0.026, -0.062, 0.001), (s * 0.022, -0.062, 0.003), (s * 0.021, -0.062, -0.002)],
            [(s * 0.017, -0.076, -0.0004), (s * 0.0175, -0.076, 0.0004), (s * 0.0168, -0.076, 0.0004), (s * 0.0165, -0.076, -0.0004)],
        ]
        assign_uv(bm, add_loft(bm, rings), "silver")
    return finalize(bm, "wp_general1_hd", mat)


def build_wp_general2(mat):
    """wp_general2 (Object01 — Royal War-Axe / Broad Cleaver): X=[-0.006,+0.006] Y=[-0.037,+0.020] Z=[-0.047,+0.128]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.040, -0.088, 0.0038, 0.0038, segs=8), "wrap")
    assign_uv(bm, add_shaft(bm, 0.047, 0.038, 0.0052, 0.0055, segs=8), "gold")
    assign_uv(bm, add_shaft(bm, -0.068, -0.098, 0.0058, 0.0080, segs=8, bulge=0.22), "gold")
    # Forward war-pike finial
    pike = [
        (-0.095, 0.0060, 0.0044),
        (-0.112, 0.0072, 0.0036),
        (-0.128, 0.0003, 0.0003),
    ]
    assign_uv(bm, add_double_edge_blade(bm, pike), "silver")
    # Massive bearded crescent axe blade on -Z (down to -0.0365) + counter-spike on +Z (+0.020)
    axe = [
        (-0.056, -0.014, -0.008, -0.002, 0.0030, 0.0042),
        (-0.068, -0.032, -0.020, -0.004, 0.0028, 0.0040),
        (-0.088, -0.0365, -0.022, -0.005, 0.0024, 0.0036),
        (-0.106, -0.026, -0.015, -0.004, 0.0014, 0.0022),
        (-0.114, -0.010, -0.009, -0.008, 0.0003, 0.0004),
    ]
    assign_uv(bm, add_blade_strip(bm, axe), "jade")
    back_beak = [
        (-0.072,  0.004,  0.009,  0.015, 0.0026, 0.0032),
        (-0.082,  0.007,  0.013,  0.020, 0.0020, 0.0026),
        (-0.094,  0.013,  0.014,  0.015, 0.0003, 0.0004),
    ]
    assign_uv(bm, add_blade_strip(bm, back_beak), "gold")
    return finalize(bm, "wp_general2_hd", mat)


def build_wp_general3(mat):
    """wp_general3 (wp_b02 — Symmetrical Double-Ended Twin Glaive): X=[-0.005,+0.005] Y=[-0.032,+0.021] Z=[-0.118,+0.118]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.054, -0.054, 0.0034, 0.0036, segs=8, bulge=0.14), "wrap")
    assign_uv(bm, add_shaft(bm, -0.048, -0.062, 0.0048, 0.0066, segs=8), "gold")
    assign_uv(bm, add_shaft(bm,  0.062,  0.048, 0.0048, 0.0066, segs=8), "gold")
    # Front crescent glaive (-Y -> Unity +Z up to +0.118, sweeping toward -Z=-0.031)
    front = [
        (-0.060, -0.010, -0.002, 0.007, 0.0028, 0.0038),
        (-0.082, -0.024, -0.006, 0.012, 0.0025, 0.0034),
        (-0.102, -0.031, -0.008, 0.010, 0.0018, 0.0026),
        (-0.118, -0.008, -0.0075, -0.007, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, front), "jade")
    # Rear mirrored crescent glaive (+Y -> Unity -Z down to -0.118, sweeping toward +Z=+0.021)
    rear = [
        ( 0.060, -0.007,  0.002, 0.010, 0.0028, 0.0038),
        ( 0.082, -0.009,  0.006, 0.021, 0.0025, 0.0034),
        ( 0.102, -0.008,  0.008, 0.018, 0.0018, 0.0026),
        ( 0.118,  0.007,  0.0075, 0.008, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, rear), "silver")
    return finalize(bm, "wp_general3_hd", mat)


def build_wp_general4(mat):
    """wp_general4 (general_spear — Royal Officer's Winged Cross-Spear): X=[-0.005,+0.005] Y=[-0.029,+0.029] Z=[-0.089,+0.157]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.078, -0.092, 0.0034, 0.0034, segs=8), "wrap")
    butt = [(0.076, 0.0044, 0.0040), (0.089, 0.0003, 0.0003)]
    assign_uv(bm, add_double_edge_blade(bm, butt), "gold")
    assign_uv(bm, add_shaft(bm, -0.088, -0.104, 0.0048, 0.0058, segs=8), "gold")
    spear = [
        (-0.102, 0.0058, 0.0040),
        (-0.120, 0.0102, 0.0044),
        (-0.140, 0.0062, 0.0028),
        (-0.157, 0.0003, 0.0003),
    ]
    assign_uv(bm, add_double_edge_blade(bm, spear), "silver")
    for sign in (1.0, -1.0):
        wing = [
            (-0.100, sign * 0.004, sign * 0.007, sign * 0.010, 0.0022, 0.0026),
            (-0.108, sign * 0.013, sign * 0.018, sign * 0.023, 0.0018, 0.0022),
            (-0.122, sign * 0.023, sign * 0.026, sign * 0.0285, 0.0010, 0.0014),
            (-0.132, sign * 0.0282, sign * 0.0286, sign * 0.029, 0.0002, 0.0003),
        ]
        if sign < 0:
            wing = [(y, zt, zm, zb, hx1, hx2) for (y, zb, zm, zt, hx1, hx2) in wing]
        assign_uv(bm, add_blade_strip(bm, wing), "jade")
    return finalize(bm, "wp_general4_hd", mat)


def build_wp_general6(mat):
    """wp_general6 (dual_s02 — Twin Tiger-Hook Swords): X=[-0.003,+0.003] Y=[-0.057,+0.005] Z=[-0.049,+0.075]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.036, -0.016, 0.0024, 0.0028, bulge=0.12), "wrap")
    # Rear dagger pommel spike (-Z = -0.049)
    pom = [(0.035, 0.0042, 0.0026), (0.049, 0.0003, 0.0003)]
    assign_uv(bm, add_double_edge_blade(bm, pom), "gold")
    # Crescent knuckle guard around grip
    cguard = [
        (0.020, -0.012, -0.015, -0.018, 0.0018, 0.0024),
        (0.000, -0.024, -0.021, -0.017, 0.0020, 0.0026),
        (-0.020, -0.014, -0.008,  0.003, 0.0022, 0.0028),
    ]
    assign_uv(bm, add_blade_strip(bm, cguard), "gold")
    # Sweeping tiger-hook main blade + deep curved hook down to -Z=-0.0565
    blade = [
        (-0.018, -0.006, -0.001, 0.0048, 0.0022, 0.0028),
        (-0.048, -0.008, -0.002, 0.0046, 0.0020, 0.0026),
        (-0.068, -0.014, -0.005, 0.0036, 0.0016, 0.0022),
        (-0.075, -0.026, -0.019, -0.011, 0.0012, 0.0018),
        (-0.066, -0.046, -0.041, -0.036, 0.0010, 0.0014),
        (-0.050, -0.0565, -0.054, -0.051, 0.0004, 0.0006),
        (-0.044, -0.0520, -0.0515, -0.0510, 0.0002, 0.0003),
    ]
    assign_uv(bm, add_blade_strip(bm, blade), "silver")
    return finalize(bm, "wp_general6_hd", mat)


def build_wp_general7(mat):
    """wp_general7 (g_duel2 — Twin Imperial Officer Short-Jian): X=[-0.006,+0.006] Y=[-0.011,+0.011] Z=[-0.040,+0.102]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.032, -0.016, 0.0028, 0.0032, bulge=0.14), "wrap")
    assign_uv(bm, add_shaft(bm, 0.040, 0.031, 0.0048, 0.0055, segs=8), "gold")
    assign_uv(bm, add_crossguard_wing(bm, -0.018, 0.0045, 0.0055, -0.011, 0.011, sweep_y=-0.005), "gold")
    blade = [
        (-0.020, 0.0075, 0.0038),
        (-0.056, 0.0070, 0.0034),
        (-0.086, 0.0050, 0.0024),
        (-0.102, 0.0003, 0.0003),
    ]
    assign_uv(bm, add_double_edge_blade(bm, blade), "jade")
    return finalize(bm, "wp_general7_hd", mat)


def build_wp_general8(mat):
    """wp_general8 (unique2 — Double-Ended Swallow-Wing Twin Blade): X=[-0.007,+0.007] Y=[-0.011,+0.010] Z=[-0.102,+0.102]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.026, -0.026, 0.0034, 0.0036, segs=8, bulge=0.16), "wrap")
    assign_uv(bm, add_crossguard_wing(bm, -0.028, 0.0045, 0.0062, -0.010, 0.010, sweep_y=-0.005), "gold")
    assign_uv(bm, add_crossguard_wing(bm,  0.028, 0.0045, 0.0062, -0.010, 0.010, sweep_y= 0.005), "gold")
    front = [
        (-0.030, 0.0085, 0.0042),
        (-0.064, 0.0096, 0.0040),
        (-0.088, 0.0062, 0.0026),
        (-0.102, 0.0003, 0.0003),
    ]
    rear = [
        (0.030, 0.0085, 0.0042),
        (0.064, 0.0096, 0.0040),
        (0.088, 0.0062, 0.0026),
        (0.102, 0.0003, 0.0003),
    ]
    assign_uv(bm, add_double_edge_blade(bm, front), "silver")
    assign_uv(bm, add_double_edge_blade(bm, rear), "jade")
    return finalize(bm, "wp_general8_hd", mat)


def build_wp_general_staff(mat):
    """wp_general_staff (staff — Strategist's Imperial Dragon-Ferrule Staff): X=[-0.003,+0.003] Y=[-0.004,+0.004] Z=[-0.111,+0.105]"""
    bm = bmesh.new()
    assign_uv(bm, add_shaft(bm, 0.084, -0.082, 0.0024, 0.0026, segs=8, bulge=0.12), "wrap")
    # Decorative gilded dragon-collar rings along shaft
    assign_uv(bm, add_shaft(bm, -0.022, -0.030, 0.0030, 0.0034, segs=8), "gold")
    assign_uv(bm, add_shaft(bm,  0.030,  0.022, 0.0030, 0.0034, segs=8), "gold")
    # Front gilded crown & jade lotus finial (to -Y = -0.105 -> Unity +Z = +0.105)
    assign_uv(bm, add_shaft(bm, -0.080, -0.095, 0.0030, 0.0038, segs=8, bulge=0.25), "gold")
    fin_f = [(-0.094, 0.0038, 0.0030), (-0.100, 0.0036, 0.0028), (-0.105, 0.0005, 0.0005)]
    assign_uv(bm, add_double_edge_blade(bm, fin_f), "jade")
    # Rear gilded counterweight ferrule (to +Y = +0.111 -> Unity -Z = -0.111)
    assign_uv(bm, add_shaft(bm,  0.102,  0.082, 0.0029, 0.0035, segs=8, bulge=0.20), "gold")
    fin_r = [(0.100, 0.0034, 0.0028), (0.111, 0.0004, 0.0004)]
    assign_uv(bm, add_double_edge_blade(bm, fin_r), "silver")
    return finalize(bm, "wp_general_staff_hd", mat)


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
    print(f"[FBX] Exported {out_path.name} ({len(obj.data.polygons)} tris)")


def render_gallery(objs, title_slug: str):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("StudioWorld_" + title_slug)
    scene.world = world
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.042, 0.046, 0.060, 1.0)
        bg.inputs[1].default_value = 1.15

    n = len(objs)
    spacing = 0.075
    min_z, max_z = 999.0, -999.0
    for i, obj in enumerate(objs):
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
    span_x = max(n * spacing + 0.08, 0.30)
    aspect = scene.render.resolution_x / float(scene.render.resolution_y)
    ortho_scale = max(span_x, span_z * aspect * 1.18)

    for name, loc, energy, color in [
        ("Key",  (0.45, -0.65, mid_z + 0.45), 44.0, (1.0, 0.94, 0.86)),
        ("Rim",  (-0.55, 0.55, mid_z + 0.35), 32.0, (0.48, 0.85, 0.95)),
        ("Fill", (0.0, -0.55, mid_z - 0.30),  12.0, (1.0, 0.78, 0.58)),
    ]:
        ldata = bpy.data.lights.new(name, type="AREA")
        ldata.energy = energy
        ldata.size = 0.60
        ldata.color = color
        lobj = bpy.data.objects.new(name, ldata)
        bpy.context.collection.objects.link(lobj)
        lobj.location = loc
        lobj.rotation_euler = (Vector((0.0, 0.0, mid_z)) - lobj.location).to_track_quat("-Z", "Y").to_euler()

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = ortho_scale
    cam_obj = bpy.data.objects.new("Cam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -0.80, mid_z)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    scene.camera = cam_obj

    SCRATCH_DIR.mkdir(parents=True, exist_ok=True)
    out_png = SCRATCH_DIR / f"{title_slug}.png"
    scene.render.filepath = str(out_png)
    bpy.ops.render.render(write_still=True)
    print(f"[PREVIEW] Rendered {out_png}")


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    OUT_MODELS_DIR.mkdir(parents=True, exist_ok=True)
    alb_path, nmap_path = generate_general_atlas()
    mat = create_material(alb_path, nmap_path)

    builders = [
        ("wp_general1_hd",      build_wp_general1),
        ("wp_general2_hd",      build_wp_general2),
        ("wp_general3_hd",      build_wp_general3),
        ("wp_general4_hd",      build_wp_general4),
        ("wp_general6_hd",      build_wp_general6),
        ("wp_general7_hd",      build_wp_general7),
        ("wp_general8_hd",      build_wp_general8),
        ("wp_general_staff_hd", build_wp_general_staff),
    ]
    built = []
    for name, fn in builders:
        obj = fn(mat)
        export_fbx(obj, OUT_MODELS_DIR / f"{name}.fbx")
        built.append(obj)

    render_gallery(built, "preview_wp_generals_8")
    print("[DONE] All 8 Ally General 3D weapons forged, exported to FBX, and visually previewed!")


if __name__ == "__main__":
    main()
