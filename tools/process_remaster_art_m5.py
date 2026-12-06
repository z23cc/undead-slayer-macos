#!/opt/homebrew/bin/python3
"""
Milestone 5 Art Post-Processing:
Border-seeded chroma-key + narrow-band spill-decontamination alpha matting for
ALL 6 remaining Protagonist Xiahou Dun Story Expression Portraits (cc_cha1..6),
completing 100% (30/30) of all dialogue & boss portraits across the entire game.
Outputs 1024x1024 transparent RGBA PNGs into Assets/_Project/Resources/ plus
a 3x2 checkerboard transparency verification sheet in scratch/preview_cha_expressions_6.png.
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
    ("cc_cha1.png", BRAIN / "cc_cha1_remaster_1796551420084.jpg", "夏侯惇 · 惊愕 (cc_cha1)"),
    ("cc_cha2.png", BRAIN / "cc_cha2_remaster_1796551416267.jpg", "夏侯惇 · 沉思 (cc_cha2)"),
    ("cc_cha3.png", BRAIN / "cc_cha3_remaster_1796551617110.jpg", "夏侯惇 · 爽笑 (cc_cha3)"),
    ("cc_cha4.png", BRAIN / "cc_cha4_remaster_1796551631397.jpg", "夏侯惇 · 战怒 (cc_cha4)"),
    ("cc_cha5.png", BRAIN / "cc_cha5_remaster_1796551835577.jpg", "夏侯惇 · 回眸 (cc_cha5)"),
    ("cc_cha6.png", BRAIN / "cc_cha6_remaster_1796551720775.jpg", "夏侯惇 · 决意 (cc_cha6)"),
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

    bg_seed = (g > 155.0) & (green_excess > 58.0) & (r < 145.0) & (b < 145.0)

    num_labels, labels, stats, _ = cv2.connectedComponentsWithStats(bg_seed.astype(np.uint8), connectivity=8)
    bg_mask = np.zeros((h, w), dtype=np.uint8)
    for lbl in range(1, num_labels):
        x0, y0, bw, bh, area = stats[lbl]
        touches_border = (x0 == 0) or (y0 == 0) or (x0 + bw >= w) or (y0 + bh >= h)
        if touches_border:
            bg_mask[labels == lbl] = 255
        elif area >= 36:
            comp = labels == lbl
            if float(g[comp].mean()) > 192.0 and float(green_excess[comp].mean()) > 92.0:
                bg_mask[comp] = 255

    kernel3 = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3))
    kernel7 = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7))
    bg_dilated = cv2.dilate(bg_mask, kernel7, iterations=1)
    edge_band = (bg_dilated > 0) & (bg_mask == 0)

    alpha = np.where(bg_mask > 0, 0.0, 255.0).astype(np.float32)
    edge_green = np.clip((green_excess - 14.0) / 56.0, 0.0, 1.0)
    alpha[edge_band] = 255.0 * (1.0 - edge_green[edge_band] * 0.92)

    alpha_blur = cv2.GaussianBlur(alpha, (3, 3), 0.7)
    narrow_band = (cv2.dilate(bg_mask, kernel3, iterations=1) > 0) | edge_band
    alpha[narrow_band] = np.minimum(alpha[narrow_band], alpha_blur[narrow_band])
    alpha[alpha < 12.0] = 0.0

    despill_zone = (cv2.dilate(bg_mask, kernel7, iterations=2) > 0)
    g_clamped = np.minimum(g, max_rb * 1.02 + 2.0)
    rgb[:, :, 1] = np.where(despill_zone, g_clamped, g)
    rgb[alpha <= 1.0] = 0.0

    rgba = np.dstack([
        np.clip(rgb, 0, 255).astype(np.uint8),
        np.clip(alpha, 0, 255).astype(np.uint8),
    ])

    im = Image.fromarray(rgba, mode="RGBA")
    if im.size != size:
        im = im.resize(size, Image.Resampling.LANCZOS)
    im.save(dst, optimize=True)
    fg_pct = 100.0 * float((np.array(im)[:, :, 3] > 20).mean())
    print(f"[PORTRAIT] {dst.name:14s} <- {src.name} ({im.size}, opaque={fg_pct:.1f}%)")
    return im


def build_checkerboard(w, h, tile=22):
    yy, xx = np.indices((h, w))
    chk = (((xx // tile) + (yy // tile)) % 2 == 0)
    arr = np.where(chk[:, :, None], np.array([70, 74, 84], dtype=np.uint8), np.array([46, 50, 58], dtype=np.uint8))
    return Image.fromarray(arr, mode="RGB")


def main():
    thumbs = []
    for out_name, src_path, label in SOURCES:
        im = chroma_key_floodfill(src_path, RES / out_name, size=(1024, 1024))
        thumbs.append((out_name, label, im))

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

    out_sheet = SCRATCH / "preview_cha_expressions_6.png"
    sheet.save(out_sheet, optimize=True)
    print(f"[QA SHEET] Saved {out_sheet}")


if __name__ == "__main__":
    main()
