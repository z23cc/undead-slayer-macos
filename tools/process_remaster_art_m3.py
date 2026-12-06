#!/opt/homebrew/bin/python3
"""
Milestone 3 Art Post-Processing:
Chroma-key + spill-decontamination alpha matting for 6 core Functional & Story NPC/Hero Portraits
(cc_shop, cc_skill, cc_pet, cc_archive, cc_yun0, cc_cha0 -> 1024x1024 RGBA)
plus a 3x2 checkerboard transparency verification contact sheet.
"""

import pathlib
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
    print(f"[OK] NPC ({mode:7s}) -> {dst.name:18s} (1024x1024, opaque={opaque_pct:.1f}%)")
    return rgba


def main():
    jobs = [
        ("cc_cha0.png",    BRAIN / "xiahou_dun_remastered_portrait_v2_1796546702526.jpg", "green"),
        ("cc_shop.png",    BRAIN / "cc_shop_remastered_v2_1796546504543.jpg",             "green"),
        ("cc_skill.png",   BRAIN / "cc_skill_remastered_1796546488110.jpg",               "magenta"),
        ("cc_pet.png",     BRAIN / "cc_pet_remaster_v2_1796547161165.jpg",                "green"),
        ("cc_archive.png", BRAIN / "cc_archive_remaster_v2_1796546708318.jpg",            "magenta"),
        ("cc_yun0.png",    BRAIN / "cc_yun0_remastered_v3_1796547133559.jpg",             "green"),
    ]
    results = []
    for name, src, mode in jobs:
        rgba = chroma_key_portrait(src, ROOT / f"Assets/_Project/Resources/{name}", mode)
        results.append(rgba)

    cols, rows, tile = 3, 2, 340
    w, h = cols * tile, rows * tile
    yy, xx = np.indices((h, w))
    chk = (((yy // 16) + (xx // 16)) % 2 == 0)
    bg = np.where(chk[:, :, None], np.array([138, 140, 152], np.uint8), np.array([92, 94, 108], np.uint8))

    for idx, rgba in enumerate(results):
        r, c = divmod(idx, cols)
        im = Image.fromarray(rgba, mode="RGBA").resize((tile, tile), Image.Resampling.LANCZOS)
        arr = np.asarray(im, dtype=np.float32)
        a = arr[:, :, 3:4] / 255.0
        y0, x0 = r * tile, c * tile
        patch = bg[y0:y0 + tile, x0:x0 + tile].astype(np.float32)
        bg[y0:y0 + tile, x0:x0 + tile] = np.clip(arr[:, :, :3] * a + patch * (1.0 - a), 0, 255).astype(np.uint8)

    out_path = SCRATCH / "preview_npc_6.png"
    Image.fromarray(bg, mode="RGB").save(out_path, optimize=True)
    print(f"[PREVIEW] 6 NPC/Hero portraits alpha sheet -> {out_path}")


if __name__ == "__main__":
    main()
