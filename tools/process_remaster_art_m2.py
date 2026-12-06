#!/opt/homebrew/bin/python3
"""
Milestone 2 Art Post-Processing Pipeline:
  1. Precision chroma-key + spill-decontamination alpha matting for remaining 9 Boss Cut-in Portraits
     (portrait_boss2..9, portrait_boss11) -> 1024x1024 RGBA + full 11-Boss transparency verification sheet.
  2. Hero HUD Avatar (prt_cha.png) -> 256x256 RGBA (when provided).
  3. Automatic square tile extraction (auto-detecting pure black OR pure white gutters) for all
     20 remastered Active Skill Icons (sk_1.png .. sk_20.png -> 128x128 RGBA) + 5x4 verification grid.
"""

import pathlib
import sys
import cv2
import numpy as np
from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parent.parent
BRAIN = pathlib.Path("/Users/duange/.gemini/antigravity/brain/5b85a02d-cf0a-4c89-86e4-86bdcb10e8cb")
SCRATCH = BRAIN / "scratch"
SCRATCH.mkdir(parents=True, exist_ok=True)


def chroma_key_portrait(src: pathlib.Path, dst: pathlib.Path, mode: str, size=(1024, 1024)):
    im = Image.open(src).convert("RGB")
    if im.size != size:
        im = im.resize(size, Image.Resampling.LANCZOS)
    rgb = np.asarray(im, dtype=np.float32)
    r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]

    if mode == "green":
        rb_max = np.maximum(r, b)
        key_score = g - rb_max
        bg_mask = (key_score > 68.0) & (g > 110.0)
        seed_mask = (key_score > 110.0) & (g > 160.0)
        alpha_raw = 1.0 - np.clip((key_score - 18.0) / 58.0, 0.0, 1.0)

        _, labels = cv2.connectedComponents((key_score > 22.0).astype(np.uint8), connectivity=8)
        bg_labels = set()
        border_labels = np.unique(np.concatenate([labels[0, :], labels[-1, :], labels[:, 0], labels[:, -1]]))
        for lbl in border_labels:
            if lbl > 0:
                bg_labels.add(int(lbl))
        for lbl in np.unique(labels[seed_mask]):
            if lbl > 0:
                bg_labels.add(int(lbl))

        valid_bg = np.isin(labels, list(bg_labels))
        alpha = np.where(valid_bg, alpha_raw, 1.0)
        alpha = np.where(bg_mask & valid_bg, 0.0, alpha)

        spill = np.maximum(0.0, g - rb_max)
        near_edge = (alpha < 0.995) | (key_score > 12.0)
        g_clean = np.where(near_edge, g - spill * 0.92, g)
        out_rgb = np.stack([r, g_clean, b], axis=-1)

    elif mode == "magenta":
        rb_min = np.minimum(r, b)
        key_score = rb_min - g
        bg_mask = (key_score > 68.0) & (r > 110.0) & (b > 110.0)
        seed_mask = (key_score > 112.0) & (r > 160.0) & (b > 160.0)
        alpha_raw = 1.0 - np.clip((key_score - 22.0) / 56.0, 0.0, 1.0)

        _, labels = cv2.connectedComponents((key_score > 25.0).astype(np.uint8), connectivity=8)
        bg_labels = set()
        border_labels = np.unique(np.concatenate([labels[0, :], labels[-1, :], labels[:, 0], labels[:, -1]]))
        for lbl in border_labels:
            if lbl > 0:
                bg_labels.add(int(lbl))
        for lbl in np.unique(labels[seed_mask]):
            if lbl > 0:
                bg_labels.add(int(lbl))

        valid_bg = np.isin(labels, list(bg_labels))
        alpha = np.where(valid_bg, alpha_raw, 1.0)
        alpha = np.where(bg_mask & valid_bg, 0.0, alpha)

        dilated_bg = cv2.dilate((alpha < 0.85).astype(np.uint8), np.ones((5, 5), np.uint8), iterations=1) > 0
        edge_band = dilated_bg & (alpha > 0.0)
        spill = np.maximum(0.0, np.minimum(r, b) - g)
        r_clean = np.where(edge_band, r - spill * 0.72, r)
        b_clean = np.where(edge_band, b - spill * 0.72, b)
        out_rgb = np.stack([r_clean, g, b_clean], axis=-1)
    else:
        raise ValueError(mode)

    alpha_u8 = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    alpha_soft = cv2.GaussianBlur(alpha_u8, (3, 3), 0.6)
    alpha_final = np.where(alpha_u8 == 255, 255, np.where(alpha_u8 == 0, 0, alpha_soft))
    rgb_u8 = np.clip(out_rgb, 0, 255).astype(np.uint8)
    rgb_u8[alpha_final == 0] = 0

    rgba = np.dstack([rgb_u8, alpha_final])
    dst.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(rgba, mode="RGBA").save(dst, optimize=True)
    opaque_pct = (alpha_final > 128).mean() * 100.0
    print(f"[OK] Portrait ({mode:7s}) -> {dst.name:22s} ({size[0]}x{size[1]}, opaque={opaque_pct:.1f}%)")
    return rgba


def extract_skill_quadrant(sheet_rgb: np.ndarray, q_row: int, q_col: int, out_path: pathlib.Path, out_size=128):
    """
    Auto-detect pure-black OR pure-white outer gutter inside a 2x2 skill icon sheet,
    tightly crop the framed square tile (trimming 2px of outer anti-aliased gutter bleed),
    and resize cleanly to out_size x out_size RGBA.
    """
    h, w, _ = sheet_rgb.shape
    my, mx = h // 2, w // 2
    y0, y1 = (0, my) if q_row == 0 else (my, h)
    x0, x1 = (0, mx) if q_col == 0 else (mx, w)
    crop = sheet_rgb[y0:y1, x0:x1]

    # Sample corner pixel of this quadrant to detect black vs white gutter
    corner = crop[2, 2].astype(np.float32)
    is_white_bg = corner.mean() > 180.0
    if is_white_bg:
        dist = np.abs(crop.astype(np.float32) - 255.0).max(axis=2)
        fg = dist > 28.0
    else:
        fg = crop.max(axis=2) > 22

    ys, xs = np.where(fg)
    ymin, ymax = int(ys.min()), int(ys.max())
    xmin, xmax = int(xs.min()), int(xs.max())

    # Trim 2px inward to completely remove any gutter anti-alias halo while preserving the bronze inner border
    inset = 2
    tile = crop[ymin + inset:ymax + 1 - inset, xmin + inset:xmax + 1 - inset]
    # Center-crop to exact square if off by 1-2px
    th, tw = tile.shape[:2]
    side = min(th, tw)
    oy = (th - side) // 2
    ox = (tw - side) // 2
    sq = tile[oy:oy + side, ox:ox + side]

    im_out = Image.fromarray(sq, mode="RGB").convert("RGBA").resize((out_size, out_size), Image.Resampling.LANCZOS)
    out_path.parent.mkdir(parents=True, exist_ok=True)
    im_out.save(out_path, optimize=True)
    print(f"[OK] Skill -> {out_path.name:10s} (gutter={'white' if is_white_bg else 'black':5s}, raw={tw}x{th})")
    return np.asarray(im_out.convert("RGB"))


def make_all_bosses_sheet(out_path: pathlib.Path):
    cols, rows, tile = 4, 3, 256
    w, h = cols * tile, rows * tile
    yy, xx = np.indices((h, w))
    chk = (((yy // 16) + (xx // 16)) % 2 == 0)
    bg = np.where(chk[:, :, None], np.array([138, 140, 152], np.uint8), np.array([92, 94, 108], np.uint8))

    # 11 bosses + hero avatar in slot 12!
    paths = [ROOT / f"Assets/_Project/Resources/portrait_boss{i}.png" for i in range(1, 12)]
    paths.append(ROOT / "Assets/_Project/Resources/prt_cha.png")

    for idx, p in enumerate(paths):
        if not p.exists():
            continue
        r, c = divmod(idx, cols)
        im = Image.open(p).convert("RGBA").resize((tile, tile), Image.Resampling.LANCZOS)
        arr = np.asarray(im, dtype=np.float32)
        a = arr[:, :, 3:4] / 255.0
        y0, x0 = r * tile, c * tile
        patch = bg[y0:y0 + tile, x0:x0 + tile].astype(np.float32)
        bg[y0:y0 + tile, x0:x0 + tile] = np.clip(arr[:, :, :3] * a + patch * (1.0 - a), 0, 255).astype(np.uint8)

    Image.fromarray(bg, mode="RGB").save(out_path, optimize=True)
    print(f"[PREVIEW] All 11 Bosses + Hero alpha sheet -> {out_path}")


def make_skills_sheet(tiles: list[np.ndarray], out_path: pathlib.Path):
    cols, rows, cell, pad = 5, 4, 128, 10
    w = cols * cell + (cols + 1) * pad
    h = rows * cell + (rows + 1) * pad
    bg = np.full((h, w, 3), (20, 22, 30), dtype=np.uint8)
    for idx, tile in enumerate(tiles):
        r, c = divmod(idx, cols)
        y = pad + r * (cell + pad)
        x = pad + c * (cell + pad)
        bg[y:y + cell, x:x + cell] = tile
    Image.fromarray(bg, mode="RGB").save(out_path, optimize=True)
    print(f"[PREVIEW] All 20 remastered skills sheet -> {out_path}")


def main():
    # 1. Process Remaining 9 Boss Portraits
    boss_jobs = [
        (2,  BRAIN / "huang_zhong_boss_portrait_remaster_1796543974099.jpg", "magenta"),
        (3,  BRAIN / "portrait_boss3_ma_chao_remaster_1796543971355.jpg",    "green"),
        (4,  BRAIN / "pang_tong_remastered_portrait_v3_1796544030593.jpg",   "green"),
        (5,  BRAIN / "portrait_boss5_zhaoyun_remaster_1796543980056.jpg",    "green"),
        (6,  BRAIN / "portrait_boss6_remaster_v2_1796544137919.jpg",         "green"),
        (7,  BRAIN / "portrait_boss7_remastered_v3_1796544151683.jpg",       "magenta"),
        (8,  BRAIN / "portrait_boss8_remastered_1796544135827.jpg",          "magenta"),
        (9,  BRAIN / "portrait_boss9_remastered_1796544323412.jpg",          "magenta"),
        (11, BRAIN / "portrait_boss11_remastered_1796544320428.jpg",         "magenta"),
    ]
    for boss_id, src, mode in boss_jobs:
        chroma_key_portrait(src, ROOT / f"Assets/_Project/Resources/portrait_boss{boss_id}.png", mode, size=(1024, 1024))

    # 2. Hero HUD Avatar (find latest prt_cha* jpg in BRAIN if present)
    hero_candidates = sorted(BRAIN.glob("*prt_cha*.jpg")) + sorted(BRAIN.glob("*xiahou*hud*.jpg")) + sorted(BRAIN.glob("*hero*hud*.jpg"))
    if hero_candidates:
        chroma_key_portrait(hero_candidates[-1], ROOT / "Assets/_Project/Resources/prt_cha.png", "green", size=(256, 256))
    elif len(sys.argv) > 1 and pathlib.Path(sys.argv[1]).exists():
        chroma_key_portrait(pathlib.Path(sys.argv[1]), ROOT / "Assets/_Project/Resources/prt_cha.png", "green", size=(256, 256))

    make_all_bosses_sheet(SCRATCH / "preview_all_11_bosses.png")

    # 3. Extract all 20 Active Skill Icons
    skill_sheets = [
        BRAIN / "skill_icons_sheet_1_4_v2_1796544462301.jpg",
        BRAIN / "skill_icons_5_to_8_sheet_v3_1796544480786.jpg",
        BRAIN / "undead_slayer_skills_9_12_sheet_1796544692521.jpg",
        BRAIN / "skills_13_16_sheet_1796544692977.jpg",
        BRAIN / "undead_slayer_skills_17_20_sheet_v2_1796544854911.jpg",
    ]
    tiles = []
    sk_idx = 1
    for sheet_path in skill_sheets:
        sheet_rgb = np.asarray(Image.open(sheet_path).convert("RGB"))
        for qr in (0, 1):
            for qc in (0, 1):
                tile = extract_skill_quadrant(
                    sheet_rgb, qr, qc,
                    ROOT / f"Assets/_Project/Resources/sk_{sk_idx}.png",
                    out_size=128,
                )
                tiles.append(tile)
                sk_idx += 1
    make_skills_sheet(tiles, SCRATCH / "preview_skills_20.png")


if __name__ == "__main__":
    main()
