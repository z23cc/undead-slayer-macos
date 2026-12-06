#!/opt/homebrew/bin/python3
"""2x Edge-Preserving Premultiplied-Alpha Texture Upscaler for Undead Slayer macOS.

Safely upscales high-impact 2012 textures (World Map, Intro/Scene backgrounds,
3D Character/Boss/Monster/Weapon/Environment textures, and Story/Boss portraits)
by 2x (capped at 2048px, keeping multiple-of-4 dimensions for Metal BC7).

Safety guarantees:
- Excludes all GUIStyle 9-slice textures referenced by basic.guiskin or scene/prefab
  GUIStyles (preventing 9-slice m_Border shrinkage).
- Excludes app_icon_512.png, font textures, and tiny <= 32px utility textures.
- Uses premultiplied-alpha Lanczos4 + bilateral edge-preserving cleanup + gentle
  detail-aware unsharp masking to eliminate dark haloes on transparent borders.
- Preserves 100% of existing PNG filenames and Unity .meta GUIDs.
- Guarded by `.textures_upscaled_2x` to prevent accidental double-upscaling.
"""

import glob
import os
import re
import sys

import cv2
import numpy as np
from PIL import Image

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS_DIR = os.path.join(PROJECT_ROOT, "Assets", "_Project")
MARKER_PATH = os.path.join(PROJECT_ROOT, ".textures_upscaled_2x")

GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})", re.M)
TEX_GUID_RE = re.compile(r"guid:\s*([0-9a-f]{32})")
GUISTYLE_BG_RE = re.compile(r"m_Background:\s*\{fileID:\s*\d+,\s*guid:\s*([0-9a-f]{32})")

THREE_D_SHADERS = {
    "Mobile/Diffuse",
    "Mobile/VertexLit",
    "Mobile/VertexLit (Only Directional Lights)",
    "Mobile/Bumped Specular",
    "Mobile/Legacy/Lightmap/Lightmap Only",
}

EXPLICIT_BG_PREFIXES = (
    "bg_worldmap",
    "bg_intro",
    "bg_castle",
    "bg_island",
    "bg_cashshop",
    "bg_result_ride",
    "sky_ground",
)

RESOURCE_PORTRAIT_PREFIXES = (
    "cc_",
    "portrait_boss",
    "name_boss",
    "prt_",
    "extraimg",
    "fortuneteller",
    "guide",
    "sky_ground",
)


def index_textures():
    guid_to_path = {}
    path_to_guid = {}
    for meta in glob.glob(os.path.join(ASSETS_DIR, "**", "*.png.meta"), recursive=True):
        m = GUID_RE.search(open(meta, encoding="utf-8", errors="ignore").read())
        if m:
            p = meta[:-5]
            guid_to_path[m.group(1)] = p
            path_to_guid[p] = m.group(1)
    return guid_to_path, path_to_guid


def collect_guistyle_excluded_guids() -> set[str]:
    excluded = set()
    scan_files = [os.path.join(ASSETS_DIR, "Art", "UI", "basic.guiskin")]
    scan_files += glob.glob(os.path.join(ASSETS_DIR, "Scenes", "**", "*.unity"), recursive=True)
    scan_files += glob.glob(os.path.join(ASSETS_DIR, "Prefabs", "**", "*.prefab"), recursive=True)
    scan_files += glob.glob(os.path.join(ASSETS_DIR, "Resources", "**", "*.prefab"), recursive=True)
    for fp in scan_files:
        if not os.path.exists(fp):
            continue
        txt = open(fp, encoding="utf-8", errors="ignore").read()
        for g in GUISTYLE_BG_RE.findall(txt):
            excluded.add(g)
    return excluded


def collect_3d_material_texture_guids() -> set[str]:
    # Index shader GUID -> shader name
    shader_guid_to_name = {}
    for s_path in glob.glob(os.path.join(ASSETS_DIR, "Art", "Shaders", "*.shader")):
        meta = s_path + ".meta"
        if not os.path.exists(meta):
            continue
        gm = GUID_RE.search(open(meta, encoding="utf-8", errors="ignore").read())
        sm = re.search(r'Shader\s+"([^"]+)"', open(s_path, encoding="utf-8", errors="ignore").read())
        if gm and sm:
            shader_guid_to_name[gm.group(1)] = sm.group(1)

    tex_guids = set()
    for mat_path in glob.glob(os.path.join(ASSETS_DIR, "Art", "Materials", "*.mat")):
        txt = open(mat_path, encoding="utf-8", errors="ignore").read()
        sm = re.search(r"m_Shader:\s*\{fileID:\s*\d+,\s*guid:\s*([0-9a-f]{32})", txt)
        if not sm:
            continue
        shader_name = shader_guid_to_name.get(sm.group(1), "")
        if shader_name not in THREE_D_SHADERS:
            continue
        for g in TEX_GUID_RE.findall(txt):
            if g != sm.group(1):
                tex_guids.add(g)
    return tex_guids


def upscale_rgba_2x(img_pil: Image.Image) -> Image.Image:
    rgba = np.array(img_pil.convert("RGBA"), dtype=np.float32) / 255.0
    h, w = rgba.shape[:2]
    target_w = min(2048, ((w * 2) // 4) * 4)
    target_h = min(2048, ((h * 2) // 4) * 4)
    if target_w <= w or target_h <= h:
        return img_pil

    rgb = rgba[:, :, :3]
    alpha = rgba[:, :, 3]
    has_transparency = bool(np.min(alpha) < 0.996)

    if has_transparency:
        # Premultiply RGB by Alpha before Lanczos4 to prevent dark fringes on cutout edges
        premul = rgb * alpha[:, :, None]
        premul_up = cv2.resize(premul, (target_w, target_h), interpolation=cv2.INTER_LANCZOS4)
        alpha_up = np.clip(cv2.resize(alpha, (target_w, target_h), interpolation=cv2.INTER_LANCZOS4), 0.0, 1.0)
        # Mild edge-preserving smooth + crisp alpha cleanup
        rgb_up = np.where(alpha_up[:, :, None] > 1e-4, premul_up / np.maximum(alpha_up[:, :, None], 1e-4), 0.0)
        rgb_up = np.clip(rgb_up, 0.0, 1.0)
    else:
        rgb_up = np.clip(cv2.resize(rgb, (target_w, target_h), interpolation=cv2.INTER_LANCZOS4), 0.0, 1.0)
        alpha_up = np.ones((target_h, target_w), dtype=np.float32)

    # Edge-preserving bilateral denoise of 2012 quantization blocks + clean detail unsharp mask
    rgb_u8 = np.clip(np.round(rgb_up * 255.0), 0, 255).astype(np.uint8)
    smooth = cv2.bilateralFilter(rgb_u8, d=5, sigmaColor=18, sigmaSpace=18).astype(np.float32)
    base = rgb_u8.astype(np.float32)
    # Blend slight denoise with edge-aware high-pass sharpening (no overshooting / ringing)
    blur = cv2.GaussianBlur(smooth, (0, 0), sigmaX=1.05)
    high_pass = base - blur
    sharpened = np.clip(smooth * 0.35 + base * 0.65 + high_pass * 0.42, 0.0, 255.0)

    out = np.empty((target_h, target_w, 4), dtype=np.uint8)
    out[:, :, :3] = np.round(sharpened).astype(np.uint8)
    out[:, :, 3] = np.clip(np.round(alpha_up * 255.0), 0, 255).astype(np.uint8)
    return Image.fromarray(out, mode="RGBA")


def main() -> int:
    if os.path.exists(MARKER_PATH):
        print("Textures already upscaled (.textures_upscaled_2x exists); aborting to prevent double-upscaling.")
        return 0

    guid_to_path, path_to_guid = index_textures()
    excluded_guids = collect_guistyle_excluded_guids()
    three_d_guids = collect_3d_material_texture_guids()

    candidates = []
    for path, guid in sorted(path_to_guid.items()):
        if guid in excluded_guids:
            continue
        rel = os.path.relpath(path, PROJECT_ROOT).replace(os.sep, "/")
        base = os.path.basename(path).lower()
        if base == "app_icon_512.png":
            continue

        selected = False
        if guid in three_d_guids:
            selected = True
        elif any(base.startswith(p) for p in EXPLICIT_BG_PREFIXES):
            selected = True
        elif "/Resources/" in rel and any(base.startswith(p) for p in RESOURCE_PORTRAIT_PREFIXES):
            selected = True

        if selected:
            candidates.append(path)

    upscaled = 0
    skipped = 0
    for path in candidates:
        im = Image.open(path)
        w, h = im.size
        if w < 64 or h < 64 or w >= 2048 or h >= 2048:
            skipped += 1
            continue
        out = upscale_rgba_2x(im)
        if out.size != im.size:
            out.save(path, format="PNG", optimize=True)
            upscaled += 1
        else:
            skipped += 1

    with open(MARKER_PATH, "w", encoding="utf-8") as f:
        f.write(f"upscaled={upscaled}\n")

    print(
        f"[OK] Upscaled {upscaled} high-impact textures by 2x "
        f"(excluded {len(excluded_guids)} GUIStyle 9-slice GUIDs, skipped {skipped})."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
