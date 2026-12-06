#!/usr/bin/env python3
"""Subset Noto Sans SC OTF fonts (KE_12.otf & KE_bold_14.otf) using HarfBuzz hb-subset.

Keeps:
- 100% of characters found across Assets/ scripts, scenes, prefabs, and text resources
- Full printable ASCII (U+0020..U+007E) & Latin-1 Supplement (U+00A0..U+00FF)
- General / CJK punctuation, arrows, geometric shapes, Fullwidth forms
- All 3,755 GB2312 Level-1 common Simplified Chinese characters (for safe future modding/edits)

Preserves existing font filenames and Unity .meta GUIDs intact.
"""

import glob
import os
import shutil
import subprocess
import sys
import tempfile

PROJECT_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FONT_FILES = [
    os.path.join(PROJECT_ROOT, "Assets", "_Project", "Art", "Fonts", "KE_12.otf"),
    os.path.join(PROJECT_ROOT, "Assets", "_Project", "Art", "Fonts", "KE_bold_14.otf"),
]


def collect_codepoints() -> set[int]:
    cps: set[int] = set()

    # 1. Scan all project text/script/scene/prefab files
    patterns = [
        "Assets/_Project/Scripts/**/*.cs",
        "Assets/Plugins/**/*.cs",
        "Assets/_Project/Scenes/**/*.unity",
        "Assets/_Project/Prefabs/**/*.prefab",
        "Assets/_Project/Resources/**/*.prefab",
        "Assets/_Project/Resources/**/*.txt",
    ]
    for pat in patterns:
        for path in glob.glob(os.path.join(PROJECT_ROOT, pat), recursive=True):
            try:
                with open(path, "r", encoding="utf-8", errors="ignore") as f:
                    for ch in f.read():
                        code = ord(ch)
                        if code >= 0x20:
                            cps.add(code)
            except OSError:
                pass

    # 2. Printable ASCII, Latin-1 Supplement, common punctuation & symbols
    for start, end in [
        (0x0020, 0x007E),  # Basic Latin
        (0x00A0, 0x00FF),  # Latin-1 Supplement
        (0x2000, 0x206F),  # General Punctuation
        (0x2190, 0x21FF),  # Arrows
        (0x25A0, 0x25FF),  # Geometric Shapes
        (0x3000, 0x303F),  # CJK Symbols and Punctuation
        (0xFF00, 0xFFEF),  # Halfwidth and Fullwidth Forms
    ]:
        cps.update(range(start, end + 1))

    # 3. Full GB2312 Level-1 common Simplified Chinese characters (3,755 chars)
    for lead in range(0xB0, 0xD8):
        for trail in range(0xA1, 0xFF):
            try:
                ch = bytes([lead, trail]).decode("gb2312")
                if len(ch) == 1:
                    cps.add(ord(ch))
            except UnicodeDecodeError:
                pass

    return cps


def main() -> int:
    hb_subset = shutil.which("hb-subset")
    if not hb_subset:
        print("[ERROR] hb-subset not found in PATH. Install harfbuzz (brew install harfbuzz).", file=sys.stderr)
        return 1

    cps = collect_codepoints()
    print(f"Collected {len(cps)} unique Unicode codepoints (project + ASCII/punct + GB2312-L1).")

    with tempfile.NamedTemporaryFile("w", suffix=".txt", delete=False, encoding="utf-8") as tf:
        tf.write("\n".join(f"U+{cp:04X}" for cp in sorted(cps)))
        unicodes_path = tf.name

    try:
        total_before = 0
        total_after = 0
        for font_path in FONT_FILES:
            if not os.path.exists(font_path):
                print(f"[SKIP] Missing font: {font_path}")
                continue
            before = os.path.getsize(font_path)
            total_before += before
            tmp_out = font_path + ".subset.tmp"
            cmd = [
                hb_subset,
                font_path,
                f"--unicodes-file={unicodes_path}",
                "--notdef-outline",
                "--no-layout-closure",
                "--layout-features=",
                f"--output-file={tmp_out}",
            ]
            res = subprocess.run(cmd, capture_output=True, text=True)
            if res.returncode != 0:
                print(f"[FAIL] hb-subset failed for {font_path}:\n{res.stderr}", file=sys.stderr)
                if os.path.exists(tmp_out):
                    os.remove(tmp_out)
                return 1
            after = os.path.getsize(tmp_out)
            os.replace(tmp_out, font_path)
            total_after += after
            rel = os.path.relpath(font_path, PROJECT_ROOT)
            print(f"[OK] {rel}: {before/1024/1024:.2f} MB -> {after/1024/1024:.2f} MB (-{(before-after)/1024/1024:.2f} MB)")

        print(f"Total font size: {total_before/1024/1024:.2f} MB -> {total_after/1024/1024:.2f} MB "
              f"(saved {(total_before-total_after)/1024/1024:.2f} MB, {(1 - total_after/total_before)*100:.1f}% reduction)")
    finally:
        if os.path.exists(unicodes_path):
            os.remove(unicodes_path)

    return 0


if __name__ == "__main__":
    sys.exit(main())
