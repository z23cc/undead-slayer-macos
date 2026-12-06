"""
Blender 5.2+ Headless Script: Forge remaining 6 Shop Legendary 3D Weapons (wp_19 .. wp_24),
completing 100% of all 10 Shop/Legendary Weapons (wp_16..25) + 3 Starter Archetypes (wp_0..2).
Reuses the existing wp_legendary_atlas.png & wp_legendary_atlas_n.png PBR textures.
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
ALB_PATH = ROOT / "Assets/_Project/Art/Textures/wp_legendary_atlas.png"
NMAP_PATH = ROOT / "Assets/_Project/Art/Textures/NormalMaps/wp_legendary_atlas_n.png"
SCRATCH_DIR = pathlib.Path("/Users/duange/.gemini/antigravity/brain/5b85a02d-cf0a-4c89-86e4-86bdcb10e8cb/scratch/blender_weapons")


def create_material():
    mat = bpy.data.materials.new("wp_legendary_atlas_mat")
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")

    tex_alb = nodes.new("ShaderNodeTexImage")
    tex_alb.image = bpy.data.images.load(str(ALB_PATH))
    links.new(tex_alb.outputs["Color"], bsdf.inputs["Base Color"])

    tex_n = nodes.new("ShaderNodeTexImage")
    tex_n.image = bpy.data.images.load(str(NMAP_PATH))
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


def build_wp19_seven_barb_cleaver(mat):
    """
    wp_19 (七之刀 / Barbs):
    Target Unity bounds: X=[-0.006,+0.006], Y=[-0.022,+0.048], Z=[-0.042,+0.143]
    Curved swept demon-steel cleaver rising to Z=+0.047 with serrated spine teeth!
    """
    bm = bmesh.new()
    stations = [
        (-0.012, -0.006, +0.014, 0.0034),
        (-0.036, -0.004, +0.021, 0.0033),
        (-0.058, +0.002, +0.031, 0.0032),
        (-0.072, -0.004, +0.036, 0.0030),  # serration notch 1
        (-0.088, +0.009, +0.043, 0.0028),
        (-0.102, +0.004, +0.047, 0.0026),  # serration notch 2 & broad belly
        (-0.122, +0.018, +0.046, 0.0020),
        (-0.143, +0.035, +0.037, 0.00025), # wicked curved cleaver tip
    ]
    rings = []
    for y, zs, ze, hx in stations:
        zm = 0.45 * zs + 0.55 * ze
        rings.append([
            Vector((0.0, y, ze)), Vector((+hx * 0.7, y, 0.5 * (zm + ze))), Vector((+hx, y, zm)),
            Vector((+hx * 0.65, y, 0.5 * (zs + zm))), Vector((0.0, y, zs)),
            Vector((-hx * 0.65, y, 0.5 * (zs + zm))), Vector((-hx, y, zm)), Vector((-hx * 0.7, y, 0.5 * (zm + ze))),
        ])
    assign_uv(bm, add_loft(bm, rings), "demon")

    # Swept gold guard (Z = -0.022 to +0.024) + flared pommel (Y = +0.042)
    g_st = [
        (-0.022, -0.006, -0.010, 0.0006), (-0.012, -0.007, -0.014, 0.0042),
        (+0.003, -0.006, -0.016, 0.0060), (+0.016, -0.009, -0.018, 0.0040),
        (+0.024, -0.016, -0.021, 0.0006),
    ]
    gr = [[Vector((0.0, yf, z)), Vector((+hx, 0.5 * (yb + yf), z)), Vector((0.0, yb, z)), Vector((-hx, 0.5 * (yb + yf), z))] for z, yb, yf, hx in g_st]
    pr = [
        [Vector((0.0042 * math.cos(a), +0.026, -0.002 + 0.0056 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0058 * math.cos(a), +0.034, -0.003 + 0.0095 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0006 * math.cos(a), +0.042, -0.004 + 0.0012 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    assign_uv(bm, add_loft(bm, gr) + add_loft(bm, pr), "gold")

    # Crimson grip (Y = -0.008 to +0.027)
    grip = [[Vector((0.0038 * math.cos(a), -0.008 + (i / 7.0) * 0.035, -0.002 * (i / 7.0) + 0.0056 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]] for i in range(8)]
    assign_uv(bm, add_loft(bm, grip), "crimson")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_19_hd", mat)


def build_wp20_destiny_hook_blade(mat):
    """
    wp_20 (极云剑 / Destiny Twin Crescent Hook):
    Target Unity bounds: X=[-0.004,+0.004], Y=[-0.056,+0.006], Z=[-0.049,+0.076]
    Compact hooked celestial moon-scythe curving steeply to Z=-0.056 with rear counterbalance fang!
    """
    bm = bmesh.new()
    # Curved downward crescent scythe blade (Y = -0.010 to -0.076, curving down to Z = -0.056)
    stations = [
        (-0.010, -0.010, +0.005, 0.0030),
        (-0.024, -0.022, +0.004, 0.0028),
        (-0.042, -0.038, -0.004, 0.0026),
        (-0.058, -0.052, -0.018, 0.0022),
        (-0.070, -0.056, -0.034, 0.0014),
        (-0.076, -0.051, -0.048, 0.0002),
    ]
    rings = []
    for y, ze, zs, hx in stations:
        zm = 0.5 * (ze + zs)
        rings.append([Vector((0.0, y, zs)), Vector((+hx, y, zm)), Vector((0.0, y, ze)), Vector((-hx, y, zm))])
    # Rear counterbalance spike blade (Y = +0.024 to +0.049)
    rear_st = [
        (+0.024, -0.005, +0.005, 0.0026),
        (+0.036, -0.008, +0.004, 0.0020),
        (+0.049, -0.003, -0.001, 0.0002),
    ]
    rear_r = [[Vector((0.0, y, zs)), Vector((+hx, y, 0.5 * (ze + zs))), Vector((0.0, y, ze)), Vector((-hx, y, 0.5 * (ze + zs)))] for y, ze, zs, hx in rear_st]
    assign_uv(bm, add_loft(bm, rings) + add_loft(bm, rear_r), "celestial")

    # Gold knuckle collar & rear ferrule
    collar = [
        [Vector((0.0040 * math.cos(a), -0.006, 0.0052 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0044 * math.cos(a), -0.014, -0.003 + 0.0085 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
    ]
    rear_c = [
        [Vector((0.0040 * math.cos(a), +0.018, 0.0050 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0044 * math.cos(a), +0.026, 0.0064 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
    ]
    assign_uv(bm, add_loft(bm, collar) + add_loft(bm, rear_c), "gold")

    # Crimson grip (Y = -0.008 to +0.020)
    grip = [[Vector((0.0034 * math.cos(a), -0.008 + (i / 6.0) * 0.028, 0.0048 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]] for i in range(7)]
    assign_uv(bm, add_loft(bm, grip), "crimson")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_20_hd", mat)


def build_wp21_sovereign_double_halberd(mat):
    """
    wp_21 (越王九天剑 / Runed Sovereign Double-Crescent Halberd):
    Target Unity bounds: X=[-0.014,+0.014], Y=[-0.066,+0.070], Z=[-0.058,+0.198]
    Iconic symmetrical double-crescent battle-axe halberd (Z = -0.065..+0.068) + piercing spear tip!
    """
    bm = bmesh.new()

    # 1. Heavy Octagonal Crimson Shaft (Y = +0.048 to -0.118)
    shaft = [[Vector((0.0045 * math.cos(a + math.pi / 8), y, 0.0045 * math.sin(a + math.pi / 8))) for a in [2 * math.pi * k / 8 for k in range(8)]] for y in (+0.048, 0.0, -0.060, -0.118)]
    assign_uv(bm, add_loft(bm, shaft), "crimson")

    # 2. Gold Butt Spike (Y = +0.058) + Grand Sculpted Imperial Axle Hub (Y = -0.110 to -0.148)
    butt = [
        [Vector((0.0056 * math.cos(a), +0.046, 0.0056 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0072 * math.cos(a), +0.051, 0.0072 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0006 * math.cos(a), +0.058, 0.0006 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    hub = [
        [Vector((0.0075 * math.cos(a), -0.110, 0.0085 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0135 * math.cos(a), -0.128, 0.0165 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0085 * math.cos(a), -0.146, 0.0115 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
    ]
    assign_uv(bm, add_loft(bm, butt) + add_loft(bm, hub), "gold")

    # 3. Central Faceted Celestial Spear Tip (Y = -0.140 to -0.198)
    tip_st = [(-0.140, 0.011, 0.0042), (-0.162, 0.012, 0.0036), (-0.182, 0.007, 0.0022), (-0.198, 0.0002, 0.0002)]
    tip_r = [[Vector((0.0, y, +hz)), Vector((+hx, y, 0.0)), Vector((0.0, y, -hz)), Vector((-hx, y, 0.0))] for y, hz, hx in tip_st]
    blade_faces = add_loft(bm, tip_r)

    # 4. Twin Sweeping Symmetrical Crescent Axe Blades (Z = +0.068 and Z = -0.065!)
    for sign in (+1.0, -1.0):
        # Loft outward from hub along Z so the curved crescent edge sweeps boldly forward and backward
        axe_st = [
            # (z_abs, y_back, y_front, hx)
            (0.012, -0.116, -0.140, 0.0044),
            (0.028, -0.106, -0.152, 0.0036),
            (0.048, -0.095, -0.166, 0.0024),
            (0.066, -0.088, -0.172, 0.0003),  # razor wide crescent axe edge!
        ]
        ar = []
        for za, yb, yf, hx in axe_st:
            z = sign * za
            ym = 0.5 * (yb + yf)
            pts = [Vector((0.0, yf, z)), Vector((+hx, ym, z)), Vector((0.0, yb, z)), Vector((-hx, ym, z))]
            ar.append(pts if sign > 0 else list(reversed(pts)))
        blade_faces.extend(add_loft(bm, ar))

    assign_uv(bm, blade_faces, "celestial")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_21_hd", mat)


def build_wp22_deliverer_jian(mat):
    """
    wp_22 (死印剑 / Soul Deliverer Cursed Jian):
    Target Unity bounds: X=[-0.004,+0.004], Y=[-0.016,+0.021], Z=[-0.027,+0.155]
    Razor-sleek cursed crimson-veined straight longsword with fang-cross guard!
    """
    bm = bmesh.new()
    stations = [
        (-0.012, -0.007, +0.010, 0.0028),
        (-0.055, -0.007, +0.011, 0.0026),
        (-0.105, -0.006, +0.011, 0.0022),
        (-0.136, -0.003, +0.008, 0.0014),
        (-0.155, +0.002, +0.003, 0.00018),
    ]
    rings = [[Vector((0.0, y, ze)), Vector((+hx, y, 0.5 * (zs + ze))), Vector((0.0, y, zs)), Vector((-hx, y, 0.5 * (zs + ze)))] for y, zs, ze, hx in stations]
    assign_uv(bm, add_loft(bm, rings), "demon")

    # Cross-fang gold guard (Z = -0.016..+0.021) + spiked pommel (Y = +0.027)
    g_st = [
        (-0.016, -0.014, -0.018, 0.0005), (-0.008, -0.008, -0.014, 0.0034),
        (+0.002, -0.006, -0.016, 0.0042), (+0.012, -0.008, -0.015, 0.0034),
        (+0.021, -0.015, -0.020, 0.0005),
    ]
    gr = [[Vector((0.0, yf, z)), Vector((+hx, 0.5 * (yb + yf), z)), Vector((0.0, yb, z)), Vector((-hx, 0.5 * (yb + yf), z))] for z, yb, yf, hx in g_st]
    pr = [
        [Vector((0.0035 * math.cos(a), +0.018, 0.001 + 0.0048 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0044 * math.cos(a), +0.023, 0.001 + 0.0062 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0005 * math.cos(a), +0.027, 0.001 + 0.0008 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    assign_uv(bm, add_loft(bm, gr) + add_loft(bm, pr), "gold")

    grip = [[Vector((0.0030 * math.cos(a), -0.007 + (i / 6.0) * 0.026, 0.001 + 0.0046 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]] for i in range(7)]
    assign_uv(bm, add_loft(bm, grip), "crimson")

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_22_hd", mat)


def build_wp23_royal_katar_blade(mat):
    """
    wp_23 (太祖天剑 / Royal Wide-Wing Twin Katar-Blade):
    Target Unity bounds: X=[-0.026,+0.026], Y=[-0.033,+0.007], Z=[-0.025,+0.090]
    Unique wide 3D twin-pronged golden imperial katar / knuckle-blade (X width 0.052)!
    """
    bm = bmesh.new()

    # 1. Central Crimson Grip (Y = -0.008 to +0.020)
    grip = [[Vector((0.0042 * math.cos(a), -0.008 + (i / 6.0) * 0.028, 0.0046 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]] for i in range(7)]
    assign_uv(bm, add_loft(bm, grip), "crimson")

    # 2. Wide Sculpted Golden Imperial Wing-Knuckle Arch spanning X = -0.025 .. +0.025!
    arch_st = [
        # (x, y_back, y_front, z_lo, z_hi)
        (-0.025, -0.010, -0.028, -0.020, +0.004),
        (-0.015, -0.008, -0.022, -0.026, +0.006),
        (0.000,  -0.006, -0.020, -0.030, +0.007),
        (+0.015, -0.008, -0.022, -0.026, +0.006),
        (+0.025, -0.010, -0.028, -0.020, +0.004),
    ]
    ar = [[Vector((x, yf, zhi)), Vector((x, yf, zlo)), Vector((x, yb, zlo)), Vector((x, yb, zhi))] for x, yb, yf, zlo, zhi in arch_st]
    pom = [
        [Vector((0.0052 * math.cos(a), +0.018, 0.0054 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0010 * math.cos(a), +0.025, 0.0010 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    assign_uv(bm, add_loft(bm, ar) + add_loft(bm, pom), "gold")

    # 3. Three Radiant Piercing Imperial Blades (Center main blade Y=-0.090 + Twin flanking blades at X=±0.021!)
    b_faces = []
    # Main central blade
    c_st = [(-0.016, -0.018, +0.005, 0.0065), (-0.048, -0.022, +0.004, 0.0052), (-0.074, -0.015, +0.002, 0.0030), (-0.090, -0.006, -0.004, 0.0003)]
    cr = [[Vector((0.0, y, zs)), Vector((+hx, y, 0.5 * (ze + zs))), Vector((0.0, y, ze)), Vector((-hx, y, 0.5 * (ze + zs)))] for y, ze, zs, hx in c_st]
    b_faces.extend(add_loft(bm, cr))

    # Flanking twin wing blades at X = ±0.021
    for sx in (-1.0, +1.0):
        xc = sx * 0.020
        f_st = [(-0.018, -0.022, +0.003, 0.0045), (-0.048, -0.028, -0.002, 0.0034), (-0.072, -0.022, -0.018, 0.0003)]
        fr = [[Vector((xc, y, zs)), Vector((xc + hx, y, 0.5 * (ze + zs))), Vector((xc, y, ze)), Vector((xc - hx, y, 0.5 * (ze + zs)))] for y, ze, zs, hx in f_st]
        b_faces.extend(add_loft(bm, fr))

    assign_uv(bm, b_faces, "celestial")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_23_hd", mat)


def build_wp24_demon_trident_lance(mat):
    """
    wp_24 (前轮魔刀 / Obsidian Demon Trident-Lance):
    Target Unity bounds: X=[-0.007,+0.007], Y=[-0.021,+0.020], Z=[-0.055,+0.198]
    Long symmetrical obsidian-crimson demon trident spear with curved outer prongs!
    """
    bm = bmesh.new()

    # 1. Octagonal Dark-Crimson Shaft (Y = +0.044 to -0.114)
    shaft = [[Vector((0.0038 * math.cos(a + math.pi / 8), y, 0.0038 * math.sin(a + math.pi / 8))) for a in [2 * math.pi * k / 8 for k in range(8)]] for y in (+0.044, 0.0, -0.055, -0.114)]
    assign_uv(bm, add_loft(bm, shaft), "crimson")

    # 2. Gold Spiked Butt (Y=+0.055) + Demon Crown Ferrule Collar (Y=-0.108..-0.128)
    butt = [
        [Vector((0.0048 * math.cos(a), +0.042, 0.0048 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
        [Vector((0.0006 * math.cos(a), +0.055, 0.0006 * math.sin(a))) for a in [2 * math.pi * k / 8 for k in range(8)]],
    ]
    collar = [
        [Vector((0.0054 * math.cos(a), -0.108, 0.0056 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0070 * math.cos(a), -0.118, 0.0110 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
        [Vector((0.0058 * math.cos(a), -0.128, 0.0125 * math.sin(a))) for a in [2 * math.pi * k / 10 for k in range(10)]],
    ]
    assign_uv(bm, add_loft(bm, butt) + add_loft(bm, collar), "gold")

    # 3. Central Demon Spearhead (Y=-0.125..-0.198) + Twin Symmetrical Demon-Fork Prongs (Z=±0.020)
    c_st = [(-0.125, 0.0085, 0.0034), (-0.152, 0.0095, 0.0030), (-0.178, 0.0060, 0.0019), (-0.198, 0.0002, 0.0002)]
    b_faces = add_loft(bm, [[Vector((0.0, y, +hz)), Vector((+hx, y, 0.0)), Vector((0.0, y, -hz)), Vector((-hx, y, 0.0))] for y, hz, hx in c_st])

    for sign in (+1.0, -1.0):
        p_st = [
            (-0.118, sign * 0.0055, sign * 0.0105, 0.0024),
            (-0.132, sign * 0.0110, sign * 0.0195, 0.0022),
            (-0.150, sign * 0.0135, sign * 0.0205, 0.0017),
            (-0.168, sign * 0.0120, sign * 0.0130, 0.00022),
        ]
        pr = []
        for y, zi, zo, hx in p_st:
            za, zb = (zo, zi) if sign > 0 else (zi, zo)
            zm = 0.5 * (za + zb)
            pr.append([Vector((0.0, y, za)), Vector((+hx, y, zm)), Vector((0.0, y, zb)), Vector((-hx, y, zm))])
        b_faces.extend(add_loft(bm, pr))

    assign_uv(bm, b_faces, "demon")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return finalize(bm, "wp_24_hd", mat)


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
    mat = create_material()

    weapons = [
        build_wp19_seven_barb_cleaver(mat),
        build_wp20_destiny_hook_blade(mat),
        build_wp21_sovereign_double_halberd(mat),
        build_wp22_deliverer_jian(mat),
        build_wp23_royal_katar_blade(mat),
        build_wp24_demon_trident_lance(mat),
    ]

    blend_path = SCRATCH_DIR / "remaining_legendaries_hd.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    for w in weapons:
        export_weapon(w)
    print(f"[DONE] Forged remaining 6 Legendary HD weapons -> {OUT_MODELS_DIR}")


if __name__ == "__main__":
    main()
