#!/opt/homebrew/bin/python3
"""
Post-process generated Milestone 1 remaster art assets with precision alpha matting,
spill suppression, exact Unity resolution matching, and visual verification sheets.
"""

import pathlib
from collections import deque
import cv2
import numpy as np
from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parent.parent
BRAIN = pathlib.Path("/Users/duange/.gemini/antigravity/brain/5b85a02d-cf0a-4c89-86e4-86bdcb10e8cb")
SCRATCH = BRAIN / "scratch"
SCRATCH.mkdir(parents=True, exist_ok=True)


def save_resized_rgba(src: pathlib.Path, dst: pathlib.Path, size: tuple[int, int]):
    im = Image.open(src).convert("RGBA")
    if im.size != size:
        im = im.resize(size, Image.Resampling.LANCZOS)
    dst.parent.mkdir(parents=True, exist_ok=True)
    im.save(dst, optimize=True)
    print(f"[OK] {src.name} -> {dst.relative_to(ROOT)} ({size[0]}x{size[1]})")


def chroma_key_portrait(src: pathlib.Path, dst: pathlib.Path, mode: str, size=(1024, 1024)):
    """
    Precision chroma-key with soft edge alpha + color spill decontamination.
    mode: 'green' (#00FF00) or 'magenta' (#FF00FF).
    """
    im = Image.open(src).convert("RGB")
    if im.size != size:
        im = im.resize(size, Image.Resampling.LANCZOS)
    rgb = np.asarray(im, dtype=np.float32)
    r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]

    if mode == "green":
        # Green dominance score: positive when G significantly exceeds max(R, B)
        rb_max = np.maximum(r, b)
        key_score = g - rb_max
        # Definite background vs soft transition
        bg_mask = (key_score > 70.0) & (g > 110.0)
        # Connected background from borders + interior holes that are strongly pure chroma green
        seed_mask = (key_score > 110.0) & (g > 160.0)
        # Soft alpha over transition band [18 .. 78]
        alpha_raw = 1.0 - np.clip((key_score - 18.0) / 60.0, 0.0, 1.0)
        # Only knock out pixels connected to strong green seeds or very high green score
        num_labels, labels = cv2.connectedComponents((key_score > 22.0).astype(np.uint8), connectivity=8)
        bg_labels = set()
        # Any component touching outer border or containing pure-green seed
        h, w = key_score.shape
        border_labels = np.unique(np.concatenate([labels[0, :], labels[-1, :], labels[:, 0], labels[:, -1]]))
        for lbl in border_labels:
            if lbl > 0:
                bg_labels.add(int(lbl))
        seed_labels = np.unique(labels[seed_mask])
        for lbl in seed_labels:
            if lbl > 0:
                bg_labels.add(int(lbl))

        valid_bg = np.isin(labels, list(bg_labels))
        alpha = np.where(valid_bg, alpha_raw, 1.0)
        alpha = np.where(bg_mask & valid_bg, 0.0, alpha)

        # Despill edge & fringe pixels: clamp G to max(R, B) near alpha transitions or green tint
        spill = np.maximum(0.0, g - rb_max)
        near_edge = (alpha < 0.995) | (key_score > 12.0)
        g_clean = np.where(near_edge, g - spill * 0.92, g)
        # Mildly darken semi-transparent pixels to remove any leftover bright green halo
        r_clean = r
        b_clean = b
        out_rgb = np.stack([r_clean, g_clean, b_clean], axis=-1)

    elif mode == "magenta":
        # Magenta dominance: both R and B strongly exceed G
        rb_min = np.minimum(r, b)
        key_score = rb_min - g
        bg_mask = (key_score > 70.0) & (r > 110.0) & (b > 110.0)
        seed_mask = (key_score > 115.0) & (r > 160.0) & (b > 160.0)
        alpha_raw = 1.0 - np.clip((key_score - 22.0) / 58.0, 0.0, 1.0)

        num_labels, labels = cv2.connectedComponents((key_score > 25.0).astype(np.uint8), connectivity=8)
        bg_labels = set()
        border_labels = np.unique(np.concatenate([labels[0, :], labels[-1, :], labels[:, 0], labels[:, -1]]))
        for lbl in border_labels:
            if lbl > 0:
                bg_labels.add(int(lbl))
        seed_labels = np.unique(labels[seed_mask])
        for lbl in seed_labels:
            if lbl > 0:
                bg_labels.add(int(lbl))

        valid_bg = np.isin(labels, list(bg_labels))
        alpha = np.where(valid_bg, alpha_raw, 1.0)
        alpha = np.where(bg_mask & valid_bg, 0.0, alpha)

        # Despill magenta fringe on edge pixels only (so Wei Yan's lavender skin inside stays intact!)
        dilated_bg = cv2.dilate((alpha < 0.85).astype(np.uint8), np.ones((5, 5), np.uint8), iterations=1) > 0
        edge_band = dilated_bg & (alpha > 0.0)
        avg_edge = np.minimum(r, b)
        spill = np.maximum(0.0, avg_edge - g)
        r_clean = np.where(edge_band, r - spill * 0.65, r)
        b_clean = np.where(edge_band, b - spill * 0.65, b)
        out_rgb = np.stack([r_clean, g, b_clean], axis=-1)
    else:
        raise ValueError(mode)

    # Slight 0.6px Gaussian smooth on alpha to keep outlines silky anti-aliased
    alpha_u8 = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    alpha_soft = cv2.GaussianBlur(alpha_u8, (3, 3), 0.6)
    # Preserve solid core interior (never soften inside solid opaque areas)
    alpha_final = np.where(alpha_u8 == 255, 255, np.where(alpha_u8 == 0, 0, alpha_soft))
    # Zero out RGB where alpha == 0 for clean BC7 compression
    rgb_u8 = np.clip(out_rgb, 0, 255).astype(np.uint8)
    rgb_u8[alpha_final == 0] = 0

    rgba = np.dstack([rgb_u8, alpha_final])
    dst.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(rgba, mode="RGBA").save(dst, optimize=True)
    opaque_pct = (alpha_final > 128).mean() * 100.0
    print(f"[OK] Chroma-keyed ({mode}) -> {dst.relative_to(ROOT)} (opaque={opaque_pct:.1f}%)")
    return rgba


def extract_boon_quadrant(sheet_rgb: np.ndarray, q_row: int, q_col: int, out_path: pathlib.Path, out_size=256):
    """
    Slice one quadrant of a 2x2 medallion sheet on pure black, flood-fill outer black
    background to alpha=0 (preserving dark obsidian interior inside the medallion ring),
    tightly center the circular medallion with consistent 4% padding, and save 256x256 RGBA.
    """
    h, w, _ = sheet_rgb.shape
    my, mx = h // 2, w // 2
    y0, y1 = (0, my) if q_row == 0 else (my, h)
    x0, x1 = (0, mx) if q_col == 0 else (mx, w)
    crop = sheet_rgb[y0:y1, x0:x1].copy()
    ch, cw, _ = crop.shape

    # Compute luminance & max channel to distinguish pure black backdrop from medallion metal rim
    max_ch = crop.max(axis=2)
    is_black = max_ch < 20

    # Flood-fill outer background starting from all 4 borders of this quadrant
    outer_bg = np.zeros((ch, cw), dtype=np.uint8)
    visited = np.zeros((ch, cw), dtype=bool)
    q = deque()
    for x in range(cw):
        for y in (0, ch - 1):
            if is_black[y, x] and not visited[y, x]:
                visited[y, x] = True
                q.append((y, x))
    for y in range(ch):
        for x in (0, cw - 1):
            if is_black[y, x] and not visited[y, x]:
                visited[y, x] = True
                q.append((y, x))

    while q:
        cy, cx = q.popleft()
        outer_bg[cy, cx] = 255
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < ch and 0 <= nx < cw and not visited[ny, nx] and is_black[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    # Build smooth anti-aliased alpha along the outer rim only
    fg_mask = (outer_bg == 0)
    # Soft feather 1px at outer edge where max_ch is dark (< 36)
    alpha = np.where(fg_mask, 255, 0).astype(np.uint8)
    edge_ring = cv2.dilate(outer_bg, np.ones((3, 3), np.uint8), iterations=1) & (outer_bg == 0)
    edge_soft = np.clip((max_ch.astype(np.float32) - 8.0) / 28.0 * 255.0, 0, 255).astype(np.uint8)
    alpha = np.where(edge_ring > 0, np.minimum(alpha, edge_soft), alpha)

    # Tight bounding box around foreground medallion
    ys, xs = np.where(alpha > 24)
    ymin, ymax = int(ys.min()), int(ys.max())
    xmin, xmax = int(xs.min()), int(xs.max())

    rgba_crop = np.dstack([crop, alpha])
    rgba_crop[alpha == 0, :3] = 0
    tight = rgba_crop[ymin:ymax + 1, xmin:xmax + 1]

    # Fit into square canvas with 4% uniform margin so all 12 emblems align cleanly
    th, tw = tight.shape[:2]
    side = max(th, tw)
    pad = int(round(side * 0.045))
    canvas_side = side + 2 * pad
    canvas = np.zeros((canvas_side, canvas_side, 4), dtype=np.uint8)
    oy = (canvas_side - th) // 2
    ox = (canvas_side - tw) // 2
    canvas[oy:oy + th, ox:ox + tw] = tight

    pil_out = Image.fromarray(canvas, mode="RGBA").resize((out_size, out_size), Image.Resampling.LANCZOS)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    pil_out.save(out_path, optimize=True)
    print(f"[OK] Boon icon -> {out_path.relative_to(ROOT)} ({out_size}x{out_size}, tight={tw}x{th})")
    return np.asarray(pil_out)


def make_checker_preview(rgba_list: list[tuple[str, np.ndarray]], out_path: pathlib.Path):
    """Compose side-by-side checkerboard transparency verification sheet."""
    tile = 512
    w = tile * len(rgba_list)
    h = tile
    # Medium gray checkerboard to reveal BOTH white and dark/colored edge halos
    yy, xx = np.indices((h, w))
    chk = (((yy // 16) + (xx // 16)) % 2 == 0)
    bg = np.where(chk[:, :, None], np.array([150, 150, 160], np.uint8), np.array([95, 95, 108], np.uint8))

    for i, (_, rgba) in enumerate(rgba_list):
        im = Image.fromarray(rgba, mode="RGBA").resize((tile, tile), Image.Resampling.LANCZOS)
        arr = np.asarray(im, dtype=np.float32)
        a = arr[:, :, 3:4] / 255.0
        patch = bg[:, i * tile:(i + 1) * tile].astype(np.float32)
        comp = arr[:, :, :3] * a + patch * (1.0 - a)
        bg[:, i * tile:(i + 1) * tile] = np.clip(comp, 0, 255).astype(np.uint8)

    Image.fromarray(bg, mode="RGB").save(out_path, optimize=True)
    print(f"[PREVIEW] Portraits checkerboard -> {out_path}")


def make_boon_grid_preview(icons: list[np.ndarray], out_path: pathlib.Path):
    cols, rows = 4, 3
    cell = 160
    pad = 16
    w = cols * cell + (cols + 1) * pad
    h = rows * cell + (rows + 1) * pad
    bg = np.full((h, w, 3), (22, 24, 34), dtype=np.uint8)
    for idx, rgba in enumerate(icons):
        r, c = divmod(idx, cols)
        y = pad + r * (cell + pad)
        x = pad + c * (cell + pad)
        im = Image.fromarray(rgba, mode="RGBA").resize((cell, cell), Image.Resampling.LANCZOS)
        arr = np.asarray(im, dtype=np.float32)
        a = arr[:, :, 3:4] / 255.0
        dst_patch = bg[y:y + cell, x:x + cell].astype(np.float32)
        bg[y:y + cell, x:x + cell] = np.clip(arr[:, :, :3] * a + dst_patch * (1.0 - a), 0, 255).astype(np.uint8)
    Image.fromarray(bg, mode="RGB").save(out_path, optimize=True)
    print(f"[PREVIEW] 12 Boon icons grid -> {out_path}")


def main():
    # 1. Key Art Backgrounds & App Icon
    save_resized_rgba(
        BRAIN / "art_bg_intro_v2_1796542706289.jpg",
        ROOT / "Assets/_Project/Art/Textures/bg_intro.png",
        (1920, 1280),
    )
    save_resized_rgba(
        BRAIN / "art_bg_castle_inner_v2_1796542713617.jpg",
        ROOT / "Assets/_Project/Art/Textures/bg_castle_inner.png",
        (1024, 1024),
    )
    save_resized_rgba(
        BRAIN / "art_app_icon_v2_1796542712534.jpg",
        ROOT / "Assets/_Project/Settings/Icons/app_icon_512.png",
        (512, 512),
    )

    # 2. Boss Cut-in Portraits (Chroma-keyed RGBA)
    lubu = chroma_key_portrait(
        BRAIN / "art_portrait_boss10_v2_1796542712464.jpg",
        ROOT / "Assets/_Project/Resources/portrait_boss10.png",
        mode="green",
    )
    weiyan = chroma_key_portrait(
        BRAIN / "art_portrait_boss1_v2_1796542769810.jpg",
        ROOT / "Assets/_Project/Resources/portrait_boss1.png",
        mode="magenta",
    )
    make_checker_preview([("LuBu", lubu), ("WeiYan", weiyan)], SCRATCH / "preview_portraits_alpha.png")

    # 3. 12 Soul Boon Medallions -> Resources/Boons/boon_0..11.png
    sheets = [
        BRAIN / "boons_sheet_common_1796542751785.jpg",
        BRAIN / "boons_sheet_rare_wide_margin_1796542767925.jpg",
        BRAIN / "boons_sheet_legendary_1796542726633.jpg",
    ]
    boon_icons = []
    boon_idx = 0
    for sheet_path in sheets:
        sheet_rgb = np.asarray(Image.open(sheet_path).convert("RGB"))
        for qr in (0, 1):
            for qc in (0, 1):
                icon = extract_boon_quadrant(
                    sheet_rgb, qr, qc,
                    ROOT / f"Assets/_Project/Resources/Boons/boon_{boon_idx}.png",
                    out_size=256,
                )
                boon_icons.append(icon)
                boon_idx += 1
    make_boon_grid_preview(boon_icons, SCRATCH / "preview_boons_12.png")


if __name__ == "__main__":
    main()
