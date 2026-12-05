#!/usr/bin/env python3
"""Fix AssetRipper 2.0.0 ARGB4444 (textureFormat: 2) 4-bit channel rotation bug."""
import glob
import os
import re
import sys
from PIL import Image

PROJ = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MARKER = os.path.join(PROJ, ".argb4444_fixed")

if os.path.exists(MARKER):
    print("Already fixed (marker exists); aborting to avoid double-rotating!")
    raise SystemExit(1)

fixed = 0
skipped = 0
for meta in sorted(glob.glob(os.path.join(PROJ, "Assets", "**", "*.png.meta"), recursive=True)):
    with open(meta, "r", encoding="utf-8", errors="ignore") as f:
        txt = f.read()
    m = re.search(r"^  textureFormat:\s*(-?\d+)", txt, re.M)
    if not m or int(m.group(1)) != 2:
        continue
    png_path = meta[:-5]
    if not os.path.exists(png_path):
        skipped += 1
        continue
    im = Image.open(png_path).convert("RGBA")
    r, g, b, a = im.split()
    out = Image.merge("RGBA", (a, r, g, b))
    out.save(png_path)
    fixed += 1

with open(MARKER, "w") as f:
    f.write(f"fixed={fixed}\n")

print(f"Fixed {fixed} ARGB4444 PNG textures (skipped {skipped}).")
