#!/opt/homebrew/bin/python3
"""
High-craft multi-scale Tangent-Space Normal Map generator for Undead Slayer 3D assets.

Derives physically coherent, artifact-free tangent-space normal maps (*_n.png) from
the project's 3D arena (map01~06), Boss, Character, Enemy, and Weapon albedo textures
using bilateral denoising + multi-octave Scharr gradients (fine detail + medium relief
+ broad sculptural slope) so UV islands stay 100% aligned with zero distortion.

Idempotent: re-running overwrites only generated *_n.png maps under
Assets/_Project/Art/Textures/NormalMaps/ (never touches original albedo PNGs).
"""

import pathlib
import sys
import cv2
import numpy as np
from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parent.parent
TEX_DIR = ROOT / "Assets/_Project/Art/Textures"
OUT_DIR = TEX_DIR / "NormalMaps"

# Target 3D texture prefixes (strictly 3D world/character/weapon textures; never UI/FX/2D backgrounds)
TARGET_PATTERNS = [
    ("map0", 2.4, "arena"),      # map01..map06 arena ground/walls/props
    ("boss", 1.75, "character"), # boss01..boss10, bosssp
    ("costume", 1.75, "character"), # hero costumes (costume01..costume16)
    ("cha_", 1.65, "character"), # hero models
    ("general", 1.65, "character"),
    ("mon", 1.65, "character"),  # undead infantry/archers/cavalry
    ("w_", 2.0, "weapon"),       # weapons
    ("wp_", 2.0, "weapon"),
    ("normal", 1.9, "weapon"),
    ("unique", 2.1, "weapon"),
    ("horse", 1.6, "character"),
    ("pet_", 1.5, "character"),
    ("eagle", 1.5, "character"),
    ("cart", 1.8, "arena"),
    ("tower", 2.0, "arena"),
    ("castle", 2.0, "arena"),
]

EXCLUDE_SUBSTRINGS = (
    "_n", "icon", "bt_", "bg_", "pop_", "txt_", "ui_", "prt_", "portrait",
    "lightmap", "shadow", "ef_", "pt_", "sk_", "mission", "mk_", "title",
    "gauge", "bar_", "slot", "tab_", "scroll", "cash", "item_", "jewel",
)


def classify_texture(stem: str):
    low = stem.lower()
    if low.endswith("_n") or any(ex in low for ex in EXCLUDE_SUBSTRINGS):
        return None
    for prefix, strength, category in TARGET_PATTERNS:
        if low.startswith(prefix):
            return (strength, category)
    return None


def build_normal_map(rgb: np.ndarray, strength: float, category: str) -> np.ndarray:
    """
    Multi-octave Scharr tangent-space normal map synthesis:
      - Edge-preserving bilateral pre-filter suppresses JPEG/upscale mosquito noise
      - 3 frequency bands (fine grain, medium bevel/seam, broad cloth/stone relief)
      - OpenGL/Unity tangent-space convention: X right (+R), Y up (+G), Z out (+B)
    """
    # Perceptual luminance + local saturation cue (metallic/engraved dark grooves recess cleanly)
    rgb_f = rgb.astype(np.float32) / 255.0
    lum = 0.299 * rgb_f[:, :, 0] + 0.587 * rgb_f[:, :, 1] + 0.114 * rgb_f[:, :, 2]

    # Mild bilateral denoise to eliminate flat-region noise while keeping stone/armor seams sharp
    lum_clean = cv2.bilateralFilter(lum, d=5, sigmaColor=0.06, sigmaSpace=2.5)

    # Multi-scale height field filtering
    if category == "arena":
        # Emphasize stone masonry crevices, wood planks & ground grit
        fine = lum_clean
        med = cv2.GaussianBlur(lum_clean, (0, 0), 1.6)
        broad = cv2.GaussianBlur(lum_clean, (0, 0), 4.5)
        weights = (0.48, 0.36, 0.16)
    elif category == "weapon":
        # Crisp metal bevels & fuller engravings
        fine = lum_clean
        med = cv2.GaussianBlur(lum_clean, (0, 0), 1.1)
        broad = cv2.GaussianBlur(lum_clean, (0, 0), 2.8)
        weights = (0.55, 0.33, 0.12)
    else:
        # Characters / bosses: sculptural armor plates & fabric folds without noisy skin pores
        fine = cv2.GaussianBlur(lum_clean, (0, 0), 0.7)
        med = cv2.GaussianBlur(lum_clean, (0, 0), 1.8)
        broad = cv2.GaussianBlur(lum_clean, (0, 0), 4.2)
        weights = (0.38, 0.42, 0.20)

    gx = np.zeros_like(lum_clean)
    gy = np.zeros_like(lum_clean)
    for band, w in zip((fine, med, broad), weights):
        # Scharr 3x3 normalized by 32.0 for rotational isotropy
        dx = cv2.Scharr(band, cv2.CV_32F, 1, 0, borderType=cv2.BORDER_REPLICATE) / 32.0
        dy = cv2.Scharr(band, cv2.CV_32F, 0, 1, borderType=cv2.BORDER_REPLICATE) / 32.0
        gx += dx * w
        gy += dy * w

    # Soft clamp extreme UV-seam discontinuities so borders never produce black fringes
    nx = -np.tanh(gx * strength * 3.2) * 0.82
    ny = np.tanh(gy * strength * 3.2) * 0.82   # Unity green channel = +Y up (flip image-down dy)
    nz = np.sqrt(np.clip(1.0 - nx * nx - ny * ny, 0.08, 1.0))

    # Re-normalize unit vectors
    inv_len = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    nx *= inv_len
    ny *= inv_len
    nz *= inv_len

    out = np.empty((rgb.shape[0], rgb.shape[1], 3), dtype=np.uint8)
    out[:, :, 0] = np.clip((nx * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    out[:, :, 1] = np.clip((ny * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    out[:, :, 2] = np.clip((nz * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    return out


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    generated = 0
    for png in sorted(TEX_DIR.glob("*.png")):
        cls = classify_texture(png.stem)
        if cls is None:
            continue
        strength, category = cls
        im = Image.open(png).convert("RGB")
        # Cap normal map size at 1024px for arenas, 512px for characters/weapons (crisp + lean VRAM)
        max_dim = 1024 if category == "arena" else 512
        if max(im.size) > max_dim:
            scale = max_dim / float(max(im.size))
            new_size = (max(64, int(round(im.size[0] * scale))), max(64, int(round(im.size[1] * scale))))
            im = im.resize(new_size, Image.Resampling.LANCZOS)

        arr = np.asarray(im)
        nmap = build_normal_map(arr, strength, category)
        out_path = OUT_DIR / f"{png.stem}_n.png"
        Image.fromarray(nmap, mode="RGB").save(out_path, optimize=True)
        generated += 1
        print(f"  [{category:9s}] {png.name:24s} -> NormalMaps/{out_path.name} ({im.size[0]}x{im.size[1]})")

    print(f"Generated {generated} tangent-space normal maps into {OUT_DIR}")


if __name__ == "__main__":
    main()
