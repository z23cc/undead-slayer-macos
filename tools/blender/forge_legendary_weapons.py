"""
Blender 5.2+ Headless Legendary Weapon Forging Script for Undead Slayer macOS Remaster.

Sculpts four flagship endgame Legendary Three Kingdoms weapons matching exact Unity local-space
grip pivots, handedness, and bounding boxes of unique1/2/3/10:
  - wp_16_hd (魔神对剑 / Devilish Demon Blade): jagged crimson-veined demon blade, swept horned guard
  - wp_17_hd (琵琶龙珍剑 / Twin Dragon Swallow-Blade): symmetrical double-ended twin crescent blade
  - wp_18_hd (黑作大刀 / Obsidian Crescent Guan Dao): massive heavy crescent halberd with dragon mouth ferrule
  - wp_25_hd (明王剑 / Imperial Guardian Sword): wide double-edged celestial imperial Jian with winged gold crossguard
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


def generate_legendary_atlas():
    """
    512x512 4-quadrant Legendary Weapon PBR Albedo + Normal atlas:
      - Top-Left  ('celestial'): Luminous mirror-Damascus silver-steel with subtle frost-gold fuller sheen
      - Top-Right ('gold'):      Sculpted radiant imperial dragon gold with deep relief filigree
      - Bot-Left  ('demon'):     Obsidian-gunmetal demon steel with glowing molten-crimson runes/edge glow
      - Bot-Right ('crimson'):   Royal crimson-and-ebony braided grip & lacquered war-shaft
    """
    import numpy as np

    S = 512
    H = S // 2
    alb = np.zeros((S, S, 3), dtype=np.float32)
    height = np.full((S, S), 0.5, dtype=np.float32)

    yy, xx = np.indices((H, H), dtype=np.float32)
    u = xx / float(H - 1)
    v = yy / float(H - 1)
    rng = np.random.default_rng(77)
    grain = rng.normal(0.0, 1.0, (H, H)).astype(np.float32)

    # 1. Top-Left (UV U 0..0.5, V 0.5..1.0): Celestial Mirror-Damascus Steel
    damascus = np.sin(v * 70.0 + np.sin(u * 18.0) * 2.4) * 0.055 + grain * 0.012
    edge_bright = 0.80 + 0.19 * np.abs(v * 2.0 - 1.0) ** 1.15 + damascus
    gold_rib = np.exp(-((v - 0.5) / 0.09) ** 2)
    s_val = np.clip(edge_bright, 0.45, 0.99)
    alb[0:H, 0:H, 0] = np.clip(s_val * 0.90 + gold_rib * 0.14, 0.0, 1.0)
    alb[0:H, 0:H, 1] = np.clip(s_val * 0.95 + gold_rib * 0.05, 0.0, 1.0)
    alb[0:H, 0:H, 2] = np.clip(s_val * 1.02 - gold_rib * 0.18, 0.0, 1.0)
    height[0:H, 0:H] = np.clip(0.55 + gold_rib * 0.25 + damascus * 0.9, 0.0, 1.0)

    # 2. Top-Right (UV U 0.5..1.0, V 0.5..1.0): Radiant Imperial Dragon Gold
    filigree = (
        np.sin(u * math.pi * 14.0) * np.sin(v * math.pi * 14.0) * 0.16
        + np.cos((u - v) * math.pi * 18.0) * 0.07
    )
    g = np.clip(0.80 + filigree + grain * 0.015, 0.44, 1.0)
    alb[0:H, H:S, 0] = np.clip(g * 1.04, 0.0, 1.0)
    alb[0:H, H:S, 1] = g * 0.76
    alb[0:H, H:S, 2] = g * 0.15
    height[0:H, H:S] = np.clip(0.5 + filigree * 1.8, 0.0, 1.0)

    # 3. Bot-Left (UV U 0..0.5, V 0..0.5): Obsidian Demon Steel with Molten Crimson Veins
    vein = np.exp(-((np.sin(u * 20.0 + np.cos(v * 14.0) * 1.6)) / 0.18) ** 2)
    edge_glow = np.clip((np.abs(v * 2.0 - 1.0) - 0.65) / 0.35, 0.0, 1.0)
    base_dark = np.clip(0.22 + 0.14 * np.abs(v * 2.0 - 1.0) + grain * 0.015, 0.12, 0.45)
    ember = np.clip(vein * 0.45 + edge_glow * 0.62, 0.0, 1.0)
    alb[H:S, 0:H, 0] = np.clip(base_dark * 1.05 + ember * 0.78, 0.0, 1.0)
    alb[H:S, 0:H, 1] = np.clip(base_dark * 0.92 + ember * 0.22, 0.0, 1.0)
    alb[H:S, 0:H, 2] = np.clip(base_dark * 1.15 + ember * 0.08, 0.0, 1.0)
    height[H:S, 0:H] = np.clip(0.52 - vein * 0.28 + edge_glow * 0.22, 0.0, 1.0)

    # 4. Bot-Right (UV U 0.5..1.0, V 0..0.5): Royal Crimson-Ebony Cord Grip & Lacquer
    braid = np.abs(np.sin((u + v) * math.pi * 12.0)) * 0.5 + np.abs(np.sin((u - v) * math.pi * 12.0)) * 0.5
    alb[H:S, H:S, 0] = 0.28 + braid * 0.36
    alb[H:S, H:S, 1] = 0.07 + braid * 0.10
    alb[H:S, H:S, 2] = 0.09 + braid * 0.10
    height[H:S, H:S] = np.clip(0.25 + braid * 0.68, 0.0, 1.0)

    OUT_TEX_DIR.mkdir(parents=True, exist_ok=True)
    OUT_NMAP_DIR.mkdir(parents=True, exist_ok=True)
    alb_path = OUT_TEX_DIR / "wp_legendary_atlas.png"
    save_rgb_png_via_blender(alb, alb_path)

    gy, gx = np.gradient(height)
    strength = 4.6
    nx = np.clip(-gx * strength, -0.85, 0.85)
    ny = np.clip(gy * strength, -0.85, 0.85)
    nz = np.sqrt(np.clip(1.0 - nx * nx - ny * ny, 0.1, 1.0))
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    nmap_f = np.empty((S, S, 3), dtype=np.float32)
    nmap_f[:, :, 0] = nx * inv * 0.5 + 0.5
    nmap_f[:, :, 1] = ny * inv * 0.5 + 0.5
    nmap_f[:, :, 2] = nz * inv * 0.5 + 0.5
    nmap_path = OUT_NMAP_DIR / "wp_legendary_atlas_n.png"
    save_rgb_png_via_blender(nmap_f, nmap_path)
    print(f"[TEX] Saved legendary atlas {alb_path.name} & {nmap_path.name}")
    return alb_path, nmap_path


def create_material(alb_path: pathlib.Path, nmap_path: pathlib.Path):
    mat = bpy.data.materials.new("wp_legendary_atlas_mat")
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
    nmap_node.inputs["Strength"].default_value = 0.9
    links.new(tex_n.outputs["Color"], nmap_node.inputs["Color"])
    links.new(nmap_node.outputs["Normal"], bsdf.inputs["Normal"])

    bsdf.inputs["Metallic"].default_value = 0.78
    bsdf.inputs["Roughness"].default_value = 0.24
    return mat


def assign_uv(bm, faces, quadrant: str):
    uv_layer = bm.loops.layers.uv.verify()
    u0, u1, v0, v1 = {
        "celestial": (0.04, 0.46, 0.54, 0.96),
        "gold":      (0.54, 0.96, 0.54, 0.96),
        "demon":     (0.04, 0.46, 0.04, 0.46),
        "crimson":   (0.54, 0.96, 0.04, 0.46),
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
    if cap_start:
        c = sum((v.co for v in vrings[0]), Vector()) / float(n)
        cv = bm.verts.new(c)
        for j in range(n):
            jn = (j + 1) % n
            try:
                faces.append(bm.faces.new((vrings[0][jn], vrings[0][j], cv)))
            except ValueError:
                pass
    if cap_end:
        c = sum((v.co for v in vrings[-1]), Vector()) / float(n)
        cv = bm.verts.new(c)
        for j in range(n):
            jn = (j + 1) % n
            try:
                faces.append(bm.faces.new((vrings[-1][j], vrings[-1][jn], cv)))
            except ValueError:
                pass
    return faces


def build_wp16_demon_blade(mat):
    """
    wp_16 (魔神对剑 / Devilish Sword):
    Target Unity bounds: X=[-0.007,+0.007], Y=[-0.016,+0.026], Z=[-0.037,+0.168]
    Blender space:       X=[-0.007,+0.007], Z=[-0.016,+0.026], Y=[-0.168,+0.037]
    Jagged crimson-veined demon steel blade with twin sawtooth spine barbs & horned gold guard!
    """
    bm = bmesh.new()

    # 1. Demon Steel Blade with double predatory spine barbs
    stations = [
        # (y, z_spine, z_edge, hx)
        (-0.014, -0.0060, +0.0125, 0.0034),
        (-0.038, -0.0068, +0.0155, 0.0033),
        (-0.068, -0.0055, +0.0185, 0.0031),
        (-0.078, -0.0125, +0.0192, 0.0029),  # first demon spine horn!
        (-0.088, -0.0040, +0.0200, 0.0028),
        (-0.118, -0.0020, +0.0222, 0.0026),
        (-0.128, -0.0095, +0.0225, 0.0023),  # second upper demon barb!
        (-0.140, +0.0010, +0.0205, 0.0019),
        (-0.156, +0.0075, +0.0155, 0.0011),
        (-0.168, +0.0125, +0.0132, 0.0002),
    ]
    rings = []
    for y, zs, ze, hx in stations:
        zm = 0.45 * zs + 0.55 * ze
        rings.append([
            Vector((0.0, y, ze)),
            Vector((+hx * 0.72, y, zm * 0.5 + ze * 0.5)),
            Vector((+hx, y, zm)),
            Vector((+hx * 0.68, y, zs * 0.65 + zm * 0.35)),
            Vector((0.0, y, zs)),
            Vector((-hx * 0.68, y, zs * 0.65 + zm * 0.35)),
            Vector((-hx, y, zm)),
            Vector((-hx * 0.72, y, zm * 0.5 + ze * 0.5)),
        ])
    assign_uv(bm, add_loft(bm, rings), "demon")

    # 2. Swept Demon-Horn Gilded Guard (Z from -0.018 to +0.027)
    g_stations = [
        (-0.018, -0.016, -0.022, 0.0006),
        (-0.012, -0.010, -0.019, 0.0038),
        (-0.004, -0.007, -0.016, 0.0062),
        (+0.004, -0.006, -0.018, 0.0068),
        (+0.015, -0.008, -0.017, 0.0052),
        (+0.022, -0.013, -0.022, 0.0030),
        (+0.027, -0.021, -0.026, 0.0006),
    ]
    grings = []
    for z, yb, yf, hx in g_stations:
        ym = 0.5 * (yb + yf)
        grings.append([Vector((0.0, yf, z)), Vector((+hx, ym, z)), Vector((0.0, yb, z)), Vector((-hx, ym, z))])
    g_faces = add_loft(bm, grings)

    # 3. Spiked Demon Pommel Claw (Y = +0.022 to +0.037)
    p_rings = [
        [Vector((0.0045 * math.cos(a), +0.022, 0.001 + 0.0062 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0062 * math.cos(a), +0.029, 0.001 + 0.0095 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0007 * math.cos(a), +0.037, 0.001 + 0.0012 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    p_faces = add_loft(bm, p_rings)
    assign_uv(bm, g_faces + p_faces, "gold")

    # 4. Crimson-Ebony Braided Grip (Y = -0.008 to +0.023)
    grip_rings = []
    for i in range(9):
        t = i / 8.0
        y = -0.008 + t * 0.031
        rib = 1.0 + 0.08 * math.sin(t * math.pi * 10.0)
        grip_rings.append([Vector((0.0038 * rib * math.cos(a), y, 0.0015 + 0.0058 * rib * math.sin(a))) for a in [2 * math.pi * k / 12 for k in range(12)]])
    assign_uv(bm, add_loft(bm, grip_rings), "crimson")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_16_hd", mat)


def build_wp17_twin_dragon_blade(mat):
    """
    wp_17 (琵琶龙珍剑 / Dragon Swallow Double-Blade):
    Target Unity bounds: X=[-0.007,+0.007], Y=[-0.012,+0.012], Z=[-0.104,+0.104]
    Blender space:       symmetrical double-ended twin crescent blades extending to Y=-0.104 and Y=+0.104!
    """
    bm = bmesh.new()

    # 1. Central Crimson Braided Grip (Y = -0.026 to +0.026)
    grip_rings = []
    for i in range(9):
        t = i / 8.0
        y = -0.026 + t * 0.052
        rib = 1.0 + 0.07 * math.sin(t * math.pi * 12.0)
        grip_rings.append([Vector((0.0040 * rib * math.cos(a), y, 0.0044 * rib * math.sin(a))) for a in [2 * math.pi * k / 12 for k in range(12)]])
    assign_uv(bm, add_loft(bm, grip_rings), "crimson")

    # 2. Twin Mirrored Sculpted Gold Dragon Collars & Crescent Twin Blades
    gold_faces = []
    blade_faces = []
    for sign in (-1.0, +1.0):
        # Dragon collar socket at y = sign * 0.025 .. sign * 0.039
        c_stations = [
            (sign * 0.024, 0.0048, 0.0052),
            (sign * 0.031, 0.0068, 0.0105),
            (sign * 0.038, 0.0056, 0.0115),
        ]
        if sign < 0:
            c_stations = list(reversed(c_stations))
        c_rings = []
        for y, rx, rz in c_stations:
            c_rings.append([Vector((rx * math.cos(a), y, rz * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]])
        gold_faces.extend(add_loft(bm, c_rings))

        # Sweeping celestial twin-blade leaf (curved mirrored S-symmetry: +Z on front blade, -Z on rear blade!)
        b_stations = [
            # (dist_from_center, z_back, z_edge, hx)
            (0.036, -0.0055 * sign, +0.0065 * sign, 0.0032),
            (0.054, -0.0065 * sign, +0.0098 * sign, 0.0030),
            (0.074, -0.0050 * sign, +0.0118 * sign, 0.0025),
            (0.090, -0.0015 * sign, +0.0096 * sign, 0.0016),
            (0.104, +0.0035 * sign, +0.0042 * sign, 0.0002),
        ]
        if sign < 0:
            b_stations = list(reversed(b_stations))
        b_rings = []
        for dist, zb, ze, hx in b_stations:
            y = sign * dist
            z_lo, z_hi = min(zb, ze), max(zb, ze)
            zm = 0.5 * (z_lo + z_hi)
            b_rings.append([
                Vector((0.0, y, z_hi)),
                Vector((+hx, y, zm)),
                Vector((0.0, y, z_lo)),
                Vector((-hx, y, zm)),
            ])
        blade_faces.extend(add_loft(bm, b_rings))

    assign_uv(bm, gold_faces, "gold")
    assign_uv(bm, blade_faces, "celestial")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_17_hd", mat)


def build_wp18_guan_dao(mat):
    """
    wp_18 (黑作大刀 / Obsidian Dragon Crescent Halberd):
    Target Unity bounds: X=[-0.009,+0.009], Y=[-0.054,+0.009], Z=[-0.067,+0.207]
    Blender space:       heavy curved Guan Dao blade hangs down to Z=-0.052, tip at Y=-0.208, butt at Y=+0.067!
    """
    bm = bmesh.new()

    # 1. Octagonal Obsidian-Crimson Shaft (Y = +0.055 to -0.092)
    s_rings = []
    for y, r in [(+0.055, 0.0042), (+0.000, 0.0046), (-0.045, 0.0048), (-0.092, 0.0052)]:
        s_rings.append([Vector((r * math.cos(a + math.pi / 8), y, r * math.sin(a + math.pi / 8))) for a in [2 * math.pi * k / 8 for k in range(8)]])
    assign_uv(bm, add_loft(bm, s_rings), "crimson")

    # 2. Spiked Gold Butt Counterweight (Y = +0.053 to +0.068) + Sculpted Dragon-Mouth Ferrule (Y = -0.086 to -0.114)
    butt_rings = [
        [Vector((0.0054 * math.cos(a), +0.053, 0.0054 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0068 * math.cos(a), +0.059, 0.0068 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0006 * math.cos(a), +0.068, 0.0006 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    ferrule_rings = [
        [Vector((0.0058 * math.cos(a), -0.086, 0.0058 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0085 * math.cos(a), -0.095, -0.004 + 0.0110 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0076 * math.cos(a), -0.106, -0.006 + 0.0135 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0052 * math.cos(a), -0.115, -0.005 + 0.0105 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
    ]
    assign_uv(bm, add_loft(bm, butt_rings) + add_loft(bm, ferrule_rings), "gold")

    # 3. Massive Sweeping Obsidian-Crimson Crescent Guan Dao Blade (Y = -0.104 to -0.208, belly to Z = -0.052!)
    b_stations = [
        # (y, z_edge_bottom, z_spine_top, hx)
        (-0.104, -0.014, +0.006, 0.0040),
        (-0.120, -0.030, +0.007, 0.0038),
        (-0.140, -0.045, +0.008, 0.0036),
        (-0.158, -0.052, +0.008, 0.0034),  # deepest crescent chopping belly!
        (-0.168, -0.050, +0.011, 0.0032),  # dorsal hook spike on top spine!
        (-0.178, -0.043, +0.005, 0.0028),
        (-0.194, -0.025, +0.004, 0.0018),
        (-0.208, -0.004, -0.002, 0.00025), # wicked sweeping spear-blade tip
    ]
    b_rings = []
    for y, ze, zs, hx in b_stations:
        zm = 0.45 * ze + 0.55 * zs
        b_rings.append([
            Vector((0.0, y, zs)),
            Vector((+hx * 0.65, y, zs * 0.65 + zm * 0.35)),
            Vector((+hx, y, zm)),
            Vector((+hx * 0.60, y, ze * 0.60 + zm * 0.40)),
            Vector((0.0, y, ze)),
            Vector((-hx * 0.60, y, ze * 0.60 + zm * 0.40)),
            Vector((-hx, y, zm)),
            Vector((-hx * 0.65, y, zs * 0.65 + zm * 0.35)),
        ])
    assign_uv(bm, add_loft(bm, b_rings), "demon")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_18_hd", mat)


def build_wp25_imperial_sword(mat):
    """
    wp_25 (明王剑 / Guardian Imperial Divine Sword — Ultimate Endgame Sword):
    Target Unity bounds: X=[-0.006,+0.006], Y=[-0.032,+0.032], Z=[-0.037,+0.166]
    Blender space:       majestic symmetrical double-edged Celestial Jian with wide winged gold crossguard!
    """
    bm = bmesh.new()

    # 1. Symmetrical Double-Edged Celestial Broad Jian Blade (Y = -0.015 to -0.167)
    stations = [
        # (y, half_width_z, half_thick_x)
        (-0.014, 0.0125, 0.0036),
        (-0.032, 0.0145, 0.0035),  # stepped sacred lotus flare near hilt
        (-0.044, 0.0118, 0.0032),
        (-0.088, 0.0112, 0.0029),
        (-0.128, 0.0102, 0.0024),
        (-0.148, 0.0080, 0.0017),
        (-0.167, 0.0002, 0.0002),  # needle-sharp imperial diamond point
    ]
    b_rings = []
    for y, hz, hx in stations:
        b_rings.append([
            Vector((0.0, y, +hz)),            # top razor edge
            Vector((+hx * 0.55, y, +hz * 0.5)),
            Vector((+hx, y, 0.0)),            # central golden ridge right
            Vector((+hx * 0.55, y, -hz * 0.5)),
            Vector((0.0, y, -hz)),            # bottom razor edge
            Vector((-hx * 0.55, y, -hz * 0.5)),
            Vector((-hx, y, 0.0)),            # central golden ridge left
            Vector((-hx * 0.55, y, +hz * 0.5)),
        ])
    assign_uv(bm, add_loft(bm, b_rings), "celestial")

    # 2. Majestic Wide Symmetrical Winged Phoenix/Lotus Imperial Crossguard (Z = -0.033 to +0.033!)
    g_stations = [
        (-0.033, -0.022, -0.026, 0.0005),  # swept wingtip
        (-0.025, -0.013, -0.022, 0.0028),
        (-0.015, -0.009, -0.018, 0.0048),
        (-0.006, -0.006, -0.019, 0.0060),
        (0.000,  -0.005, -0.024, 0.0066),  # forward diamond central boss!
        (+0.006, -0.006, -0.019, 0.0060),
        (+0.015, -0.009, -0.018, 0.0048),
        (+0.025, -0.013, -0.022, 0.0028),
        (+0.033, -0.022, -0.026, 0.0005),
    ]
    g_rings = []
    for z, yb, yf, hx in g_stations:
        ym = 0.5 * (yb + yf)
        g_rings.append([Vector((0.0, yf, z)), Vector((+hx, ym, z)), Vector((0.0, yb, z)), Vector((-hx, ym, z))])
    g_faces = add_loft(bm, g_rings)

    # 3. Radiant Hexagonal Sun-Crest Pommel (Y = +0.020 to +0.037)
    p_rings = [
        [Vector((0.0044 * math.cos(a), +0.020, 0.0060 * math.sin(a))) for a in [2 * math.pi * k / 6 for k in range(6)]],
        [Vector((0.0064 * math.cos(a), +0.028, 0.0108 * math.sin(a))) for a in [2 * math.pi * k / 6 for k in range(6)]],
        [Vector((0.0042 * math.cos(a), +0.034, 0.0072 * math.sin(a))) for a in [2 * math.pi * k / 6 for k in range(6)]],
        [Vector((0.0006 * math.cos(a), +0.037, 0.0008 * math.sin(a))) for a in [2 * math.pi * k / 6 for k in range(6)]],
    ]
    p_faces = add_loft(bm, p_rings)
    assign_uv(bm, g_faces + p_faces, "gold")

    # 4. Royal Crimson Braided Grip (Y = -0.007 to +0.021)
    grip_rings = []
    for i in range(9):
        t = i / 8.0
        y = -0.007 + t * 0.028
        rib = 1.0 + 0.07 * math.sin(t * math.pi * 10.0)
        grip_rings.append([Vector((0.0038 * rib * math.cos(a), y, 0.0056 * rib * math.sin(a))) for a in [2 * math.pi * k / 12 for k in range(12)]])
    assign_uv(bm, add_loft(bm, grip_rings), "crimson")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_25_hd", mat)


def finalize(bm, name: str, mat):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = False
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    return obj


def export_weapon(obj):
    for o in bpy.context.scene.objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    fbx_path = OUT_MODELS_DIR / f"{obj.name}.fbx"
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        object_types={"MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        path_mode="AUTO",
        embed_textures=False,
    )
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    print(f"[EXPORT] {obj.name}: tris={tris} | Blender X=[{min(xs):+.3f},{max(xs):+.3f}] Y=[{min(ys):+.3f},{max(ys):+.3f}] Z=[{min(zs):+.3f},{max(zs):+.3f}]")


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    SCRATCH_DIR.mkdir(parents=True, exist_ok=True)
    OUT_MODELS_DIR.mkdir(parents=True, exist_ok=True)

    alb_path, nmap_path = generate_legendary_atlas()
    mat = create_material(alb_path, nmap_path)

    weapons = [
        build_wp16_demon_blade(mat),
        build_wp17_twin_dragon_blade(mat),
        build_wp18_guan_dao(mat),
        build_wp25_imperial_sword(mat),
    ]

    blend_path = SCRATCH_DIR / "legendary_weapons_hd.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    for w in weapons:
        export_weapon(w)
    print(f"[DONE] Forged 4 Legendary HD weapons -> {OUT_MODELS_DIR}")


if __name__ == "__main__":
    main()
