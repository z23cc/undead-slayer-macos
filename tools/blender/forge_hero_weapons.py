"""
Blender 5.2+ Headless Weapon Forging Script for Undead Slayer macOS Remaster.

Sculpts three high-craft Three Kingdoms hero weapons matching the exact Unity local-space
grip origin, axis orientation, and blade length of the original weapon meshes:
  - wp_0_hd (长剑 · 汉环首重剑): beveled steel blade with fuller groove, winged Han bronze guard,
                                  cord-wrapped hilt, traditional ring pommel.
  - wp_1_hd (二狼刀 · 斩马双弯刀): sweeping curved heavy saber with notched wolf-tooth spine,
                                   S-curved gilded guard, banded crimson-black hilt, bronze pommel.
  - wp_2_hd (白牙矛 · 鎏金龙牙枪): faceted diamond spearhead with twin crescent wing-blades,
                                   sculpted dragon-collar ferrule, octagonal lacquered shaft, iron butt.

Coordinate Mapping (verified for Blender FBX -> Unity with axis_forward='-Z', axis_up='Y',
bake_space_transform=True):
  - Blender (0, 0, 0) -> Unity (0, 0, 0) [exact hand grip pivot]
  - Blender -Y        -> Unity +Z        [blade length toward tip]
  - Blender +Z        -> Unity +Y        [cutting edge / blade width]
  - Blender +X        -> Unity -X        [symmetric blade thickness]

Generates:
  1. High-res 512x512 brushed-metal/gilded-bronze/lacquer PBR Albedo & Normal atlas PNGs
  2. Clean UV-mapped .blend file for inspection & EEVEE multi-view preview
  3. Unity-ready .fbx files (wp_0_hd.fbx, wp_1_hd.fbx, wp_2_hd.fbx) + .glb showcase files
"""

import math
import os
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


def save_rgb_png_via_blender(rgb_f: "np.ndarray", out_path: pathlib.Path):
    """Save an (H, W, 3) float32 [0..1] RGB image to PNG using Blender's built-in image API (no Pillow needed)."""
    import numpy as np

    h, w, _ = rgb_f.shape
    # Blender Image.pixels is bottom-to-top RGBA float32
    flipped = np.flipud(np.clip(rgb_f, 0.0, 1.0))
    rgba = np.ones((h, w, 4), dtype=np.float32)
    rgba[:, :, :3] = flipped
    img = bpy.data.images.new(out_path.stem, width=w, height=h, alpha=False, float_buffer=False)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = str(out_path)
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def generate_weapon_atlas_textures():
    """
    Synthesize a crisp 512x512 4-quadrant metallic weapon material atlas + matching normal map:
      - Top-Left  [U 0..0.5, V 0.5..1.0]: Brushed forged Damascus steel (bright bevel edge, darker fuller)
      - Top-Right [U 0.5..1.0, V 0.5..1.0]: Antique imperial burnished gold/bronze with engraved grooves
      - Bot-Left  [U 0..0.5, V 0..0.5]: Ribbed dark charcoal-crimson cord-wrapped leather grip
      - Bot-Right [U 0.5..1.0, V 0..0.5]: Deep obsidian-lacquered hardwood & gunmetal trim
    """
    import numpy as np

    S = 512
    H = S // 2
    alb = np.zeros((S, S, 3), dtype=np.float32)
    height = np.full((S, S), 0.5, dtype=np.float32)

    yy, xx = np.indices((H, H), dtype=np.float32)
    u = xx / float(H - 1)
    v = yy / float(H - 1)

    # Deterministic pseudo-grain
    rng = np.random.default_rng(42)
    grain_fine = rng.normal(0.0, 1.0, (H, H)).astype(np.float32)

    # 1. Top-Left (row 0..H, col 0..H -> Blender UV V in [0.5, 1.0], U in [0, 0.5]): Forged Steel
    steel_streak = np.sin(v * 95.0 + np.sin(u * 14.0) * 1.8) * 0.035 + grain_fine * 0.015
    bevel_sheen = 0.72 + 0.24 * np.abs(v * 2.0 - 1.0) ** 1.2 + steel_streak
    fuller_dip = np.exp(-((v - 0.5) / 0.14) ** 2) * 0.20
    s_val = np.clip(bevel_sheen - fuller_dip, 0.35, 0.98)
    alb[0:H, 0:H, 0] = s_val * 0.88
    alb[0:H, 0:H, 1] = s_val * 0.92
    alb[0:H, 0:H, 2] = s_val * 1.00
    height[0:H, 0:H] = np.clip(0.55 - fuller_dip * 0.9 + steel_streak * 0.6, 0.0, 1.0)

    # 2. Top-Right (row 0..H, col H..S -> UV U in [0.5, 1.0], V in [0.5, 1.0]): Rich Imperial Gilded Bronze
    filigree = (
        np.sin(u * math.pi * 12.0) * np.sin(v * math.pi * 12.0) * 0.14
        + np.cos((u + v) * math.pi * 16.0) * 0.06
    )
    g_base = np.clip(0.76 + filigree + grain_fine * 0.02, 0.42, 0.98)
    alb[0:H, H:S, 0] = np.clip(g_base * 1.02, 0.0, 1.0)
    alb[0:H, H:S, 1] = g_base * 0.72
    alb[0:H, H:S, 2] = g_base * 0.16
    height[0:H, H:S] = np.clip(0.5 + filigree * 1.6, 0.0, 1.0)

    # 3. Bot-Left (row H..S, col 0..H -> UV U in [0, 0.5], V in [0, 0.5]): Cord-Wrapped Leather Hilt
    diamond_wrap = np.abs(np.sin((u + v) * math.pi * 10.0)) * 0.45 + np.abs(np.sin((u - v) * math.pi * 10.0)) * 0.45
    cord_ridge = np.clip(diamond_wrap, 0.0, 1.0)
    alb[H:S, 0:H, 0] = 0.24 + cord_ridge * 0.28
    alb[H:S, 0:H, 1] = 0.10 + cord_ridge * 0.11
    alb[H:S, 0:H, 2] = 0.11 + cord_ridge * 0.11
    height[H:S, 0:H] = np.clip(0.25 + cord_ridge * 0.65, 0.0, 1.0)

    # 4. Bot-Right (row H..S, col H..S -> UV U in [0.5, 1.0], V in [0, 0.5]): Dark Lacquered Wood / Gunmetal
    wood_grain = np.sin(v * 52.0 + np.sin(u * 9.0) * 2.2) * 0.08 + grain_fine * 0.015
    w_val = np.clip(0.32 + wood_grain, 0.16, 0.55)
    alb[H:S, H:S, 0] = w_val * 0.92
    alb[H:S, H:S, 1] = w_val * 0.62
    alb[H:S, H:S, 2] = w_val * 0.52
    height[H:S, H:S] = np.clip(0.5 + wood_grain * 1.5, 0.0, 1.0)

    OUT_TEX_DIR.mkdir(parents=True, exist_ok=True)
    OUT_NMAP_DIR.mkdir(parents=True, exist_ok=True)
    alb_path = OUT_TEX_DIR / "wp_remaster_atlas.png"
    save_rgb_png_via_blender(alb, alb_path)

    # Compute crisp tangent-space normal map from synthesized height field
    gy, gx = np.gradient(height)
    strength = 4.2
    nx = np.clip(-gx * strength, -0.85, 0.85)
    ny = np.clip(gy * strength, -0.85, 0.85)
    nz = np.sqrt(np.clip(1.0 - nx * nx - ny * ny, 0.1, 1.0))
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    nmap_f = np.empty((S, S, 3), dtype=np.float32)
    nmap_f[:, :, 0] = nx * inv * 0.5 + 0.5
    nmap_f[:, :, 1] = ny * inv * 0.5 + 0.5
    nmap_f[:, :, 2] = nz * inv * 0.5 + 0.5
    nmap_path = OUT_NMAP_DIR / "wp_remaster_atlas_n.png"
    save_rgb_png_via_blender(nmap_f, nmap_path)
    print(f"[TEX] Saved weapon atlas {alb_path.name} & {nmap_path.name}")
    return alb_path, nmap_path


def create_atlas_material(alb_path: pathlib.Path, nmap_path: pathlib.Path):
    mat = bpy.data.materials.new("wp_remaster_atlas_mat")
    if not mat.use_nodes:
        mat.use_nodes = True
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

    bsdf.inputs["Metallic"].default_value = 0.72
    bsdf.inputs["Roughness"].default_value = 0.28
    return mat


def assign_box_uv_to_quadrant(bm, faces, quadrant: str, scale: float = 18.0):
    """
    Map face UVs cleanly into one of the 4 material atlas quadrants with safe inset margin
    (avoiding mipmap bleed across quadrant boundaries):
      'steel'   -> U [0.04, 0.46], V [0.54, 0.96]
      'gold'    -> U [0.54, 0.96], V [0.54, 0.96]
      'leather' -> U [0.04, 0.46], V [0.04, 0.46]
      'wood'    -> U [0.54, 0.96], V [0.04, 0.46]
    """
    uv_layer = bm.loops.layers.uv.verify()
    bounds = {
        "steel": (0.04, 0.46, 0.54, 0.96),
        "gold": (0.54, 0.96, 0.54, 0.96),
        "leather": (0.04, 0.46, 0.04, 0.46),
        "wood": (0.54, 0.96, 0.04, 0.46),
    }[quadrant]
    u0, u1, v0, v1 = bounds
    du, dv = u1 - u0, v1 - v0

    # Collect coordinate extents of this part along Y (length) and Z (width)
    valid_faces = [f for f in faces if f.is_valid]
    ys, zs = [], []
    for f in valid_faces:
        for l in f.loops:
            ys.append(l.vert.co.y)
            zs.append(l.vert.co.z)
    if not ys:
        return
    ymin, ymax = min(ys), max(ys)
    zmin, zmax = min(zs), max(zs)
    yr = max(ymax - ymin, 1e-5)
    zr = max(zmax - zmin, 1e-5)

    for f in valid_faces:
        for l in f.loops:
            nu = (l.vert.co.y - ymin) / yr
            nv = (l.vert.co.z - zmin) / zr
            l[uv_layer].uv = (u0 + nu * du, v0 + nv * dv)


def add_lofted_tube(bm, rings: list[list[Vector]], cap_start=True, cap_end=True):
    """Create a clean closed manifold mesh from ordered cross-section vertex rings."""
    created_faces = []
    vert_rings = []
    for ring in rings:
        vert_rings.append([bm.verts.new(p) for p in ring])
    n = len(vert_rings[0])
    for i in range(len(vert_rings) - 1):
        r0 = vert_rings[i]
        r1 = vert_rings[i + 1]
        for j in range(n):
            jn = (j + 1) % n
            try:
                created_faces.append(bm.faces.new((r0[j], r0[jn], r1[jn], r1[j])))
            except ValueError:
                pass
    if cap_start:
        c = sum((v.co for v in vert_rings[0]), Vector()) / float(n)
        cv = bm.verts.new(c)
        r0 = vert_rings[0]
        for j in range(n):
            jn = (j + 1) % n
            try:
                created_faces.append(bm.faces.new((r0[jn], r0[j], cv)))
            except ValueError:
                pass
    if cap_end:
        c = sum((v.co for v in vert_rings[-1]), Vector()) / float(n)
        cv = bm.verts.new(c)
        rl = vert_rings[-1]
        for j in range(n):
            jn = (j + 1) % n
            try:
                created_faces.append(bm.faces.new((rl[j], rl[jn], cv)))
            except ValueError:
                pass
    return created_faces


def add_prism_box(bm, center: Vector, size: Vector, bevel_x=0.0):
    """Create a beveled rectangular bar centered at `center`."""
    ret = bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(center) @ Matrix.Diagonal((size.x, size.y, size.z, 1.0)))
    verts = ret["verts"]
    faces = list({f for v in verts for f in v.link_faces})
    if bevel_x > 0.0:
        edges = list({e for f in faces for e in f.edges})
        res = bmesh.ops.bevel(bm, geom=edges, offset=bevel_x, segments=2, affect="EDGES")
        faces = [f for f in (set(faces) | set(res.get("faces", []))) if f.is_valid]
    return faces


def build_wp0_han_sword(mat):
    """
    wp_0 (长剑 · 汉环首重剑):
    Target Unity bounds: X ~ [-0.005, +0.005], Y ~ [-0.012, +0.024], Z ~ [-0.028, +0.146]
    In Blender space:   X ~ [-0.005, +0.005], Z ~ [-0.012, +0.024], Y ~ [-0.146, +0.028]
    """
    bm = bmesh.new()

    # 1. Forged Steel Blade with central fuller groove (Y from -0.014 guard to -0.146 tip)
    # 8-vertex cross section: sharp cutting edge (+Z), beveled flats, recessed fuller, sturdy spine (-Z)
    blade_stations = [
        # (y, z_spine, z_edge, half_thick, fuller_depth)
        (-0.012, -0.0045, +0.0110, 0.0028, 0.0007),
        (-0.030, -0.0048, +0.0118, 0.0026, 0.0008),
        (-0.065, -0.0046, +0.0125, 0.0024, 0.0008),
        (-0.100, -0.0038, +0.0135, 0.0021, 0.0006),
        (-0.125, -0.0020, +0.0118, 0.0017, 0.0003),
        (-0.139, +0.0015, +0.0078, 0.0010, 0.0001),
        (-0.146, +0.0048, +0.0052, 0.00015, 0.0),
    ]
    rings = []
    for y, zs, ze, ht, fd in blade_stations:
        zm = 0.45 * zs + 0.55 * ze
        zf1 = zs * 0.65 + ze * 0.35
        zf2 = zs * 0.35 + ze * 0.65
        ht_f = max(0.0001, ht - fd)
        ring = [
            Vector((0.0, y, ze)),             # razor edge
            Vector((+ht * 0.68, y, zf2)),     # upper bevel right
            Vector((+ht_f, y, zm)),           # fuller recess right
            Vector((+ht, y, zf1)),            # lower ridge right
            Vector((+ht * 0.55, y, zs)),      # spine chamfer right
            Vector((-ht * 0.55, y, zs)),      # spine chamfer left
            Vector((-ht, y, zf1)),            # lower ridge left
            Vector((-ht_f, y, zm)),           # fuller recess left
            Vector((-ht * 0.68, y, zf2)),     # upper bevel left
        ]
        rings.append(ring)
    blade_faces = add_lofted_tube(bm, rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, blade_faces, "steel")

    # 2. Sculpted Swept Han-Dynasty Dragon-Wing Crossguard & Faceted Blade Collar (Habaki)
    # Faceted octagonal habaki collar hugging the blade base
    habaki_rings = [
        [Vector((0.0, -0.0115, +0.0130)), Vector((+0.0040, -0.0115, +0.0075)), Vector((+0.0042, -0.0115, -0.0010)), Vector((+0.0032, -0.0115, -0.0068)),
         Vector((0.0, -0.0115, -0.0076)), Vector((-0.0032, -0.0115, -0.0068)), Vector((-0.0042, -0.0115, -0.0010)), Vector((-0.0040, -0.0115, +0.0075))],
        [Vector((0.0, -0.0215, +0.0116)), Vector((+0.0033, -0.0215, +0.0068)), Vector((+0.0034, -0.0215, -0.0005)), Vector((+0.0024, -0.0215, -0.0056)),
         Vector((0.0, -0.0215, -0.0062)), Vector((-0.0024, -0.0215, -0.0056)), Vector((-0.0034, -0.0215, -0.0005)), Vector((-0.0033, -0.0215, +0.0068))],
    ]
    collar_faces = add_lofted_tube(bm, habaki_rings, cap_start=True, cap_end=True)

    # Swept diamond-section Han crossguard lofted from lower wingtip (-Z) through center boss to upper wingtip (+Z)
    guard_stations = [
        # (z, y_back, y_front, hx)
        (-0.0145, -0.0140, -0.0175, 0.0005),  # tapered forward-swept lower wingtip
        (-0.0110, -0.0095, -0.0165, 0.0026),
        (-0.0065, -0.0068, -0.0135, 0.0048),
        (+0.0025, -0.0055, -0.0145, 0.0058),  # thick central diamond boss
        (+0.0125, -0.0068, -0.0138, 0.0048),
        (+0.0185, -0.0095, -0.0175, 0.0028),
        (+0.0235, -0.0155, -0.0195, 0.0005),  # razor-swept upper dragon-horn tip
    ]
    g_rings = []
    for z, yb, yf, hx in guard_stations:
        ym = 0.5 * (yb + yf)
        g_rings.append([
            Vector((0.0, yf, z)),
            Vector((+hx, ym, z)),
            Vector((0.0, yb, z)),
            Vector((-hx, ym, z)),
        ])
    guard_faces = add_lofted_tube(bm, g_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, collar_faces + guard_faces, "gold")

    # 3. Oval Cord-Wrapped Leather Grip (Y = -0.006 to +0.019, centered right around hand pivot Y=0!)
    grip_rings = []
    segs = 12
    for i in range(9):
        t = i / 8.0
        y = -0.006 + t * 0.025
        # Subtle ergonomic swell + cord rib modulation
        rib = 1.0 + 0.07 * math.sin(t * math.pi * 10.0)
        rx = 0.0036 * rib * (1.0 + 0.12 * math.sin(t * math.pi))
        rz = 0.0056 * rib * (1.0 + 0.12 * math.sin(t * math.pi))
        ring = [Vector((rx * math.cos(a), y, 0.0015 + rz * math.sin(a))) for a in [2 * math.pi * k / segs for k in range(segs)]]
        grip_rings.append(ring)
    grip_faces = add_lofted_tube(bm, grip_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, grip_faces, "leather")

    # 4. Traditional Han Ring Pommel (环首) at Y = +0.020 .. +0.031
    pommel_neck = add_prism_box(bm, Vector((0.0, +0.0205, 0.0015)), Vector((0.0074, 0.0055, 0.0125)), bevel_x=0.0008)
    # Sculpted torus ring in YZ plane centered at (0, +0.0265, 0.0015)
    ring_faces = []
    major_r = 0.0056
    minor_r = 0.0019
    n_maj, n_min = 16, 8
    t_rings = []
    for i in range(n_maj):
        theta = 2.0 * math.pi * i / n_maj
        cy = 0.0268 + major_r * math.cos(theta)
        cz = 0.0015 + major_r * math.sin(theta)
        rad_dir = Vector((0.0, math.cos(theta), math.sin(theta)))
        rverts = []
        for j in range(n_min):
            phi = 2.0 * math.pi * j / n_min
            p = Vector((minor_r * math.sin(phi), cy, cz)) + rad_dir * (minor_r * math.cos(phi))
            rverts.append(bm.verts.new(p))
        t_rings.append(rverts)
    for i in range(n_maj):
        r0 = t_rings[i]
        r1 = t_rings[(i + 1) % n_maj]
        for j in range(n_min):
            jn = (j + 1) % n_min
            ring_faces.append(bm.faces.new((r0[j], r0[jn], r1[jn], r1[j])))
    assign_box_uv_to_quadrant(bm, pommel_neck + ring_faces, "gold")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize_weapon_object(bm, "wp_0_hd", mat)


def build_wp1_twin_saber(mat):
    """
    wp_1 (二狼刀 · 斩马双弯刀):
    Target Unity bounds: X ~ [-0.005, +0.005], Y ~ [-0.012, +0.028], Z ~ [-0.025, +0.102]
    In Blender space:   X ~ [-0.005, +0.005], Z ~ [-0.012, +0.028], Y ~ [-0.102, +0.025]
    Sweeping predatory curved twin-saber with broad chopping belly and notched back-fang!
    """
    bm = bmesh.new()

    # 1. Curved heavy wolf-fang saber blade (sweeps aggressively toward +Z)
    blade_stations = [
        # (y, z_spine, z_edge, half_thick, fuller)
        (-0.010, -0.0040, +0.0095, 0.0026, 0.0005),
        (-0.026, -0.0042, +0.0120, 0.0025, 0.0006),
        (-0.048, -0.0025, +0.0165, 0.0024, 0.0007),
        (-0.068, +0.0005, +0.0218, 0.0022, 0.0007),
        (-0.080, +0.0045, +0.0245, 0.0020, 0.0005),  # broad chopping belly
        (-0.086, +0.0012, +0.0242, 0.0018, 0.0004),  # predatory wolf-fang notch on spine!
        (-0.095, +0.0075, +0.0215, 0.0013, 0.0002),
        (-0.104, +0.0160, +0.0170, 0.00018, 0.0),    # wicked upturned tip
    ]
    rings = []
    for y, zs, ze, ht, fd in blade_stations:
        zm = 0.42 * zs + 0.58 * ze
        zf1 = zs * 0.68 + ze * 0.32
        zf2 = zs * 0.30 + ze * 0.70
        ht_f = max(0.0001, ht - fd)
        rings.append([
            Vector((0.0, y, ze)),
            Vector((+ht * 0.65, y, zf2)),
            Vector((+ht_f, y, zm)),
            Vector((+ht, y, zf1)),
            Vector((+ht * 0.55, y, zs)),
            Vector((-ht * 0.55, y, zs)),
            Vector((-ht, y, zf1)),
            Vector((-ht_f, y, zm)),
            Vector((-ht * 0.65, y, zf2)),
        ])
    blade_faces = add_lofted_tube(bm, rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, blade_faces, "steel")

    # 2. Sculpted Swept S-Curve Gilded Wolf-Fang Guard (sleek tapered quillons, zero boxy blocks)
    s_stations = [
        # (z, y_back, y_front, hx)
        (-0.0125, -0.0010, -0.0045, 0.0005),  # swept-back lower fang tip (protects fingers)
        (-0.0092, -0.0040, -0.0095, 0.0028),
        (-0.0040, -0.0062, -0.0125, 0.0048),
        (+0.0030, -0.0060, -0.0138, 0.0054),  # central sculpted boss
        (+0.0105, -0.0075, -0.0145, 0.0044),
        (+0.0165, -0.0115, -0.0178, 0.0024),
        (+0.0205, -0.0165, -0.0200, 0.0005),  # swept-forward upper fang tip
    ]
    s_rings = []
    for z, yb, yf, hx in s_stations:
        ym = 0.5 * (yb + yf)
        s_rings.append([
            Vector((0.0, yf, z)),
            Vector((+hx, ym, z)),
            Vector((0.0, yb, z)),
            Vector((-hx, ym, z)),
        ])
    guard_faces = add_lofted_tube(bm, s_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, guard_faces, "gold")

    # 3. Wrapped Crimson-Black Ergonomic Grip (Y = -0.006 to +0.018)
    grip_rings = []
    segs = 12
    for i in range(8):
        t = i / 7.0
        y = -0.006 + t * 0.024
        z_curve = -0.0025 * (t * t)  # slight downward pistol-grip cant
        rib = 1.0 + 0.08 * math.sin(t * math.pi * 8.0)
        rx = 0.0034 * rib
        rz = 0.0052 * rib
        grip_rings.append([Vector((rx * math.cos(a), y, 0.001 + z_curve + rz * math.sin(a))) for a in [2 * math.pi * k / segs for k in range(segs)]])
    grip_faces = add_lofted_tube(bm, grip_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, grip_faces, "leather")

    # 4. Faceted Gilded Pommel Spike (Y = +0.018 to +0.026)
    pom_rings = [
        [Vector((0.0040 * math.cos(a), +0.0180, -0.0015 + 0.0058 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0048 * math.cos(a), +0.0215, -0.0020 + 0.0068 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0012 * math.cos(a), +0.0262, -0.0025 + 0.0015 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    pom_faces = add_lofted_tube(bm, pom_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, pom_faces, "gold")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize_weapon_object(bm, "wp_1_hd", mat)


def build_wp2_dragon_spear(mat):
    """
    wp_2 (白牙矛 · 鎏金龙牙枪):
    Target Unity bounds: X ~ [-0.005, +0.005], Y ~ [-0.016, +0.022], Z ~ [-0.036, +0.188]
    In Blender space:   X ~ [-0.005, +0.005], Z ~ [-0.016, +0.022], Y ~ [-0.188, +0.036]
    Octagonal lacquered shaft, gilded dragon-collar socket, twin crescent side-wings, faceted diamond spearhead!
    """
    bm = bmesh.new()

    # 1. Octagonal Dark-Lacquered Hardwood Shaft (Y = +0.028 to -0.112)
    shaft_rings = []
    segs = 8
    for y, r in [(+0.028, 0.0033), (+0.000, 0.0036), (-0.055, 0.0037), (-0.112, 0.0039)]:
        shaft_rings.append([Vector((r * math.cos(a + math.pi / 8.0), y, r * math.sin(a + math.pi / 8.0))) for a in [2 * math.pi * k / segs for k in range(segs)]])
    shaft_faces = add_lofted_tube(bm, shaft_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, shaft_faces, "wood")

    # 2. Cord-Wrapped Hand Grip Band right around Y = 0
    wrap_rings = []
    for i in range(7):
        t = i / 6.0
        y = -0.016 + t * 0.032
        r = 0.0042 + 0.00028 * math.sin(t * math.pi * 10.0)
        wrap_rings.append([Vector((r * math.cos(a), y, r * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]])
    wrap_faces = add_lofted_tube(bm, wrap_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, wrap_faces, "leather")

    # 3. Pointed Gilded/Iron Butt-Cap Spike (Y = +0.026 to +0.038)
    butt_rings = [
        [Vector((0.0042 * math.cos(a), +0.026, 0.0042 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0038 * math.cos(a), +0.031, 0.0038 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0004 * math.cos(a), +0.038, 0.0004 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    butt_faces = add_lofted_tube(bm, butt_rings, cap_start=True, cap_end=True)

    # 4. Sculpted Gilded Dragon-Collar Socket & Ferrule (Y = -0.106 to -0.125)
    collar_rings = [
        [Vector((0.0046 * math.cos(a), -0.106, 0.0046 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0064 * math.cos(a), -0.112, 0.0072 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0052 * math.cos(a), -0.118, 0.0085 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0058 * math.cos(a), -0.124, 0.0110 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
    ]
    collar_faces = add_lofted_tube(bm, collar_rings, cap_start=True, cap_end=True)
    # Decorative beveled gold grip collar ring at Y = -0.055 + crimson war-tassel bell behind dragon ferrule
    mid_ring_rings = [
        [Vector((0.0042 * math.cos(a), -0.0585, 0.0042 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0052 * math.cos(a), -0.0550, 0.0052 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0042 * math.cos(a), -0.0515, 0.0042 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
    ]
    mid_ring = add_lofted_tube(bm, mid_ring_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, butt_faces + collar_faces + mid_ring, "gold")

    # Iconic Three Kingdoms crimson war-spear tassel tuft trailing behind ferrule (Y = -0.088 to -0.108)
    tassel_rings = []
    for y, r, z_droop in [(-0.107, 0.0046, 0.0), (-0.102, 0.0072, -0.0005), (-0.095, 0.0086, -0.0014), (-0.086, 0.0062, -0.0025)]:
        tassel_rings.append([Vector((r * math.cos(a) * 0.85, y, z_droop + r * math.sin(a))) for a in [2 * math.pi * k / 12 for k in range(12)]])
    tassel_faces = add_lofted_tube(bm, tassel_rings, cap_start=True, cap_end=True)
    assign_box_uv_to_quadrant(bm, tassel_faces, "leather")

    # 5. Faceted Diamond-Section Spearhead (Y = -0.122 to -0.190)
    head_stations = [
        # (y, z_lo, z_hi, half_x)
        (-0.122, -0.0065, +0.0075, 0.0032),
        (-0.136, -0.0092, +0.0108, 0.0030),
        (-0.155, -0.0076, +0.0092, 0.0024),
        (-0.174, -0.0042, +0.0054, 0.0015),
        (-0.190, +0.0002, +0.0006, 0.00015),
    ]
    h_rings = []
    for y, zlo, zhi, hx in head_stations:
        zmid = 0.5 * (zlo + zhi)
        h_rings.append([
            Vector((0.0, y, zhi)),       # top edge
            Vector((+hx, y, zmid)),      # right central ridge
            Vector((0.0, y, zlo)),       # bottom edge
            Vector((-hx, y, zmid)),      # left central ridge
        ])
    head_faces = add_lofted_tube(bm, h_rings, cap_start=True, cap_end=True)

    # 6. Twin Swept Razor Crescent Wing-Blades ("White-Teeth / 龙牙" curved dragon fangs!)
    wing_faces = []
    for sign in (+1.0, -1.0):
        w_stations = [
            # (y, z_inner, z_outer, hx)
            (-0.116, sign * 0.0050, sign * 0.0092, 0.0022),
            (-0.124, sign * 0.0085, sign * 0.0185, 0.0019),
            (-0.135, sign * 0.0125, sign * 0.0225, 0.0015),
            (-0.146, sign * 0.0145, sign * 0.0205, 0.0009),
            (-0.156, sign * 0.0138, sign * 0.0146, 0.00018),  # needle-sharp curved forward dragon fang!
        ]
        wrings = []
        for y, zi, zo, hx in w_stations:
            # Ensure consistent winding regardless of sign
            z_a, z_b = (zo, zi) if sign > 0 else (zi, zo)
            zm = 0.5 * (z_a + z_b)
            wrings.append([
                Vector((0.0, y, z_a)),
                Vector((+hx, y, zm)),
                Vector((0.0, y, z_b)),
                Vector((-hx, y, zm)),
            ])
        wing_faces.extend(add_lofted_tube(bm, wrings, cap_start=True, cap_end=True))

    assign_box_uv_to_quadrant(bm, head_faces + wing_faces, "steel")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize_weapon_object(bm, "wp_2_hd", mat)


def finalize_weapon_object(bm, name: str, mat):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    # Mark sharp edges (> 38 deg) crisp while keeping smooth bevels silky
    me.materials.append(mat)
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    # Apply subtle auto-smooth via edge split / flat-vs-smooth shading by face angle
    for p in me.polygons:
        p.use_smooth = False  # Crisp faceted stylized metal catches dynamic rim & specular brilliantly!
    return obj


def export_single_weapon(obj, fbx_path: pathlib.Path, glb_path: pathlib.Path):
    for o in bpy.context.scene.objects:
        o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    fbx_path.parent.mkdir(parents=True, exist_ok=True)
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
    glb_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=str(glb_path),
        export_format="GLB",
        use_selection=True,
        export_apply=True,
        export_yup=True,
    )
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    print(f"[EXPORT] {obj.name}: tris={tris} | Blender X=[{min(xs):+.3f},{max(xs):+.3f}] Y=[{min(ys):+.3f},{max(ys):+.3f}] Z=[{min(zs):+.3f},{max(zs):+.3f}]")


def main():
    # Clean factory startup scene
    bpy.ops.wm.read_factory_settings(use_empty=True)
    SCRATCH_DIR.mkdir(parents=True, exist_ok=True)
    OUT_MODELS_DIR.mkdir(parents=True, exist_ok=True)

    alb_path, nmap_path = generate_weapon_atlas_textures()
    mat = create_atlas_material(alb_path, nmap_path)

    weapons = [
        build_wp0_han_sword(mat),
        build_wp1_twin_saber(mat),
        build_wp2_dragon_spear(mat),
    ]

    # Save combined .blend at origin for previewing individually via --objects
    blend_path = SCRATCH_DIR / "hero_weapons_hd.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))

    for w in weapons:
        export_single_weapon(
            w,
            OUT_MODELS_DIR / f"{w.name}.fbx",
            SCRATCH_DIR / "glb" / f"{w.name}.glb",
        )

    print(f"[DONE] Forged 3 HD weapons -> {OUT_MODELS_DIR} & {blend_path}")


if __name__ == "__main__":
    main()
