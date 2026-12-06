#!/opt/homebrew/bin/python3
"""
Final Stage Combat VFX Texture Remaster (15 Core Slash, Impact & Elemental Textures):
Procedurally synthesizes crisp, high-resolution (256^2 - 1024^2) modern action-RPG
VFX textures matching 100% exact UV flipbook grids (1x1, 2x2, 4x2, 4x4) and additive /
alpha-blended orientations of the 2012 originals, completely replacing 32px-128px
blocky pixel artifacts with razor-sharp Hades/ARPG energy arcs, lightning bolts,
elemental burst flipbooks, and dramatic cracked-earth decals.
"""

import math
import pathlib
import cv2
import numpy as np
from PIL import Image, ImageDraw

ROOT = pathlib.Path(__file__).resolve().parent.parent
TEX = ROOT / "Assets/_Project/Art/Textures"
SCRATCH = pathlib.Path("/Users/duange/.gemini/antigravity/brain/5b85a02d-cf0a-4c89-86e4-86bdcb10e8cb/scratch")
SCRATCH.mkdir(parents=True, exist_ok=True)


def save_rgba(arr: np.ndarray, name: str):
    out = TEX / name
    im = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), mode="RGBA")
    im.save(out, optimize=True)
    print(f"[VFX] {name:22s} -> {im.size[0]}x{im.size[1]} RGBA")
    return im


def fbm_noise(h: int, w: int, seed: int = 1, octaves=(4, 8, 16, 32)):
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    weight = 0.0
    for idx, freq in enumerate(octaves):
        amp = 0.55 ** idx
        small = rng.random((max(2, freq), max(2, freq))).astype(np.float32)
        up = cv2.resize(small, (w, h), interpolation=cv2.INTER_CUBIC)
        acc += up * amp
        weight += amp
    return np.clip(acc / max(weight, 1e-5), 0.0, 1.0)


def make_ef_swordslash(S=512):
    """512x512 razor-sharp arched crescent sword slash wave (matches original top-half arc)."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    nx = (xx / (S - 1)) * 2.0 - 1.0
    ny = (yy / (S - 1)) * 2.0 - 1.0
    # Center slightly below midpoint so crescent arches gracefully across upper 75%
    cy = 0.24
    dx = nx
    dy = ny - cy
    r = np.sqrt(dx * dx + dy * dy)
    ang = np.arctan2(-dy, dx)  # pi/2 at top center, 0 right, pi left

    arc_mask = np.clip(np.sin(np.clip(ang, 0.0, math.pi)) ** 0.72, 0.0, 1.0)
    # Outer razor white-gold blade arc (r ~ 0.86) sweeping inward with feathered motion streaks
    outer_r = 0.88 - 0.06 * (1.0 - arc_mask)
    inner_r = 0.42 + 0.34 * (1.0 - arc_mask) ** 1.3
    band = np.clip((r - inner_r) / np.maximum(outer_r - inner_r, 0.02), 0.0, 1.0)
    outside = np.clip((outer_r + 0.045 - r) / 0.045, 0.0, 1.0)
    inside = np.clip((r - inner_r) / 0.14, 0.0, 1.0)

    # Fine speed-lines along the arc
    n1 = fbm_noise(S, S, seed=11, octaves=(6, 14, 28))
    streak = 0.78 + 0.28 * np.sin(ang * 22.0 + n1 * 5.0) * (1.0 - band * 0.6)
    core = np.exp(-((r - (outer_r - 0.025)) / 0.042) ** 2) * arc_mask
    body = (band ** 1.65) * inside * outside * arc_mask * streak

    intensity = np.clip(body * 0.92 + core * 1.15, 0.0, 1.0)
    alpha = np.clip((body * 0.95 + core * 1.1) * 255.0, 0.0, 255.0)

    rgba = np.zeros((S, S, 4), dtype=np.float32)
    # Warm pearl-gold outer halo -> blazing pure-white razor leading edge
    rgba[:, :, 0] = np.clip(215.0 + 40.0 * core + 35.0 * band, 0, 255) * np.clip(intensity * 1.15, 0, 1)
    rgba[:, :, 1] = np.clip(185.0 + 70.0 * core + 35.0 * band, 0, 255) * np.clip(intensity * 1.12, 0, 1)
    rgba[:, :, 2] = np.clip(145.0 + 110.0 * core + 45.0 * band, 0, 255) * np.clip(intensity * 1.08, 0, 1)
    rgba[:, :, 3] = alpha
    return save_rgba(rgba, "ef_swordslash.png")


def make_ef_swtrail(S=512):
    """512x512 luminous golden-ember shock ring (matches original crisp ring)."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    nx = (xx / (S - 1)) * 2.0 - 1.0
    ny = (yy / (S - 1)) * 2.0 - 1.0
    r = np.sqrt(nx * nx + ny * ny)
    ang = np.arctan2(ny, nx)
    n = fbm_noise(S, S, seed=19, octaves=(8, 16, 32))
    ring_core = np.exp(-((r - 0.84) / 0.024) ** 2)
    ring_halo = np.exp(-((r - 0.83) / 0.068) ** 2) * (0.70 + 0.30 * np.sin(ang * 10.0 + n * 4.0))
    val = np.clip(ring_core * 1.1 + ring_halo * 0.58, 0.0, 1.0)

    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, 0] = np.clip(255.0 * np.clip(val * 1.15, 0, 1), 0, 255)
    rgba[:, :, 1] = np.clip((145.0 + 105.0 * ring_core) * val, 0, 255)
    rgba[:, :, 2] = np.clip((25.0 + 185.0 * (ring_core ** 1.8)) * val, 0, 255)
    rgba[:, :, 3] = np.clip(val * 255.0, 0, 255)
    return save_rgba(rgba, "ef_swtrail.png")


def make_ef_swtrail2(S=512):
    """512x512 dynamic diagonal calligraphic ink-and-steel slash flare."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    u = xx / (S - 1)
    v = yy / (S - 1)
    # Diagonal axis bottom-left -> top-right matching original ef_swtrail2 silhouette
    diag = (u + (1.0 - v)) * 0.5
    perp = (u - (1.0 - v)) * 0.707
    n = fbm_noise(S, S, seed=23, octaves=(6, 12, 24))
    taper = np.maximum(0.0, np.sin(np.clip(diag, 0.0, 1.0) * math.pi)) ** 0.7
    spikes = 0.24 * taper * (0.65 + 0.65 * np.abs(np.sin(diag * 15.0 + n * 3.0)))
    shape = np.clip((spikes - np.abs(perp)) / np.maximum(spikes * 0.35, 0.015), 0.0, 1.0)
    core = np.clip((spikes * 0.55 - np.abs(perp)) / np.maximum(spikes * 0.30, 0.012), 0.0, 1.0)
    edge_fade = np.clip(np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)) * 12.0, 0.0, 1.0)
    a = np.clip(shape * edge_fade, 0.0, 1.0)

    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, 0] = 255.0 * np.clip(0.95 + 0.05 * core, 0, 1) * a
    rgba[:, :, 1] = 255.0 * np.clip(0.92 + 0.08 * core, 0, 1) * a
    rgba[:, :, 2] = 255.0 * np.clip(0.84 + 0.16 * core, 0, 1) * a
    rgba[:, :, 3] = a * 255.0
    return save_rgba(rgba, "ef_swtrail2.png")


def make_weapon_trail(S=512):
    """512x512 tapered multi-filament fiery bronze-gold weapon trail (matches left-to-right wedge)."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    u = xx / (S - 1)  # 0=wide fiery head on left, 1=pointed tail on right
    v = (yy / (S - 1)) * 2.0 - 1.0
    half_w = np.clip(0.92 * (1.0 - u) ** 0.92, 0.01, 1.0)
    env = np.clip((half_w - np.abs(v)) / np.maximum(half_w * 0.38, 0.015), 0.0, 1.0)
    n = fbm_noise(S, S, seed=31, octaves=(8, 16, 32))
    filaments = 0.52 + 0.48 * (np.sin(v * 24.0 + u * 6.0 + n * 4.5) * 0.5 + 0.5)
    tail_fade = np.clip((1.0 - u) ** 1.15, 0.0, 1.0)
    val = np.clip(env * filaments * tail_fade * 1.25, 0.0, 1.0)
    core = np.clip(env * (1.0 - np.abs(v) / np.maximum(half_w, 0.05)) * tail_fade, 0.0, 1.0)

    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, 0] = np.clip((255.0 * val + 80.0 * core), 0, 255)
    rgba[:, :, 1] = np.clip((122.0 * val + 130.0 * (core ** 1.2)), 0, 255)
    rgba[:, :, 2] = np.clip((36.0 * val + 150.0 * (core ** 2.0)), 0, 255)
    rgba[:, :, 3] = np.clip(val * 255.0, 0, 255)
    return save_rgba(rgba, "weapon_trail.png")


def make_pt_slash(S=256):
    """256x256 triple horizontal metallic slash flash (replaces blocky 32x32 pt_slash)."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    u = xx / (S - 1)
    v = yy / (S - 1)
    acc = np.zeros((S, S), dtype=np.float32)
    for cy, sx, sy, w in [(0.24, 0.56, 0.075, 0.72), (0.50, 0.48, 0.095, 1.00), (0.76, 0.58, 0.070, 0.68)]:
        dx = (u - sx) / 0.44
        dy = (v - cy) / sy
        g = np.exp(-(dx * dx * 1.8 + dy * dy * 2.2)) * w
        acc = np.maximum(acc, g)
    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, 0] = np.clip(255.0 * (acc ** 0.75), 0, 255)
    rgba[:, :, 1] = np.clip(235.0 * (acc ** 0.85), 0, 255)
    rgba[:, :, 2] = np.clip(215.0 * (acc ** 1.00), 0, 255)
    rgba[:, :, 3] = np.clip(acc * 255.0, 0, 255)
    return save_rgba(rgba, "pt_slash.png")


def make_pt_ring(S=256):
    """256x256 luminous emerald-jade energy ring (replaces blocky 64x64 pt_ring)."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    nx = (xx / (S - 1)) * 2.0 - 1.0
    ny = (yy / (S - 1)) * 2.0 - 1.0
    r = np.sqrt(nx * nx + ny * ny)
    core = np.exp(-((r - 0.74) / 0.052) ** 2)
    halo = np.exp(-((r - 0.74) / 0.14) ** 2) * 0.55
    a = np.clip(core + halo, 0.0, 1.0)
    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, 0] = np.clip((80.0 * halo + 180.0 * (core ** 1.8)), 0, 255)
    rgba[:, :, 1] = np.clip(255.0 * a, 0, 255)
    rgba[:, :, 2] = np.clip((100.0 * halo + 165.0 * (core ** 1.5)), 0, 255)
    rgba[:, :, 3] = np.clip(a * 255.0, 0, 255)
    return save_rgba(rgba, "pt_ring.png")


def make_ef_circle1(S=512):
    """512x512 crisp vertical shockwave ki-burst flare sheet (matches original vertical ridge band)."""
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    u = xx / (S - 1)
    v = yy / (S - 1)
    n = fbm_noise(S, S, seed=41, octaves=(6, 14, 28))
    wave = 0.50 + 0.12 * np.sin(v * math.pi * 6.0) + 0.08 * (n - 0.5)
    spike_l = 0.22 + 0.22 * np.abs(np.sin(v * math.pi * 4.5 + 0.6)) * (0.7 + 0.4 * n)
    spike_r = 0.18 + 0.16 * np.abs(np.cos(v * math.pi * 5.0))
    dist = np.where(u < wave, (wave - u) / np.maximum(spike_l, 0.05), (u - wave) / np.maximum(spike_r, 0.05))
    mask = np.clip(1.0 - dist, 0.0, 1.0) ** 1.25
    core = np.exp(-((u - wave) / 0.065) ** 2)
    a = np.clip(mask * 0.92 + core * 0.55, 0.0, 1.0)
    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, 0] = np.clip(248.0 * a, 0, 255)
    rgba[:, :, 1] = np.clip((232.0 + 23.0 * core) * a, 0, 255)
    rgba[:, :, 2] = np.clip((224.0 + 31.0 * core) * a, 0, 255)
    rgba[:, :, 3] = np.clip(a * 255.0, 0, 255)
    return save_rgba(rgba, "ef_circle1.png")


def make_ef_crack(S=512):
    """512x512 dramatic radial impact ground fissure decal with deep ink crevices."""
    canvas = np.zeros((S, S), dtype=np.float32)
    glow = np.zeros((S, S), dtype=np.float32)
    cx, cy = S // 2, S // 2
    rng = np.random.default_rng(77)

    # Central shattered crater pit
    cv2.circle(canvas, (cx, cy), int(S * 0.075), 0.92, -1, lineType=cv2.LINE_AA)
    cv2.circle(glow, (cx, cy), int(S * 0.055), 0.55, -1, lineType=cv2.LINE_AA)

    # 16 primary bold jagged fissures radiating wide across the ground decal
    for k in range(16):
        ang = (2.0 * math.pi * k / 16.0) + rng.uniform(-0.14, 0.14)
        x, y = float(cx), float(cy)
        steps = 12
        max_len = S * rng.uniform(0.36, 0.47)
        for st in range(steps):
            t = st / float(steps)
            step_len = (max_len / steps) * rng.uniform(0.85, 1.15)
            ang += rng.uniform(-0.32, 0.32)
            nx = x + math.cos(ang) * step_len
            ny = y + math.sin(ang) * step_len
            thick = max(2, int(round((1.0 - t) * 9.5)))
            cv2.line(canvas, (int(x), int(y)), (int(nx), int(ny)), float(0.98 - t * 0.25), thick, lineType=cv2.LINE_AA)
            if st < 4:
                cv2.line(glow, (int(x), int(y)), (int(nx), int(ny)), float(0.28 * (1.0 - t)), max(1, thick - 4), lineType=cv2.LINE_AA)
            if st in (2, 5, 8) and rng.random() < 0.78:
                bang = ang + rng.choice([-1.0, 1.0]) * rng.uniform(0.42, 0.92)
                bx, by = nx, ny
                for bs in range(5):
                    blen = step_len * 0.80
                    bnx = bx + math.cos(bang) * blen
                    bny = by + math.sin(bang) * blen
                    cv2.line(canvas, (int(bx), int(by)), (int(bnx), int(bny)), float(0.85 - bs * 0.12), max(1, thick - 3), lineType=cv2.LINE_AA)
                    bx, by = bnx, bny
                    bang += rng.uniform(-0.35, 0.35)
            x, y = nx, ny

    # Soft radial boundary fade so decal never clips square edges
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    rad = np.sqrt(((xx - cx) / (S * 0.48)) ** 2 + ((yy - cy) / (S * 0.48)) ** 2)
    radial_fade = np.clip((1.0 - rad) * 2.5, 0.0, 1.0)
    alpha = np.clip(canvas * radial_fade, 0.0, 1.0)
    glow_soft = cv2.GaussianBlur(glow, (9, 9), 2.5) * radial_fade

    rgba = np.zeros((S, S, 4), dtype=np.float32)
    # Deep obsidian crack shadow with faint warm impact dust rim
    rgba[:, :, 0] = np.clip(24.0 + 185.0 * glow_soft, 0, 255)
    rgba[:, :, 1] = np.clip(18.0 + 92.0 * glow_soft, 0, 255)
    rgba[:, :, 2] = np.clip(16.0 + 40.0 * glow_soft, 0, 255)
    rgba[:, :, 3] = np.clip(alpha * 255.0, 0, 255)
    return save_rgba(rgba, "ef_crack.png")


def draw_bolt(core_img, glow_img, p0, p1, rng, jitter, depth, thick):
    if depth == 0:
        cv2.line(core_img, (int(p0[0]), int(p0[1])), (int(p1[0]), int(p1[1])), 1.0, max(1, thick), lineType=cv2.LINE_AA)
        cv2.line(glow_img, (int(p0[0]), int(p0[1])), (int(p1[0]), int(p1[1])), 1.0, max(2, thick * 3), lineType=cv2.LINE_AA)
        return
    mx = (p0[0] + p1[0]) * 0.5
    my = (p0[1] + p1[1]) * 0.5
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    length = math.hypot(dx, dy) + 1e-5
    nx, ny = -dy / length, dx / length
    off = rng.uniform(-jitter, jitter) * length
    mid = (mx + nx * off, my + ny * off)
    draw_bolt(core_img, glow_img, p0, mid, rng, jitter * 0.68, depth - 1, thick)
    draw_bolt(core_img, glow_img, mid, p1, rng, jitter * 0.68, depth - 1, thick)
    if depth >= 2 and rng.random() < 0.42:
        branch_end = (
            mid[0] + dx * 0.45 + nx * rng.uniform(-0.55, 0.55) * length,
            mid[1] + dy * 0.45 + ny * rng.uniform(-0.55, 0.55) * length,
        )
        draw_bolt(core_img, glow_img, mid, branch_end, rng, jitter * 0.55, depth - 2, max(1, thick - 1))


def make_ef_lightning(W=1024, H=512):
    """1024x512 exact 4x2 UV flipbook of crisp branching incandescent lightning bolts."""
    cw, ch = W // 4, H // 2
    core = np.zeros((H, W), dtype=np.float32)
    glow = np.zeros((H, W), dtype=np.float32)
    rng = np.random.default_rng(108)

    for row in range(2):
        for col in range(4):
            x0, y0 = col * cw, row * ch
            cc = np.zeros((ch, cw), dtype=np.float32)
            gg = np.zeros((ch, cw), dtype=np.float32)
            # 2 intertwined vertical bolts spanning top to bottom of cell with safe margin
            for b in range(2):
                sx = cw * rng.uniform(0.32, 0.68)
                ex = cw * rng.uniform(0.36, 0.64)
                draw_bolt(cc, gg, (sx, 6), (ex, ch - 6), rng, 0.34, 4, 3 if b == 0 else 2)
            gg = cv2.GaussianBlur(gg, (21, 21), 5.5)
            # Soft cell edge mask so frames never bleed across UV borders
            yy, xx = np.mgrid[0:ch, 0:cw].astype(np.float32)
            m = np.clip(np.minimum(xx, cw - 1 - xx) / 10.0, 0, 1) * np.clip(np.minimum(yy, ch - 1 - yy) / 6.0, 0, 1)
            core[y0:y0 + ch, x0:x0 + cw] = np.clip(cc * m, 0, 1)
            glow[y0:y0 + ch, x0:x0 + cw] = np.clip(gg * m, 0, 1)

    a = np.clip(core * 1.1 + glow * 0.95, 0.0, 1.0)
    rgba = np.zeros((H, W, 4), dtype=np.float32)
    rgba[:, :, 0] = np.clip((75.0 * glow + 240.0 * core), 0, 255)
    rgba[:, :, 1] = np.clip((145.0 * glow + 250.0 * core), 0, 255)
    rgba[:, :, 2] = np.clip((255.0 * glow + 255.0 * core), 0, 255)
    rgba[:, :, 3] = np.clip(a * 255.0, 0, 255)
    return save_rgba(rgba, "ef_lightning.png")


def make_att_elec(S=512):
    """512x512 dense high-voltage branching lightning web texture."""
    core = np.zeros((S, S), dtype=np.float32)
    glow = np.zeros((S, S), dtype=np.float32)
    rng = np.random.default_rng(202)
    # Dense crisscrossing high-voltage lightning arcs spanning full tile
    for _ in range(28):
        p0 = (rng.uniform(14, S - 14), rng.uniform(14, S - 14))
        ang = rng.uniform(0, 2 * math.pi)
        dist = rng.uniform(S * 0.32, S * 0.65)
        p1 = (np.clip(p0[0] + math.cos(ang) * dist, 10, S - 10), np.clip(p0[1] + math.sin(ang) * dist, 10, S - 10))
        draw_bolt(core, glow, p0, p1, rng, 0.35, 4, 2)
    glow = cv2.GaussianBlur(glow, (23, 23), 6.0)
    a = np.clip(core * 1.1 + glow * 0.95, 0.0, 1.0)
    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, 0] = np.clip(75.0 * glow + 240.0 * core, 0, 255)
    rgba[:, :, 1] = np.clip(170.0 * glow + 250.0 * core, 0, 255)
    rgba[:, :, 2] = np.clip(255.0 * np.clip(glow * 1.25 + core, 0, 1), 0, 255)
    rgba[:, :, 3] = np.clip(a * 255.0, 0, 255)
    return save_rgba(rgba, "att_elec.png")


def make_hit_flipbook(name: str, style: str, S=1024):
    """1024x1024 exact 4x4 UV flipbook (16 frames) for hit_c (Ice), hit_f (Fire), hit_t (Thunder)."""
    cell = S // 4
    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rng = np.random.default_rng({"ice": 301, "fire": 302, "thunder": 303}[style])

    # Pre-generate persistent radial particle trajectories so the 16-frame animation expands smoothly!
    n_parts = 36
    angles = rng.uniform(0, 2 * math.pi, n_parts)
    speeds = rng.uniform(0.32, 0.92, n_parts)
    sizes = rng.uniform(2.5, 9.5, n_parts)

    for frame in range(16):
        row, col = divmod(frame, 4)
        t = frame / 15.0  # 0=impact flash, 1=dissipating sparks
        core_c = np.zeros((cell, cell), dtype=np.float32)
        glow_c = np.zeros((cell, cell), dtype=np.float32)
        cx, cy = cell * 0.5, cell * 0.5

        # Expanding central flash in early frames (0..6)
        flash = math.exp(-((t - 0.14) / 0.22) ** 2)
        if flash > 0.02:
            rad = int(cell * (0.10 + 0.22 * t))
            cv2.circle(glow_c, (int(cx), int(cy)), max(4, rad), flash * 0.95, -1, lineType=cv2.LINE_AA)
            cv2.circle(core_c, (int(cx), int(cy)), max(2, int(rad * 0.45)), flash * 1.0, -1, lineType=cv2.LINE_AA)

        # Expanding elemental ring / sparks / arcs
        life = max(0.0, 1.0 - (t ** 1.35))
        for p in range(n_parts):
            dist = (0.04 + (t ** 0.72) * 0.42 * speeds[p]) * cell
            px = cx + math.cos(angles[p]) * dist
            py = cy + math.sin(angles[p]) * dist
            sz = max(1, int(round(sizes[p] * (1.0 - t * 0.65))))
            if style == "ice":
                # Sharp crystalline diamond shards
                pts = np.array([
                    [px + math.cos(angles[p]) * sz * 2.1, py + math.sin(angles[p]) * sz * 2.1],
                    [px - math.sin(angles[p]) * sz * 0.7, py + math.cos(angles[p]) * sz * 0.7],
                    [px - math.cos(angles[p]) * sz * 1.4, py - math.sin(angles[p]) * sz * 1.4],
                    [px + math.sin(angles[p]) * sz * 0.7, py - math.cos(angles[p]) * sz * 0.7],
                ], dtype=np.int32)
                cv2.fillConvexPoly(core_c, pts, life * 0.95, lineType=cv2.LINE_AA)
                cv2.circle(glow_c, (int(px), int(py)), max(2, sz + 3), life * 0.55, -1, lineType=cv2.LINE_AA)
            elif style == "fire":
                # Swirling ember streaks + blazing sparks
                tx = px - math.cos(angles[p]) * sz * 2.4
                ty = py - math.sin(angles[p]) * sz * 2.4
                cv2.line(core_c, (int(tx), int(ty)), (int(px), int(py)), life * 0.95, max(1, sz // 2), lineType=cv2.LINE_AA)
                cv2.circle(glow_c, (int(px), int(py)), max(2, sz + 4), life * 0.62, -1, lineType=cv2.LINE_AA)
            else:
                # Crackling thunder mini-arcs
                if p % 3 == 0:
                    qx = cx + math.cos(angles[p] + 0.35) * dist * 0.85
                    qy = cy + math.sin(angles[p] + 0.35) * dist * 0.85
                    draw_bolt(core_c, glow_c, (px, py), (qx, qy), rng, 0.38, 2, 1)
                else:
                    cv2.circle(core_c, (int(px), int(py)), max(1, sz // 2), life * 0.9, -1, lineType=cv2.LINE_AA)
                    cv2.circle(glow_c, (int(px), int(py)), max(2, sz + 3), life * 0.55, -1, lineType=cv2.LINE_AA)

        glow_c = cv2.GaussianBlur(glow_c, (17, 17), 4.5)
        yy, xx = np.mgrid[0:cell, 0:cell].astype(np.float32)
        border = np.clip(np.minimum(np.minimum(xx, cell - 1 - xx), np.minimum(yy, cell - 1 - yy)) / 8.0, 0, 1)
        core_c = np.clip(core_c * border, 0, 1)
        glow_c = np.clip(glow_c * border, 0, 1)
        a = np.clip(core_c * 1.1 + glow_c * 0.92, 0, 1)

        y0, x0 = row * cell, col * cell
        if style == "ice":
            rgba[y0:y0 + cell, x0:x0 + cell, 0] = np.clip(55 * glow_c + 230 * core_c, 0, 255)
            rgba[y0:y0 + cell, x0:x0 + cell, 1] = np.clip(215 * glow_c + 250 * core_c, 0, 255)
            rgba[y0:y0 + cell, x0:x0 + cell, 2] = np.clip(255 * np.clip(glow_c * 1.1 + core_c, 0, 1), 0, 255)
        elif style == "fire":
            rgba[y0:y0 + cell, x0:x0 + cell, 0] = np.clip(255 * np.clip(glow_c * 1.2 + core_c, 0, 1), 0, 255)
            rgba[y0:y0 + cell, x0:x0 + cell, 1] = np.clip(105 * glow_c + 235 * core_c, 0, 255)
            rgba[y0:y0 + cell, x0:x0 + cell, 2] = np.clip(22 * glow_c + 160 * (core_c ** 1.4), 0, 255)
        else:
            rgba[y0:y0 + cell, x0:x0 + cell, 0] = np.clip(145 * glow_c + 235 * core_c, 0, 255)
            rgba[y0:y0 + cell, x0:x0 + cell, 1] = np.clip(80 * glow_c + 230 * core_c, 0, 255)
            rgba[y0:y0 + cell, x0:x0 + cell, 2] = np.clip(255 * np.clip(glow_c * 1.2 + core_c, 0, 1), 0, 255)
        rgba[y0:y0 + cell, x0:x0 + cell, 3] = np.clip(a * 255.0, 0, 255)

    return save_rgba(rgba, name)


def make_ef_firepillar1(S=1024):
    """1024x1024 exact 4x4 UV flipbook of erupting golden-crimson fire pillar."""
    cell = S // 4
    rgba = np.zeros((S, S, 4), dtype=np.float32)
    yy, xx = np.mgrid[0:cell, 0:cell].astype(np.float32)
    u = xx / (cell - 1)
    v = yy / (cell - 1)  # 0=top, 1=bottom base

    for frame in range(16):
        row, col = divmod(frame, 4)
        t = frame / 15.0
        # Flame erupts from bottom (frame 0..4), roars tall (4..9), then tapers out (10..15)
        height_reach = np.clip(math.sin(min(1.0, t * 1.45) * math.pi * 0.5) * (1.0 - max(0.0, t - 0.55) * 0.4), 0.15, 0.92)
        fade = np.clip(1.0 - max(0.0, (t - 0.45) / 0.58) ** 1.35, 0.0, 1.0)
        n = fbm_noise(cell, cell, seed=500 + frame, octaves=(6, 12, 24))
        y_from_base = 1.0 - v
        norm_h = y_from_base / max(height_reach, 0.1)
        width = 0.24 * np.clip(1.0 - norm_h ** 1.15, 0.0, 1.0) * (0.7 + 0.65 * n)
        sway = 0.06 * np.sin(frame * 0.9 + y_from_base * 5.0) * y_from_base
        dx = np.abs(u - (0.5 + sway))
        flame = np.clip((width - dx) / np.maximum(width * 0.55, 0.015), 0.0, 1.0) * (norm_h <= 1.0) * np.clip(y_from_base * 9.0, 0, 1)
        core = np.clip((width * 0.52 - dx) / np.maximum(width * 0.35, 0.012), 0.0, 1.0) * (norm_h <= 0.78) * np.clip(y_from_base * 9.0, 0, 1)
        flame = cv2.GaussianBlur(flame, (7, 7), 1.8) * fade
        core = cv2.GaussianBlur(core, (5, 5), 1.2) * fade

        y0, x0 = row * cell, col * cell
        a = np.clip(flame * 1.15 + core * 0.5, 0, 1)
        rgba[y0:y0 + cell, x0:x0 + cell, 0] = np.clip(255.0 * np.clip(flame * 1.3 + core, 0, 1), 0, 255)
        rgba[y0:y0 + cell, x0:x0 + cell, 1] = np.clip(105.0 * flame + 225.0 * core, 0, 255)
        rgba[y0:y0 + cell, x0:x0 + cell, 2] = np.clip(15.0 * flame + 150.0 * (core ** 1.5), 0, 255)
        rgba[y0:y0 + cell, x0:x0 + cell, 3] = np.clip(a * 255.0, 0, 255)

    return save_rgba(rgba, "ef_firepillar1.png")


def make_blood_split(S=512):
    """512x512 exact 2x2 UV flipbook of crisp stylized dark-ink crimson splatter + hot impact core."""
    cell = S // 2
    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rng = np.random.default_rng(606)

    for idx in range(4):
        row, col = divmod(idx, 2)
        c_ink = np.zeros((cell, cell), dtype=np.float32)
        c_hot = np.zeros((cell, cell), dtype=np.float32)
        cx, cy = cell * 0.5, cell * 0.5
        for _ in range(28):
            ang = rng.uniform(0, 2 * math.pi)
            d = rng.uniform(0.05, 0.39) * cell
            px = cx + math.cos(ang) * d
            py = cy + math.sin(ang) * d
            r = int(rng.uniform(2, 10) * (1.15 - d / (cell * 0.5)))
            cv2.circle(c_ink, (int(px), int(py)), max(2, r), rng.uniform(0.75, 1.0), -1, lineType=cv2.LINE_AA)
            # Directional streak tail toward center
            tx = cx + math.cos(ang) * d * 0.45
            ty = cy + math.sin(ang) * d * 0.45
            cv2.line(c_ink, (int(tx), int(ty)), (int(px), int(py)), 0.72, max(1, r // 2), lineType=cv2.LINE_AA)
        for _ in range(5):
            px = cx + rng.uniform(-22, 22)
            py = cy + rng.uniform(-22, 22)
            cv2.circle(c_hot, (int(px), int(py)), int(rng.uniform(2, 5)), 1.0, -1, lineType=cv2.LINE_AA)

        c_ink = cv2.GaussianBlur(c_ink, (3, 3), 0.7)
        c_hot = cv2.GaussianBlur(c_hot, (5, 5), 1.0)
        y0, x0 = row * cell, col * cell
        a = np.clip(c_ink * 0.92 + c_hot, 0, 1)
        rgba[y0:y0 + cell, x0:x0 + cell, 0] = np.clip(165.0 * c_ink + 255.0 * c_hot, 0, 255)
        rgba[y0:y0 + cell, x0:x0 + cell, 1] = np.clip(16.0 * c_ink + 220.0 * c_hot, 0, 255)
        rgba[y0:y0 + cell, x0:x0 + cell, 2] = np.clip(22.0 * c_ink + 210.0 * c_hot, 0, 255)
        rgba[y0:y0 + cell, x0:x0 + cell, 3] = np.clip(a * 255.0, 0, 255)

    return save_rgba(rgba, "blood_split.png")


def make_ef_icespear(S=512):
    """512x512 razor-faceted Voronoi glacial crystal texture for 3D ice spear mesh."""
    rng = np.random.default_rng(707)
    n_pts = 44
    pts_x = rng.uniform(0.0, 1.0, n_pts).astype(np.float32)
    pts_y = rng.uniform(0.0, 1.0, n_pts).astype(np.float32)
    cell_tint = rng.uniform(0.55, 0.96, n_pts).astype(np.float32)

    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32) / float(S - 1)
    d1 = np.full((S, S), 10.0, dtype=np.float32)
    d2 = np.full((S, S), 10.0, dtype=np.float32)
    best_tint = np.full((S, S), 0.75, dtype=np.float32)

    # Tile-aware periodic Voronoi for seamless crystal facets
    for i in range(n_pts):
        dx = np.abs(xx - pts_x[i])
        dx = np.minimum(dx, 1.0 - dx)
        dy = np.abs(yy - pts_y[i])
        dy = np.minimum(dy, 1.0 - dy)
        dist = np.sqrt(dx * dx + dy * dy)
        closer = dist < d1
        d2 = np.where(closer, d1, np.minimum(d2, dist))
        d1 = np.where(closer, dist, d1)
        best_tint = np.where(closer, cell_tint[i], best_tint)

    edge_dist = d2 - d1
    ridge = np.exp(-((edge_dist / 0.018) ** 2))
    grad_sheen = np.clip(1.0 - d1 * 4.5, 0.0, 1.0) * 0.22
    base = np.clip(best_tint * 0.78 + grad_sheen, 0.35, 1.0)

    rgba = np.zeros((S, S, 4), dtype=np.float32)
    rgba[:, :, 0] = np.clip(115.0 * base + 140.0 * ridge, 0, 255)
    rgba[:, :, 1] = np.clip(195.0 * base + 60.0 * ridge, 0, 255)
    rgba[:, :, 2] = np.clip(248.0 * base + 12.0 * ridge, 0, 255)
    rgba[:, :, 3] = 255.0
    return save_rgba(rgba, "ef_icespear.png")


def main():
    items = [
        ("ef_swordslash.png",  make_ef_swordslash()),
        ("ef_swtrail.png",     make_ef_swtrail()),
        ("ef_swtrail2.png",    make_ef_swtrail2()),
        ("weapon_trail.png",   make_weapon_trail()),
        ("hit_c.png",          make_hit_flipbook("hit_c.png", "ice")),
        ("hit_f.png",          make_hit_flipbook("hit_f.png", "fire")),
        ("hit_t.png",          make_hit_flipbook("hit_t.png", "thunder")),
        ("att_elec.png",       make_att_elec()),
        ("ef_lightning.png",   make_ef_lightning()),
        ("ef_firepillar1.png", make_ef_firepillar1()),
        ("ef_icespear.png",    make_ef_icespear()),
        ("ef_crack.png",       make_ef_crack()),
        ("ef_circle1.png",     make_ef_circle1()),
        ("blood_split.png",    make_blood_split()),
        ("pt_slash.png",       make_pt_slash()),
        ("pt_ring.png",        make_pt_ring()),
    ]

    # Build 4x4 dark-backdrop visual QA sheet
    cols, rows, cell = 4, 4, 260
    hdr = 26
    sheet = Image.new("RGB", (cols * cell, rows * (cell + hdr)), (18, 20, 26))
    draw = ImageDraw.Draw(sheet)
    for idx, (fname, im) in enumerate(items):
        r, c = divmod(idx, cols)
        x0, y0 = c * cell, r * (cell + hdr)
        draw.rectangle([x0, y0, x0 + cell, y0 + hdr], fill=(30, 34, 44))
        draw.text((x0 + 8, y0 + 6), f"{fname}  {im.size[0]}x{im.size[1]}", fill=(242, 214, 134))
        thumb = im.resize((cell - 12, cell - 12), Image.Resampling.LANCZOS)
        sheet.paste(thumb, (x0 + 6, y0 + hdr + 6), thumb)

    out_qa = SCRATCH / "preview_vfx_remaster.png"
    sheet.save(out_qa, optimize=True)
    print(f"[QA SHEET] Saved {out_qa}")


if __name__ == "__main__":
    main()
