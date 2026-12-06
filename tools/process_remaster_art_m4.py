#!/opt/homebrew/bin/python3
"""
Milestone 4 Art Post-Processing:
Border-seeded chroma-key + narrow-band spill-decontamination alpha matting for
the remaining 6 core Story & Shop Character Portraits:
  - cc_bro0.png    (Cao Cao Sovereign)
  - cc_bro2.png    (Cao Cao Afflicted)
  - cc_bro3.png    (Cao Cao Undead Lord)
  - cc_dongtak.png (Dong Zhuo Story Tyrant — preserves interior jade pauldrons!)
  - cc_yupo.png    (Lu Bu Story Berserker)
  - cc_shop2.png   (Armory Captain Merchant)
Outputs 1024x1024 transparent RGBA PNGs into Assets/_Project/Resources/ plus
a 3x2 checkerboard transparency verification sheet in scratch/preview_story_6.png.
"""

import pathlib
import cv2
import numpy as np
from PIL import Image, ImageDraw

ROOT = pathlib.Path(__file__).resolve().parent.parent
BRAIN = pathlib.Path("/Users/duange/.gemini/antigravity/brain/5b85a02d-cf0a-4c89-86e4-86bdcb10e8cb")
SCRATCH = BRAIN / "scratch"
SCRATCH.mkdir(parents=True, exist_ok=True)
RES = ROOT / "Assets/_Project/Resources"

SOURCES = [
    ("cc_bro0.png",    BRAIN / "cc_bro0_remaster_1796549958217.jpg",    "曹操 · 枭雄 (cc_bro0)"),
    ("cc_bro2.png",    BRAIN / "cc_bro2_remaster_1796549983492.jpg",    "曹操 · 魔蚀 (cc_bro2)"),
    ("cc_bro3.png",    BRAIN / "cc_bro3_remaster_1796550085789.jpg",    "曹操 · 亡灵王 (cc_bro3)"),
    ("cc_dongtak.png", BRAIN / "cc_dongtak_remaster_v2_1796550109875.jpg", "董卓 · 暴君 (cc_dongtak)"),
    ("cc_yupo.png",    BRAIN / "cc_yupo_remaster_1796550348586.jpg",    "吕布 · 狂煞 (cc_yupo)"),
    ("cc_shop2.png",   BRAIN / "cc_shop2_remaster_v2_1796550434191.jpg", "军械女将 (cc_shop2)"),
]


def chroma_key_floodfill(src: pathlib.Path, dst: pathlib.Path, size=(1024, 1024)):
    bgr = cv2.imread(str(src), cv2.IMREAD_COLOR)
    if bgr is None:
        raise FileNotFoundError(f"Could not read source image: {src}")
    rgb = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB).astype(np.float32)
    h, w, _ = rgb.shape

    r, g, b = rgb[:, :, 0], rgb[:, :, 1], rgb[:, :, 2]
    max_rb = np.maximum(r, b)
    green_excess = g - max_rb

    # Strict neon chroma-green mask (also picks up enclosed green gaps between arms/throne/halberd
    # while NEVER touching dark jade armor where g < 165 or excess < 52).
    bg_seed = (g > 155.0) & (green_excess > 58.0) & (r < 145.0) & (b < 145.0)

    # Connected-component cleanup: keep background components that either touch image border
    # OR are reasonably bright pure-green enclosed cutouts (e.g. between arm & torso / dragon throne holes).
    num_labels, labels, stats, _ = cv2.connectedComponentsWithStats(bg_seed.astype(np.uint8), connectivity=8)
    bg_mask = np.zeros((h, w), dtype=np.uint8)
    for lbl in range(1, num_labels):
        x0, y0, bw, bh, area = stats[lbl]
        touches_border = (x0 == 0) or (y0 == 0) or (x0 + bw >= w) or (y0 + bh >= h)
        if touches_border:
            bg_mask[labels == lbl] = 255
        elif area >= 40:
            # Verify mean color is unmistakably neon chroma green (G > 205, excess > 110)
            comp = labels == lbl
            if float(g[comp].mean()) > 195.0 and float(green_excess[comp].mean()) > 95.0:
                bg_mask[comp] = 255

    # Soft feathering & narrow-band spill removal ONLY within 5 px of bg_mask boundary
    kernel3 = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3))
    kernel7 = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))
    bg_dilated = cv2.dilate(bg_mask, kernel7, iterations=1)
    edge_band = (bg_dilated > 0) & (bg_mask == 0)

    alpha = np.where(bg_mask > 0, 0.0, 255.0).astype(np.float32)
    # Soft ramp inside immediate edge band where green spill leaks into anti-aliased ink outline
    edge_green = np.clip((green_excess - 14.0) / 56.0, 0.0, 1.0)
    alpha[edge_band] = 255.0 * (1.0 - edge_green[edge_band] * 0.92)

    # Erode 1px fringe of hard bg slightly via light Gaussian smoothing on alpha only near boundary
    alpha_blur = cv2.GaussianBlur(alpha, (3, 3), 0.7)
    narrow_band = (cv2.dilate(bg_mask, kernel3, iterations=1) > 0) | edge_band
    alpha[narrow_band] = np.minimum(alpha[narrow_band], alpha_blur[narrow_band])
    alpha[alpha < 12.0] = 0.0

    # Despill ONLY in edge band (protects interior jade/green elements completely!)
    despill_zone = (cv2.dilate(bg_mask, kernel7, iterations=2) > 0)
    g_clamped = np.minimum(g, max_rb * 1.02 + 2.0)
    rgb[:, :, 1] = np.where(despill_zone, g_clamped, g)

    # Zero RGB on fully transparent pixels to eliminate premultiplied mipmap fringe
    trans = alpha <= 1.0
    rgb[trans] = 0.0

    rgba = np.dstack([
        np.clip(rgb, 0, 255).astype(np.uint8),
        np.clip(alpha, 0, 255).astype(np.uint8),
    ])

    im = Image.fromarray(rgba, mode="RGBA")
    if im.size != size:
        im = im.resize(size, Image.Resampling.LANCZOS)
    im.save(dst, optimize=True)
    fg_pct = 100.0 * float((np.array(im)[:, :, 3] > 20).mean())
    print(f"[PORTRAIT] {dst.name:16s} <- {src.name} ({im.size}, opaque={fg_pct:.1f}%)")
    return im


def build_checkerboard(w, h, tile=24):
    yy, xx = np.indices((h, w))
    chk = (((xx // tile) + (yy // tile)) % 2 == 0)
    arr = np.where(chk[:, :, None], np.array([70, 74, 84], dtype=np.uint8), np.array([46, 50, 58], dtype=np.uint8))
    return Image.fromarray(arr, mode="RGB")


def main():
    thumbs = []
    for out_name, src_path, label in SOURCES:
        im = chroma_key_floodfill(src_path, RES / out_name, size=(1024, 1024))
        thumbs.append((out_name, label, im))

    # Build 3x2 checkerboard QA sheet
    cols, rows = 3, 2
    cell = 440
    header = 34
    sheet = Image.new("RGB", (cols * cell, rows * (cell + header)), (22, 24, 30))
    draw = ImageDraw.Draw(sheet)
    chk = build_checkerboard(cell, cell, tile=22)

    for idx, (fname, label, im) in enumerate(thumbs):
        r, c = divmod(idx, cols)
        x0 = c * cell
        y0 = r * (cell + header)
        sheet.paste(chk, (x0, y0 + header))
        scaled = im.resize((cell, cell), Image.Resampling.LANCZOS)
        sheet.paste(scaled, (x0, y0 + header), scaled)
        draw.rectangle([x0, y0, x0 + cell, y0 + header], fill=(28, 30, 38))
        draw.text((x0 + 12, y0 + 9), f"{fname}  |  1024x1024 RGBA", fill=(244, 214, 132))

    out_sheet = SCRATCH / "preview_story_6.png"
    sheet.save(out_sheet, optimize=True)
    print(f"[QA SHEET] Saved {out_sheet}")


if __name__ == "__main__":
    main()
